using System;
using System.Collections.Generic;

namespace NoMapOverhaul.Runways;

/// <summary>
/// The landing order an ATC controller keeps for each runway end, and the tracked aircraft that could join it. It stays
/// in the controller's own game: nothing here is shared, and no pilot's slot or circuit depends on it. An aircraft holds
/// one place, on one end, until the controller removes it or a sweep no longer finds it in the air.
/// <typeparamref name="T"/> identifies a runway across changes in the map's list order.
/// </summary>
internal sealed class ArrivalBoard<T> where T : class
{
    private readonly List<(uint Id, T Strip, bool Reverse)> _queue = new();

    /// <summary>The aircraft the last sweep found, each with the end it's expected on and when, where either is known.</summary>
    private readonly Dictionary<uint, (T? Strip, bool Reverse, float? Arrival)> _tracks = new();
    private readonly List<(T Strip, bool Reverse)> _ends = new();
    private readonly List<uint> _rows = new();
    private readonly IComparer<uint> _byArrival;

    public ArrivalBoard() => _byArrival = Comparer<uint>.Create(CompareArrival);

    public IReadOnlyList<(uint Id, T Strip, bool Reverse)> Queue => _queue;

    /// <summary>Every end in use, expected or queued for, in the order the sweep met them.</summary>
    public IReadOnlyList<(T Strip, bool Reverse)> Ends => _ends;

    /// <summary>The end the panel lists, or null while no end is in use, expected or queued for.</summary>
    public (T Strip, bool Reverse)? Shown { get; private set; }

    /// <summary>How many of the last <see cref="Rows"/> are in the queue; the rest are suggestions.</summary>
    public int QueuedCount { get; private set; }

    public void Clear()
    {
        _queue.Clear();
        _tracks.Clear();
        _ends.Clear();
        Shown = null;
    }

    public void BeginSweep()
    {
        _tracks.Clear();
        _ends.Clear();
    }

    public void AddEnd(T strip, bool reverse)
    {
        if (!_ends.Contains((strip, reverse)))
        {
            _ends.Add((strip, reverse));
        }
    }

    public void AddPick(uint id, T strip, bool reverse, (T Strip, bool Reverse, int Place, float Arrival)? estimate) =>
        AddTrack(id, strip, reverse, estimate is { } landing && landing.Strip == strip && landing.Reverse == reverse ? landing.Arrival : null);

    /// <summary>An aircraft in the air, with the end its pilot picked or it's estimated to be landing on, if any.</summary>
    public void AddTrack(uint id, T? strip = null, bool reverse = false, float? arrival = null)
    {
        _tracks[id] = (strip, reverse, arrival);
        if (strip != null)
        {
            AddEnd(strip, reverse);
        }
    }

    /// <summary>
    /// Drops the places of aircraft the sweep didn't find, and every end of a runway that isn't in
    /// <paramref name="runways"/>: one the side lost, or a deck a pilot picked while Carrier approach is off here. The end
    /// shown stays while anything uses it, then gives way to the same runway's other end before any other.
    /// </summary>
    public void EndSweep(IReadOnlyList<T> runways)
    {
        for (var i = _ends.Count - 1; i >= 0; i--)
        {
            if (!Contains(runways, _ends[i].Strip))
            {
                _ends.RemoveAt(i);
            }
        }

        for (var i = _queue.Count - 1; i >= 0; i--)
        {
            var (id, strip, reverse) = _queue[i];
            if (_tracks.ContainsKey(id) && Contains(runways, strip))
            {
                AddEnd(strip, reverse);
            }
            else
            {
                _queue.RemoveAt(i);
            }
        }

        if (Shown is { } shown && _ends.Contains(shown))
        {
            return;
        }

        Shown = Shown is { } gone && _ends.Contains((gone.Strip, !gone.Reverse)) ? (gone.Strip, !gone.Reverse)
            : _ends.Count > 0 ? _ends[0] : null;
    }

    /// <summary>Shows the end <paramref name="step"/> places along the list, going round past either end of it.</summary>
    public void StepShown(int step)
    {
        if (Shown is { } shown && _ends.IndexOf(shown) is >= 0 and var index)
        {
            Shown = _ends[(index + step + _ends.Count) % _ends.Count];
        }
    }

    /// <summary>
    /// Puts an aircraft at the back of the queue for <paramref name="end"/>, the end the player saw when they pressed.
    /// Nothing happens if another end shows by now or the aircraft already has a place.
    /// </summary>
    public void Join(uint id, (T Strip, bool Reverse)? end)
    {
        if (end is { } seen && seen == Shown && Place(id) < 0)
        {
            _queue.Add((id, seen.Strip, seen.Reverse));
        }
    }

    /// <summary>Moves an aircraft to another's place on the same end; those between close up.</summary>
    public void Move(uint id, uint target)
    {
        var from = Place(id);
        var to = Place(target);
        if (from < 0 || to < 0 || from == to || _queue[from].Strip != _queue[to].Strip || _queue[from].Reverse != _queue[to].Reverse)
        {
            return;
        }

        var entry = _queue[from];
        _queue.RemoveAt(from);
        _queue.Insert(to, entry);
    }

    public void Leave(uint id)
    {
        if (Place(id) is >= 0 and var place)
        {
            _queue.RemoveAt(place);
        }
    }

    /// <summary>
    /// The shown end's queue in order, then its suggestions: the soonest estimated arrival first, then pilots' picks. While
    /// <paramref name="adding"/>, every tracked aircraft without a place on any end instead.
    /// </summary>
    public IReadOnlyList<uint> Rows(bool adding)
    {
        _rows.Clear();
        QueuedCount = 0;
        if (Shown is not { } shown)
        {
            return _rows;
        }

        for (var i = 0; !adding && i < _queue.Count; i++)
        {
            if ((_queue[i].Strip, _queue[i].Reverse) == shown)
            {
                _rows.Add(_queue[i].Id);
            }
        }

        QueuedCount = _rows.Count;
        foreach (var pair in _tracks)
        {
            if ((adding || (pair.Value.Strip, pair.Value.Reverse) == shown) && Place(pair.Key) < 0)
            {
                _rows.Add(pair.Key);
            }
        }

        _rows.Sort(QueuedCount, _rows.Count - QueuedCount, _byArrival);
        return _rows;
    }

    /// <summary>"~0:37" to an estimated arrival on the shown end, "PICK" for a pilot who picked it, or nothing.</summary>
    public string Expected(uint id, float now)
    {
        if (!_tracks.TryGetValue(id, out var track) || (track.Strip, track.Reverse) != Shown)
        {
            return string.Empty;
        }

        if (track.Arrival is not { } arrival)
        {
            return "PICK";
        }

        var seconds = Math.Max(0, (int)Math.Ceiling(arrival - now));
        return $"~{seconds / 60}:{seconds % 60:00}";
    }

    private int CompareArrival(uint a, uint b)
    {
        var order = (_tracks[a].Arrival ?? float.PositiveInfinity).CompareTo(_tracks[b].Arrival ?? float.PositiveInfinity);
        return order != 0 ? order : a.CompareTo(b);
    }

    private int Place(uint id)
    {
        for (var i = 0; i < _queue.Count; i++)
        {
            if (_queue[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    private static bool Contains(IReadOnlyList<T> runways, T strip)
    {
        for (var i = 0; i < runways.Count; i++)
        {
            if (ReferenceEquals(runways[i], strip))
            {
                return true;
            }
        }

        return false;
    }
}
