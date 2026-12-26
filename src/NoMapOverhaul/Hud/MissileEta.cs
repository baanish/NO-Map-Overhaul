using System.Collections.Generic;
using System.Globalization;
using BepInEx.Logging;
using NoMapOverhaul.Tracking;
using UnityEngine;
using Numerics = System.Numerics;

namespace NoMapOverhaul.Hud;

/// <summary>
/// The pre-launch missile time: with a missile station selected and an enemy target, how long a missile fired now
/// would take to reach it, flown by <see cref="MissileFlight"/> from the selected weapon's own values
/// (<see cref="MissileProfiles"/>) and the aircraft's state, two to four times a second at Perfect and less often at the
/// coarser Estimate precisions, for <see cref="TargetEta"/> to show. It reads only what this client already has
/// and sends nothing. A weapon or a shot the model can't follow reads blank. Each of the player's launches logs one line
/// giving the time predicted at launch beside the time the missile flew, so a player's log shows how close it was.
/// </summary>
internal sealed class MissileEta
{
    /// <summary>
    /// At Perfect, a new prediction is due this long after the last, and waits for a light frame: one that took less time
    /// than the recent average, so the estimate doesn't add to a frame that already ran long. The other precisions wait
    /// <see cref="RefreshScale"/> times as long.
    /// </summary>
    public const float SoonestRefreshSeconds = 0.25f;

    /// <summary>The longest a prediction waits for a light frame at Perfect: past it, the next frame runs one regardless, so the time stays at least twice a second.</summary>
    public const float LatestRefreshSeconds = 0.5f;

    /// <summary>How much of each frame's time goes into the recent average, about the last ten frames.</summary>
    private const float FrameAverageWeight = 0.1f;

    /// <summary>
    /// A level 5 km shot flown once per missile type at spawn, so the runtime compiles the flight code then, in a frame
    /// that already hitches, instead of on the first estimate, whose frame took 7 ms in game.
    /// </summary>
    private static readonly MissileLaunch WarmUpShot = new(new Numerics.Vector3(0f, 3000f, 0f), new Numerics.Vector3(0f, 0f, 250f),
        Numerics.Vector3.UnitZ, new Numerics.Vector3(0f, 3000f, 5000f), Numerics.Vector3.Zero, Numerics.Vector3.Zero, 0.02f, false);

    private readonly ModSettings _settings;
    private readonly ManualLogSource _log;
    private readonly Dictionary<Missile, (float? Predicted, float LaunchedAt, string Shot)> _launched = new();
    private Aircraft? _aircraft;
    private WeaponInfo? _info;
    private Unit? _target;
    private TrackingInfo? _track;
    private bool _observed;
    private float _lastRefreshTime;
    private float _averageFrameSeconds;

    public MissileEta(ModSettings settings, ManualLogSource log)
    {
        _settings = settings;
        _log = log;
    }

    /// <summary>The last prediction in seconds, or null for none; it stands between refreshes, and a new weapon or target refreshes it at once.</summary>
    public float? Seconds { get; private set; }

    public void Update()
    {
        var hud = _settings.WeaponEta.Value ? SceneSingleton<CombatHUD>.i : null;
        if (hud == null)
        {
            Reset();
            return;
        }

        var own = hud.aircraft;
        if (own != _aircraft)
        {
            StartSortie(own);
        }

        var targets = own != null ? hud.GetTargetList() : null;
        var target = targets != null && targets.Count == 1 ? targets[0] : null;
        var info = target is not null ? hud.GetWeaponStation()?.WeaponInfo : null;
        var frame = Time.unscaledDeltaTime;
        var light = frame < _averageFrameSeconds;
        _averageFrameSeconds += (frame - _averageFrameSeconds) * FrameAverageWeight;
        var sinceRefresh = Time.unscaledTime - _lastRefreshTime;
        var scale = RefreshScale(_settings.EstimatePrecision.Value);
        if (sinceRefresh >= LatestRefreshSeconds * scale || (light && sinceRefresh >= SoonestRefreshSeconds * scale) ||
            info != _info || !ReferenceEquals(target, _target) || _track != null && _track.Observed() != _observed)
        {
            _lastRefreshTime = Time.unscaledTime;
            _info = info;
            _target = target;
            _track = own != null && own.NetworkHQ != null && info != null && info.missile && target is not null
                ? own.NetworkHQ.GetTrackingData(target.persistentID)
                : null;
            _observed = _track != null && _track.Observed();
            Seconds = TargetTracks.Read(_track) is { } estimate && own!.rb != null
                ? Predict(own, info!, _track!, estimate, own.GlobalPosition(), own.rb.linearVelocity)
                : null;
        }
    }

    /// <summary>
    /// When this missile was fired (<c>Time.timeSinceLevelLoad</c>) and what the estimate gave for it then, null for a launch
    /// it left blank; false for a launch it never saw.
    /// </summary>
    public bool TryGetLaunch(Missile missile, out float? predicted, out float launchedAt)
    {
        var found = _launched.TryGetValue(missile, out var launch);
        predicted = launch.Predicted;
        launchedAt = launch.LaunchedAt;
        return found;
    }

    /// <summary>Forgets the prediction and stops listening to the aircraft; the next update starts again.</summary>
    public void Reset() => StartSortie(null);

