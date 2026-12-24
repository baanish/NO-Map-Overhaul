using System;
using System.Collections.Generic;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.MapTools.Runway;
using NoMapOverhaul.Sharing;
using UnityEngine;
using FlatVector = System.Numerics.Vector2;

namespace NoMapOverhaul.Runways;

/// <summary>
/// Runs the <see cref="LandingQueue"/> on each map refresh from the teammates' runway picks, and words the order the
/// map shows beside a runway end. With Landing queue off, a refresh reads the setting and nothing else.
/// </summary>
internal sealed class LandingOrder
{
    /// <summary>How long a slot is held once the wheels touch, so a bounce doesn't lose it.</summary>
    private const float GroundSeconds = 5f;

    /// <summary>How often the order is worded again with nothing in it changed, for a Steam name the game has only now learned.</summary>
    private const float RewordSeconds = 5f;

    private readonly ModSettings _settings;
    private readonly MapToolHost _host;
    private readonly ReceivedDrawings _received;
    private readonly Func<ulong, string?> _ownerName;
    private readonly LandingQueue _queue = new();
    private readonly List<(ulong Sender, RunwayPick Pick)> _picks = new();
    private readonly List<LandingQueue.Entry> _others = new();
    private readonly List<(int Slot, string Name)> _pilots = new();
    private readonly Dictionary<(string Airbase, int Runway, bool Reverse), string?> _orders = new();
    private int _picksVersion = -1;
    private float _lastAirborne;
    private float _wordedAt;
    private RunwayPick? _wordedFor;
    private bool _wordedWhole;
    private int _namesVersion;

    public LandingOrder(ModSettings settings, MapToolHost host, Func<ulong, string?> ownerName)
    {
        _settings = settings;
        _host = host;
        _received = host.Received;
        _ownerName = ownerName;
    }

    /// <summary>Where the aircraft flies its pattern from: its position in the air, and for <see cref="GroundSeconds"/> after a touchdown from the queue.</summary>
    public FlatVector? InPattern(Aircraft? aircraft, FlatVector? flying)
    {
        if (flying != null)
        {
            _lastAirborne = Time.time;
            return flying;
        }

        if (_queue.Slot == 0 || aircraft == null || aircraft.disabled || Time.time - _lastAirborne > GroundSeconds)
        {
            return null;
        }

        var global = aircraft.transform.GlobalPosition();
        return new FlatVector(global.x, global.z);
    }

    /// <summary>Takes the player out of the queue. A pilot who was waiting goes back to slot 1, as with a new target.</summary>
    public void Leave(ApproachRunways runways)
    {
        _queue.Leave();
        runways.Queued = false;
        if (runways.Slot > ApproachPattern.SlotCount)
        {
            runways.Slot = 1;
        }
    }

    /// <summary>Sets the player's slot at the end they target, and returns its ticket, 0 out of the queue. An orbit has no slot to take.</summary>
    public int Update(ApproachRunways runways, uint aircraft, string airbase, int runway, bool reverse, bool orbit)
    {
        if (!_settings.LandingQueue.Value || orbit)
        {
            Leave(runways);
            return 0;
        }

        ReadPicks();
        _others.Clear();
        foreach (var (_, pick) in _picks)
        {
            if (IsAt(pick, airbase, runway, reverse) && pick.Aircraft.UnitId != aircraft)
            {
                _others.Add(new LandingQueue.Entry(pick.Aircraft.UnitId, pick.Slot, pick.Ticket));
            }
        }

        var mission = NetworkSceneSingleton<MissionManager>.i;
        _queue.Update(_host.SharingEligible, (aircraft, airbase, runway, reverse), runways.Slot, _others, RunwayPick.TicketAt(mission != null ? mission.MissionTime : 0f));
        if (_queue.Slot == 0)
        {
            Leave(runways);
            return 0;
        }

        runways.Slot = _queue.Slot;
        runways.Queued = true;
        return _queue.Ticket;
    }

    /// <summary>The order at one runway end, or null with fewer than two pilots flying to it. <paramref name="own"/> is the player's pick.</summary>
    public string? At(string airbase, int runway, bool reverse, RunwayPick? own)
    {
        if (!_settings.LandingQueue.Value)
        {
            return null;
        }

        var whole = DynamicMap.mapMaximized;
        if (ReadPicks() || !ReferenceEquals(own, _wordedFor) || whole != _wordedWhole || _namesVersion != SharedDisplayNames.Version || Time.unscaledTime - _wordedAt > RewordSeconds)
        {
            _orders.Clear();
            _wordedFor = own;
            _wordedWhole = whole;
            _namesVersion = SharedDisplayNames.Version;
            _wordedAt = Time.unscaledTime;
        }

        var end = (airbase, runway, reverse);
        if (_orders.TryGetValue(end, out var order))
        {
            return order;
        }

        _pilots.Clear();
        if (own != null && IsAt(own, airbase, runway, reverse))
        {
            _pilots.Add((own.Slot, "You"));
        }

        foreach (var (sender, pick) in _picks)
        {
            if (IsAt(pick, airbase, runway, reverse))
            {
                _pilots.Add((pick.Slot, _received.IsBlocked(sender) ? "Blocked player" : _ownerName(sender) ?? "Teammate"));
            }
        }

        order = LandingQueue.Order(_pilots, whole ? LandingQueue.FullMapName : LandingQueue.MinimapName);
        _orders.Add(end, order);
        return order;
    }

    private bool ReadPicks()
    {
        var changed = _picksVersion != _received.Version;
        if (changed)
        {
            _picksVersion = _received.Version;
            _received.CollectPicks(_picks);
        }

        changed |= _picks.RemoveAll(static teammate => HasLeft(teammate.Pick.Aircraft.UnitId)) > 0;
        if (changed)
        {
            _orders.Clear();
        }

        return changed;
    }

    /// <summary>
    /// The teammate has ejected or lost the aircraft, both of which the game tells every client. Their own game can go on
    /// sending the pick, as releases before 0.8.0 do. One this game hasn't been sent yet still counts.
    /// </summary>
    private static bool HasLeft(uint aircraft) =>
        UnitRegistry.TryGetPersistentUnit(new PersistentID { Id = aircraft }, out var known) &&
        (known.unit == null || known.unit.disabled || (known.unit is Aircraft flown && flown.HasEjected()));

    private static bool IsAt(RunwayPick pick, string airbase, int runway, bool reverse) =>
        !pick.Orbit && pick.Runway == runway && pick.Reverse == reverse && pick.Airbase == airbase;
}
