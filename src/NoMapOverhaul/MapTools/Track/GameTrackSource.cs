using System.Collections.Generic;
using NoMapOverhaul.Airbases;
using NoMapOverhaul.Runways;
using FlatVector = System.Numerics.Vector2;
using WorldVector = System.Numerics.Vector3;

namespace NoMapOverhaul.MapTools.Track;

/// <summary>
/// The game side of <see cref="TrackTool"/>. It reads a tracked aircraft the way the game's own map tooltip does
/// (<c>MapToolTip.RefreshAirUnitTooltip</c>: <c>Unit.speed</c> and the heading of <c>unit.transform</c>), and only for
/// an aircraft on the player's side, whose position the game shows exactly. With no side, as a spectator, the map
/// shows every unit where it is, so every aircraft may be tracked.
/// </summary>
internal sealed class GameTrackSource : ITrackSource
{
    private readonly ModSettings _settings;
    private readonly List<AirbaseFix> _airbases = new();
    private readonly Dictionary<string, string> _shortNames = new();

    public GameTrackSource(ModSettings settings) => _settings = settings;

    public float Time => UnityEngine.Time.time;

    public int MaxTracks => _settings.MapToolMaxTracks.Value;

    public bool Shown => DynamicMap.mapMaximized || _settings.MapToolTracksOnMinimap.Value;

    public bool TryRead(uint unitId, out AircraftReading reading)
    {
        reading = default;
        if (!UnitRegistry.TryGetUnit(new PersistentID { Id = unitId }, out var unit) || unit == null || unit.disabled ||
            unit is not Aircraft aircraft || aircraft.definition == null)
        {
            return false;
        }

        var map = SceneSingleton<DynamicMap>.i;
        var hq = map != null ? map.HQ : null;
        if (hq != null && aircraft.NetworkHQ != hq)
        {
            return false;
        }

        var global = aircraft.GlobalPosition();
        reading = new AircraftReading(aircraft.unitName ?? string.Empty, aircraft.definition.unitName ?? string.Empty,
            new WorldVector(global.x, global.y, global.z), aircraft.speed, aircraft.transform.eulerAngles.y);
        return true;
    }

    /// <summary>
    /// The side's airbases in use, carriers included, by the short names the HUD callout uses
    /// (<see cref="RunwayNames.AbbreviateAirbase"/>). A carrier with no airbase name goes by its ship's.
    /// </summary>
    public IReadOnlyList<AirbaseFix> Airbases()
    {
        _airbases.Clear();
        var map = SceneSingleton<DynamicMap>.i;
        var hq = map != null ? map.HQ : null;
        if (hq == null)
        {
            return _airbases;
        }

        foreach (var airbase in hq.GetAirbases())
        {
            if (airbase.disabled || airbase.center == null)
            {
                continue;
            }

            var name = AirbaseLabelOverlay.NameOf(airbase) ?? (airbase.TryGetAttachedUnit(out var ship) && ship != null ? ship.unitName : null);
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            if (!_shortNames.TryGetValue(name!, out var shortName))
            {
                shortName = RunwayNames.AbbreviateAirbase(name!);
                _shortNames.Add(name!, shortName);
            }

            var center = airbase.center.GlobalPosition();
            _airbases.Add(new AirbaseFix(shortName, new FlatVector(center.x, center.z)));
        }

        return _airbases;
    }
}
