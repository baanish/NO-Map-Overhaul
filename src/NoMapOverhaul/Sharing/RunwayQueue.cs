using System;
using System.Collections.Generic;
using NoMapOverhaul.MapTools.Runway;
using NoMapOverhaul.Runways;

namespace NoMapOverhaul.Sharing;

internal sealed class RunwayClaim
{
    public RunwayClaim(string channel, string airbase, int runway, bool reverse, long joined, int slot)
    {
        Channel = channel; Airbase = airbase; Runway = runway; Reverse = reverse; Joined = joined; Slot = slot;
    }

    public readonly string Channel;
    public readonly string Airbase;
    public readonly int Runway;
    public readonly bool Reverse;
    public readonly long Joined;
    public readonly int Slot;

    public bool Valid => Airbase.Length is > 0 and <= RunwayPick.MaxAirbaseLength &&
        Runway is >= 0 and <= byte.MaxValue && Joined > 0 && Joined <= DateTime.MaxValue.Ticks &&
        Slot is >= 1 and <= ApproachPattern.SlotCount;

    public bool Matches(string channel, string airbase, int runway, bool reverse) =>
        Channel == channel && Airbase == airbase && Runway == runway && Reverse == reverse;
}

/// <summary>Rebuild from one live claim per authenticated sender. Earlier pilots keep their stagger when a gap opens.</summary>
internal sealed class RunwayQueue
{
    private readonly List<(ulong Id, RunwayClaim Claim)> _pilots = new();
    private readonly ulong[] _slots = new ulong[ApproachPattern.SlotCount];
    private bool _joining;
    private int _manual;
    private uint _aircraft;
    public RunwayClaim? Local { get; private set; }
    public int Slot { get; private set; }
    public bool Waiting => Local != null && Slot == 0;
    public IReadOnlyList<ulong> Slots => _slots;
    public int Count => _pilots.Count;

    public void Begin(RunwayPick? pick, string channel, int manual, long now)
    {
        _pilots.Clear();
        Array.Clear(_slots, 0, _slots.Length);
        Slot = 0;
        _joining = false;
        if (pick == null || channel.Length == 0) Local = null;
        else if (Local == null || _aircraft != pick.Aircraft.UnitId || manual != _manual ||
            !Local.Matches(channel, pick.Airbase, pick.Runway, pick.Reverse))
        {
            _joining = true;
            Local = new RunwayClaim(channel, pick.Airbase, pick.Runway, pick.Reverse, now, manual);
        }
        _manual = manual;
        _aircraft = pick?.Aircraft.UnitId ?? 0;
    }

    public void Add(ulong id, RunwayClaim? claim)
    {
        if (Local != null && claim != null && claim.Matches(Local.Channel, Local.Airbase, Local.Runway, Local.Reverse))
        {
            // A slow clock must not put a new pilot ahead of claims already seen. Once sent, the ticket stays fixed.
            if (_joining && claim.Joined >= Local.Joined && claim.Joined < DateTime.MaxValue.Ticks)
                Local = new RunwayClaim(Local.Channel, Local.Airbase, Local.Runway, Local.Reverse, claim.Joined + 1, Local.Slot);
            _pilots.Add((id, claim));
        }
    }

    public void Resolve(ulong localId)
    {
        if (Local == null) return;
        _pilots.Add((localId, Local));
        _pilots.Sort((a, b) => a.Claim.Joined == b.Claim.Joined
            ? a.Id.CompareTo(b.Id) : a.Claim.Joined.CompareTo(b.Claim.Joined));
        foreach (var pilot in _pilots)
        {
            var index = pilot.Claim.Slot - 1;
            if (_slots[index] != 0) index = Array.IndexOf(_slots, 0UL);
            if (index < 0) break;
            _slots[index] = pilot.Id;
            if (pilot.Id == localId) Slot = index + 1;
        }
        if (Slot != 0 && Local.Slot != Slot)
            Local = new RunwayClaim(Local.Channel, Local.Airbase, Local.Runway, Local.Reverse, Local.Joined, Slot);
    }
}
