using System;
using System.Collections.Generic;
using System.Linq;

namespace NoMapOverhaul.Runways;

internal interface IArrivalQueue<T> where T : class
{
    IReadOnlyList<(uint Id, T Strip, bool Reverse)> Entries { get; }
    void Add(uint id, T strip, bool reverse);
    void Move(uint id, uint target);
    void Remove(uint id);
    void Clear();
}

internal sealed class LocalArrivalQueue<T> : IArrivalQueue<T> where T : class
{
    private readonly List<(uint Id, T Strip, bool Reverse)> _entries = new();

    public IReadOnlyList<(uint Id, T Strip, bool Reverse)> Entries => _entries;

    public void Add(uint id, T strip, bool reverse)
    {
        if (Index(id) < 0) _entries.Add((id, strip, reverse));
    }

    public void Move(uint id, uint target)
    {
        var from = Index(id);
        var to = Index(target);
        if (from < 0 || to < 0 || from == to) return;
        var entry = _entries[from];
        if (entry.Strip != _entries[to].Strip || entry.Reverse != _entries[to].Reverse) return;
        _entries.RemoveAt(from);
        _entries.Insert(to, entry);
    }

    public void Remove(uint id)
    {
        var index = Index(id);
        if (index >= 0) _entries.RemoveAt(index);
    }

    public void Clear() => _entries.Clear();

    private int Index(uint id)
    {
        for (var i = 0; i < _entries.Count; i++)
            if (_entries[i].Id == id) return i;
        return -1;
    }
}

internal sealed class ArrivalBoard<T> where T : class
{
    private readonly Dictionary<uint, (T? Strip, bool Reverse, float? Arrival)> _tracks = new();
    private readonly List<(T Strip, bool Reverse)> _ends = new();
    private readonly List<uint> _rows = new();
    private readonly HashSet<uint> _queued = new();
    private readonly IComparer<uint> _byArrival;

    public ArrivalBoard(IArrivalQueue<T> queue)
    {
        Queue = queue;
        _byArrival = Comparer<uint>.Create(CompareArrival);
    }

    public IArrivalQueue<T> Queue { get; }
    public IReadOnlyList<(T Strip, bool Reverse)> Ends => _ends;
    public int QueuedCount { get; private set; }

    public void Begin()
    {
        _tracks.Clear();
        _ends.Clear();
    }

    public void Use(T strip, bool reverse)
    {
        if (!_ends.Contains((strip, reverse))) _ends.Add((strip, reverse));
    }

    public void Track(uint id, T? strip = null, bool reverse = false, float? arrival = null)
    {
        _tracks[id] = (strip, reverse, arrival);
        if (strip != null) Use(strip, reverse);
    }

    public void Finish(IReadOnlyList<T> runways)
    {
        for (var i = Queue.Entries.Count - 1; i >= 0; i--)
        {
            var entry = Queue.Entries[i];
            if (!runways.Contains(entry.Strip) || !_tracks.ContainsKey(entry.Id)) Queue.Remove(entry.Id);
            else Use(entry.Strip, entry.Reverse);
        }
    }

    public IReadOnlyList<uint> Rows((T Strip, bool Reverse) end, bool adding)
    {
        _rows.Clear();
        QueuedCount = 0;
        if (end.Strip == null) return _rows;
        _queued.Clear();
        foreach (var entry in Queue.Entries)
        {
            _queued.Add(entry.Id);
            if (!adding && (entry.Strip, entry.Reverse) == end) _rows.Add(entry.Id);
        }

        QueuedCount = _rows.Count;
        foreach (var pair in _tracks)
        {
            if (_queued.Contains(pair.Key)) continue;
            var track = pair.Value;
            if (adding || (track.Strip, track.Reverse) == end) _rows.Add(pair.Key);
        }

        if (adding) _rows.Sort();
        else _rows.Sort(QueuedCount, _rows.Count - QueuedCount, _byArrival);
        return _rows;
    }

    private int CompareArrival(uint a, uint b)
    {
        var result = (_tracks[a].Arrival ?? float.PositiveInfinity).CompareTo(_tracks[b].Arrival ?? float.PositiveInfinity);
        return result != 0 ? result : a.CompareTo(b);
    }

    public string Estimate(uint id, (T Strip, bool Reverse) end, float now)
    {
        if (!_tracks.TryGetValue(id, out var track) || (track.Strip, track.Reverse) != end) return "--";
        if (track.Arrival is not { } arrival) return "PICK";
        var seconds = Math.Max(0, (int)Math.Ceiling(arrival - now));
        return $"~{seconds / 60}:{seconds % 60:00}";
    }
}
