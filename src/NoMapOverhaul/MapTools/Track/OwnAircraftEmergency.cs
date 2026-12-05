using System;
using System.Collections.Generic;

namespace NoMapOverhaul.MapTools.Track;

/// <summary>
/// The game side of <see cref="EmergencyRules"/>, for the local player's own aircraft only: its fuel from
/// <c>Aircraft.GetFuelLevel</c>, its share of parts gone from <c>PartDamageTracker.GetDetachedRatio</c>, and its
/// engines' damage and failure from the events the cockpit's engine light listens to, on the engines whose thrust and
/// power the aircraft sums (<c>Aircraft.engineStates</c>). The game never repairs an engine in flight, so each engine's
/// state is kept for as long as the player flies that aircraft.
/// </summary>
internal sealed class OwnAircraftEmergency
{
    /// <summary>Below this radar altitude the aircraft is on the ground: the game's own landing guide treats touchdown the same way.</summary>
    private const float AirborneRadarAlt = 1f;

    private readonly List<(IEngine Engine, Action Damaged, Action Failed)> _watched = new();
    private readonly HashSet<IEngine> _damaged = new();
    private readonly HashSet<IEngine> _failed = new();
    private Aircraft? _aircraft;
    private int _engineCount;

    public Emergency Read(Aircraft? aircraft)
    {
        if (!ReferenceEquals(aircraft, _aircraft) || (aircraft != null && aircraft.engineStates.Count != _engineCount))
        {
            Watch(aircraft);
        }

        if (aircraft == null || aircraft.disabled)
        {
            return Emergency.None;
        }

        var fuel = aircraft.GetFuelTanks().Count == 0 ? 1f : aircraft.GetFuelLevel();
        var detached = aircraft.partDamageTracker?.GetDetachedRatio() ?? 0f;
        return EmergencyRules.Infer(new AircraftCondition(fuel, _watched.Count, _failed.Count, _damaged.Count, detached, aircraft.radarAlt < AirborneRadarAlt));
    }

    public void Reset() => Watch(null);

    private void Watch(Aircraft? aircraft)
    {
        foreach (var (engine, damaged, failed) in _watched)
        {
            engine.OnEngineDamage -= damaged;
            engine.OnEngineDisable -= failed;
        }

        _watched.Clear();
        _damaged.Clear();
        _failed.Clear();
        _aircraft = aircraft;
        _engineCount = aircraft != null ? aircraft.engineStates.Count : 0;
        if (aircraft == null)
        {
            return;
        }

        foreach (var engine in aircraft.engineStates)
        {
            if (engine == null || _watched.Exists(watched => ReferenceEquals(watched.Engine, engine)))
            {
                continue;
            }

            Action damaged = () => _damaged.Add(engine);
            Action failed = () => _failed.Add(engine);
            engine.OnEngineDamage += damaged;
            engine.OnEngineDisable += failed;
            _watched.Add((engine, damaged, failed));
        }
    }
}
