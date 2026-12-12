using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace NoMapOverhaul.Hud;

/// <summary>
/// Shows a rough time to reach the target right of its HUD marker, beside the game's own target readout
/// (<c>CombatHUD.targetInfo</c>: the type above the marker and the range below it). Like that readout it sits on the first
/// target in the target list. It shows only while the game's readout does and only for a target not on the player's
/// side. The ETA follows formation info's rule (<see cref="FormationReadout.EtaSeconds"/>) and uses only what the game
/// already shows about the target: the cockpit target screen gives its closure (REL) for a single aircraft or missile
/// target whose tracked position is within 20 m (<c>TargetScreenUI</c>, <c>FactionHQ.IsTargetPositionAccurate</c>), and
/// the ETA asks that and that the side is spotting it now (<c>FactionHQ.IsTargetBeingTracked</c>). Otherwise, a ground
/// target, a stale or lost track, or several targets, it reads a dash. The text is a child of the game's readout, so it
/// moves with it, in its font, size and colour. On the left, a single live target gets the selected bomb's fall time
/// (<c>HUDBombingState</c>) or the map's ETA for the player's last matching missile (<c>MapToolTip.RefreshMissileUnitTooltip</c>).
/// </summary>
internal sealed class TargetEta
{
    private const float RefreshSeconds = 0.25f;

    /// <summary>From the marker's centre to either text's near edge, in the HUD canvas's units.</summary>
    private const float BesideMarker = 40f;

    /// <summary>The accuracy the target screen asks of a tracked position before it shows the target's closure.</summary>
    private const float AccurateWithinMeters = 20f;

    private static readonly FieldInfo? LabelField = AccessTools.DeclaredField(typeof(CombatHUD), "targetInfo");

    private readonly ModSettings _settings;
    private CombatHUD? _hud;
    private TextMeshProUGUI? _label;
    private TextMeshProUGUI? _eta;
    private TextMeshProUGUI? _weaponEta;
    private Unit? _shownTarget;
    private WeaponStation? _shownStation;
    private int _targetCount;
    private float _nextRefreshTime;

    private readonly MissileEta _missileEta;

    public TargetEta(ModSettings settings, MissileEta missileEta)
    {
        _settings = settings;
        _missileEta = missileEta;
    }

    /// <summary>False when this game version renamed the target readout's field: no target ETA.</summary>
    public static bool FieldFound => LabelField is not null;

    public void Update()
    {
        if ((!_settings.TargetEta.Value && !_settings.WeaponEta.Value && !_settings.MissileEta.Value) || !FieldFound)
        {
            Reset();
            return;
        }

        var hud = SceneSingleton<CombatHUD>.i;
        if (hud == null || !EnsureText(hud))
        {
            return;
        }

        UpdateTarget(hud.aircraft, hud.GetTargetList(), hud.GetWeaponStation());
    }

    private void UpdateTarget(Aircraft? own, List<Unit> targets, WeaponStation? station)
    {
        var target = _label!.enabled && own != null && targets.Count > 0 ? targets[0] : null;
        if (target == null || target.NetworkHQ == own!.NetworkHQ)
        {
            if (_shownTarget is not null)
            {
                _shownTarget = null;
                _eta!.enabled = false;
                _weaponEta!.enabled = false;
            }

            return;
        }

        if (target == _shownTarget && station == _shownStation && targets.Count == _targetCount && Time.unscaledTime < _nextRefreshTime)
        {
            return;
        }

        _nextRefreshTime = Time.unscaledTime + RefreshSeconds;
        _shownTarget = target;
        _shownStation = station;
        _targetCount = targets.Count;
        var line = _settings.TargetEta.Value && targets.Count == 1 && target is Aircraft or Missile && own.NetworkHQ != null && LiveTrack(own.NetworkHQ, target)
            ? EtaLine(own, target)
            : "ETA " + FormationReadout.NoEta;
        SetLine(_eta!, _settings.TargetEta.Value ? line : "");
        SetLine(_weaponEta!, WeaponLine(own, target, station, targets.Count));
    }