    /// <summary>A new aircraft: read its missiles' values and fly each once now, so the first prediction doesn't, and listen for its launches.</summary>
    private void StartSortie(Aircraft? own)
    {
        if (_aircraft != null)
        {
            _aircraft.onRegisterMissile -= OnLaunch;
            _aircraft.onDeregisterMissile -= OnMissileEnd;
        }

        _launched.Clear();
        _aircraft = own;
        Seconds = null;
        _info = null;
        _target = null;
        _track = null;
        _lastRefreshTime = float.NegativeInfinity;
        if (own == null)
        {
            return;
        }

        own.onRegisterMissile += OnLaunch;
        own.onDeregisterMissile += OnMissileEnd;
        foreach (var station in own.weaponStations)
        {
            if (station?.WeaponInfo != null && station.WeaponInfo.missile && MissileProfiles.For(station.WeaponInfo, _log) is { } profile)
            {
                MissileFlight.TimeOfFlight(profile, WarmUpShot);
            }
        }
    }

    private float? Predict(Aircraft own, WeaponInfo info, TrackingInfo track, TrackEstimate estimate, GlobalPosition from, Vector3 velocity)
    {
        var profile = MissileProfiles.For(info, _log);
        if (profile == null || OutsideLaunchRange(own, info, from, estimate))
        {
            return null;
        }

        var topAttack = false;
        if (!estimate.Stale && track.TryGetUnit(out var target))
        {
            if (profile.Seeker == MissileSeekerKind.Laser && !own.NetworkHQ.IsTargetLased(target) ||
                profile.Seeker == MissileSeekerKind.AntiRadiation && target.radar is not Radar { activated: true })
            {
                return null;
            }

            topAttack = profile.Seeker == MissileSeekerKind.Optical && MissileProfiles.UsesTopAttack(info, target);
        }

        var level = NetworkSceneSingleton<LevelInfo>.i;
        var launch = new MissileLaunch(Vector(from), Vector(velocity), Vector(own.transform.forward), estimate.Position, estimate.Velocity,
            level != null ? Vector(level.GetWind()) : Numerics.Vector3.Zero, Time.fixedDeltaTime, topAttack);
        return MissileFlight.TimeOfFlight(profile, launch, FlightSteps.For(_settings.EstimatePrecision.Value));
    }

    /// <summary>
    /// How much longer than at Perfect the estimate waits between predictions: at ±1 s, once or twice a second, and at
    /// Rough every one to two seconds. The time read between them is older by at most that, and the estimate changes by
    /// well under a second a second as the aircraft closes, so it stays within the precision's reach.
    /// </summary>
    private static float RefreshScale(EstimatePrecision precision) => precision switch
    {
        EstimatePrecision.Perfect => 1f,
        EstimatePrecision.Rough => 4f,
        _ => 2f,
    };

    /// <summary>
    /// Outside the range the game's HUD gives: inside its MIN (the weapon's minimum target range, TOO CLOSE) or past its
    /// MAX (<c>Missile.CalcRange</c>, OUT OF RANGE). The flight model alone would still time a shot there that the seeker
    /// can't make, so the estimate leaves it blank and never contradicts the game's own call.
    /// </summary>
    private static bool OutsideLaunchRange(Aircraft own, WeaponInfo info, GlobalPosition from, TrackEstimate estimate)
    {
        var range = Numerics.Vector3.Distance(Vector(from), estimate.Position);
        var max = info.weaponPrefab.TryGetComponent<Missile>(out var prefab)
            ? prefab.CalcRange(own.speed, from.y, estimate.Position.Y, range, estimate.Velocity.Length(), out _)
            : float.PositiveInfinity;
        return !WeaponReadout.InLaunchRange(range, info.targetRequirements.minRange, max);
    }

    private void OnLaunch(Missile missile)
    {
        var own = _aircraft;
        var hq = own != null ? own.NetworkHQ : null;
        if (own == null || hq == null || missile.GetWeaponInfo() is not { } info ||
            hq.GetTrackingData(missile.targetID) is not { } track || TargetTracks.Read(track) is not { } estimate)
        {
            return;
        }

        var from = own.GlobalPosition() + missile.startOffsetFromOwner;
        var known = estimate.Position;
        var shot = string.Format(CultureInfo.InvariantCulture, "at {0} {1:0} m away, from {2:0} m and {3:0} m/s to {4:0} m; launch {5} moving {6} nose {7}, target {8} moving {9}",
            !estimate.Stale && track.TryGetUnit(out var target) ? target.definition.unitName : "last fix",
            Numerics.Vector3.Distance(Vector(from), known), from.y, missile.startingVelocity.magnitude, known.Y,
            Text(Vector(from)), Text(missile.startingVelocity), Text(own.transform.forward), Text(known), Text(estimate.Velocity));
        _launched[missile] = (Predict(own, info, track, estimate, from, missile.startingVelocity), Time.timeSinceLevelLoad, shot);
    }

    private void OnMissileEnd(Missile missile)
    {
        if (!_launched.TryGetValue(missile, out var launch))
        {
            return;
        }

        _launched.Remove(missile);
        var guess = launch.Predicted.HasValue ? launch.Predicted.Value.ToString("0.0", CultureInfo.InvariantCulture) + " s" : "none";
        var flew = missile.timeSinceSpawn.ToString("0.0", CultureInfo.InvariantCulture);
        _log.LogInfo($"Missile ETA: {missile.GetWeaponInfo().weaponName} {launch.Shot}: predicted {guess} at launch, flew {flew} s.");
    }

    private static Numerics.Vector3 Vector(Vector3 v) => new(v.x, v.y, v.z);

    private static string Text(Numerics.Vector3 v) => string.Format(CultureInfo.InvariantCulture, "({0:0.###},{1:0.###},{2:0.###})", v.X, v.Y, v.Z);

    private static string Text(Vector3 v) => Text(Vector(v));

    private static Numerics.Vector3 Vector(GlobalPosition p) => new(p.x, p.y, p.z);
}