    /// <summary>The selected bomb's fall time or the in-flight missile's time (Show weapon ETA), else the beta estimate for a missile not yet fired (Missile ETA).</summary>
    private string WeaponLine(Aircraft own, Unit target, WeaponStation? station, int targets)
    {
        if (station == null || station.WeaponInfo == null || (!_settings.WeaponEta.Value && !_settings.MissileEta.Value))
        {
            return "";
        }

        var info = station.WeaponInfo;
        var timer = WeaponReadout.Select(targets, info.bomb, info.missile, station.Ammo);
        var hq = own.NetworkHQ;
        if (timer == WeaponTimer.None || target.disabled || hq == null || !hq.IsTargetBeingTracked(target) ||
            !hq.TryGetKnownPosition(target, out var known))
        {
            return "";
        }

        if (timer == WeaponTimer.Bomb)
        {
            if (!_settings.WeaponEta.Value)
            {
                return "";
            }

            var height = own.GlobalPosition().y - (known.y + info.airburstHeight);
            return height > 0f ? WeaponReadout.Line(timer, Kinematics.FallTime(height, own.rb.velocity.y)) : "";
        }

        if (_settings.WeaponEta.Value)
        {
            var units = UnitRegistry.allUnits;
            for (var i = units.Count - 1; i >= 0; i--)
            {
                if (units[i] is not Missile missile || missile.owner != own || missile.targetID != target.persistentID ||
                    missile.GetWeaponInfo() != info || missile.disabled)
                {
                    continue;
                }

                var position = missile.GlobalPosition();
                var speed = Vector3.Dot(missile.rb.velocity, FastMath.NormalizedDirection(position, known));
                return WeaponReadout.Line(timer, FastMath.Distance(position, known) / Mathf.Max(speed, 0.1f));
            }
        }

        return _settings.MissileEta.Value && station.Ammo > 0 && _missileEta.Seconds is { } seconds ? WeaponReadout.Estimate(seconds) : "";
    }

    private void SetLine(TextMeshProUGUI text, string line)
    {
        text.enabled = line.Length != 0;
        if (text.enabled)
        {
            if (text.text != line)
            {
                text.text = line;
            }

            text.fontSize = _label!.fontSize;
            text.color = _label.color;
        }
    }

    /// <summary>The side spotted the unit in the last 4 s and tracks it within 20 m: when the target screen shows its closure.</summary>
    private static bool LiveTrack(FactionHQ hq, Unit unit) => hq.IsTargetBeingTracked(unit) && hq.IsTargetPositionAccurate(unit, AccurateWithinMeters);

    private static string EtaLine(Aircraft own, Unit unit) =>
        FormationReadout.EtaLine(FormationReadout.Measure(Numerics(unit.GlobalPosition() - own.GlobalPosition()), Numerics(own.rb.velocity), Numerics(unit.rb.velocity)));

    /// <summary>Takes the texts down; the next update builds new ones.</summary>
    public void Reset()
    {
        if (_eta != null)
        {
            Object.Destroy(_eta.gameObject);
        }

        if (_weaponEta != null)
        {
            Object.Destroy(_weaponEta.gameObject);
        }

        _hud = null;
        _label = null;
        _eta = null;
        _weaponEta = null;
        _shownTarget = null;
        _shownStation = null;
    }

    /// <summary>A new mission brings a new HUD and destroys the old one with the text on it.</summary>
    private bool EnsureText(CombatHUD hud)
    {
        if (hud == _hud && _label != null && _eta != null && _weaponEta != null)
        {
            return true;
        }

        Reset();
        if (LabelField!.GetValue(hud) is not TextMeshProUGUI label)
        {
            return false;
        }

        _hud = hud;
        _label = label;
        _eta = BesideMarkerText("BaanishTargetEta", label, left: false);
        _weaponEta = BesideMarkerText("BaanishWeaponEta", label, left: true);
        return true;
    }

    private static TextMeshProUGUI BesideMarkerText(string name, TextMeshProUGUI label, bool left)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(label.transform, false);
        rect.pivot = new Vector2(left ? 1f : 0f, 0.5f);
        rect.sizeDelta = new Vector2(300f, 100f);
        rect.localPosition = new Vector3(left ? -BesideMarker : BesideMarker, 0f, 0f);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = label.font;
        text.fontSharedMaterial = label.fontSharedMaterial;
        text.fontStyle = label.fontStyle;
        text.raycastTarget = false;
        text.richText = false;
        text.enableWordWrapping = false;
        text.alignment = left ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
        text.enabled = false;
        return text;
    }

    private static System.Numerics.Vector3 Numerics(Vector3 vector) => new(vector.x, vector.y, vector.z);
}
