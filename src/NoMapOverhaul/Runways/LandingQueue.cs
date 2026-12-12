using System;
using System.Collections.Generic;
using System.Numerics;

namespace NoMapOverhaul.Runways;

/// <summary>One local ATC view. T identifies a runway across changes in the map's list order.</summary>
internal sealed class LandingQueue<T> where T : class
{
    private readonly List<(T Strip, bool Reverse, Vector2 Threshold, Vector2 Axis, float Elevation)> _ends = new();
    private readonly Dictionary<uint, (T Strip, bool Reverse, int Slot)> _picks = new();
    private readonly HashSet<(T, bool, int)> _reserved = new();
    private Dictionary<uint, Track> _previous = new();
    private Dictionary<uint, Track> _current = new();
    private int _session;
    private float _now;

    private struct Track
    {
        public Vector2 Position;
        public float Altitude;
        public float Time;
        public T? Strip;
        public bool Reverse;
        public int Hits;
        public float Eta;
        public string? Intent;
    }

    public void Clear()
    {
        _previous.Clear();
        _current.Clear();
        _ends.Clear();
        _picks.Clear();
        _reserved.Clear();
    }

    public void Begin(int session, float now)
    {
        if (session != _session || now < _now || now - _now > 3)
        {
            Clear();
        }

        _session = session;
        _now = now;
        (_previous, _current) = (_current, _previous);
        _current.Clear();
        _ends.Clear();
        _picks.Clear();
        _reserved.Clear();
    }

    public void Add(T strip, RunwayLine line, float startHeight, float endHeight)
    {
        var direction = line.End - line.Start;
        if (!(direction.LengthSquared() > 1) || !float.IsFinite(direction.LengthSquared())) return;
        var axis = Vector2.Normalize(direction);
        _ends.Add((strip, false, line.Start, axis, startHeight));
        if (line.Reversable) _ends.Add((strip, true, line.End, -axis, endHeight));
    }

    public void Pick(uint id, T strip, bool reverse, int slot)
    {
        if (slot < 1 || slot > ApproachPattern.SlotCount || !_picks.TryAdd(id, (strip, reverse, slot))) return;
        _reserved.Add((strip, reverse, slot));
        _current.Remove(id);
    }

    public void Observe(uint id, Vector2 position, float altitude, float speed, float heading)
    {
        if (_picks.ContainsKey(id) || !(speed >= 35 && speed <= 150 && heading >= 0 && heading <= 360 &&
            float.IsFinite(altitude) && float.IsFinite(position.X) && float.IsFinite(position.Y))) return;

        var next = new Track { Position = position, Altitude = altitude, Time = _now };
        _current[id] = next;
        if (!_previous.TryGetValue(id, out var last)) return;

        var elapsed = _now - last.Time;
        if (elapsed > 3) return;
        if (elapsed < 1)
        {
            // Between samples, never retain a confirmed end that has left the friendly list.
            if (last.Strip != null)
            {
                foreach (var end in _ends)
                {
                    if (end.Strip != last.Strip || end.Reverse != last.Reverse) continue;
                    if (altitude - end.Elevation < GlidePath.MinHeightMeters || altitude > last.Altitude + 2 ||
                        Vector2.Dot(end.Threshold - position, end.Axis) <= 0) return;
                    _current[id] = last;
                    return;
                }

                return;
            }

            _current[id] = last;
            return;
        }

        var velocity = (position - last.Position) / elapsed;
        var descent = (last.Altitude - altitude) / elapsed;
        if (!(descent >= 1 && descent <= 16 && velocity.Length() <= speed * 1.6f)) return;

        var radians = heading * MathF.PI / 180;
        var nose = new Vector2(MathF.Sin(radians), MathF.Cos(radians));
        foreach (var end in _ends)
        {
            var delta = end.Threshold - position;
            var along = Vector2.Dot(delta, end.Axis);
            var side = delta - along * end.Axis;
            var cross = side.Length();
            var height = altitude - end.Elevation;
            if (!(along > 0 && along <= 10000 && cross <= 5000 && height >= GlidePath.MinHeightMeters &&
                height <= 50 + delta.Length() * 0.10f)) continue;

            var closing = Vector2.Dot(velocity, end.Axis);
            var final = GlidePath.OnFinal(position, heading, height, end.Threshold, end.Axis) &&
                closing >= speed * 0.8f && (velocity - closing * end.Axis).Length() <= speed * 0.25f &&
                cross <= MathF.Max(100, along * 0.06f);
            var inbound = cross > 0 ? side / cross : Vector2.Zero;
            var pattern = along >= 1500 && along <= 6000 && cross >= 500 &&
                Vector2.Dot(nose, inbound) >= 0.94f && Vector2.Dot(velocity, inbound) >= speed * 0.8f;
            if (!final && !pattern) continue;
            if (next.Strip != null) return; // Two plausible ends. Leave only the fresh baseline.

            next.Strip = end.Strip;
            next.Reverse = end.Reverse;
            next.Hits = last.Strip == end.Strip && last.Reverse == end.Reverse ? last.Hits + 1 : 1;
            next.Eta = final ? along / closing : (along + cross) / speed;
            next.Intent = pattern ? "BASE LOW" : cross <= 75 && MathF.Abs(height - along * 0.06f) <= 40 &&
                Vector2.Dot(nose, end.Axis) >= 0.985f ? "FINAL HIGH" : "FINAL MED";
        }

        _current[id] = next;
    }

    public (T Strip, bool Reverse, string Label)? Lookup(uint id, float now)
    {
        if (now < _now || now - _now > 3) return null;
        if (_picks.TryGetValue(id, out var pick)) return (pick.Strip, pick.Reverse, $"PICK #{pick.Slot}");
        if (!_current.TryGetValue(id, out var track) || track.Strip == null || track.Hits < 2) return null;

        var rank = 1;
        foreach (var pair in _current)
        {
            var other = pair.Value;
            if (other.Hits >= 2 && other.Strip == track.Strip && other.Reverse == track.Reverse &&
                (other.Eta < track.Eta || (other.Eta == track.Eta && pair.Key < id))) rank++;
        }

        for (var slot = 1; slot <= rank; slot++)
        {
            if (_reserved.Contains((track.Strip, track.Reverse, slot))) rank++;
        }

        return (track.Strip, track.Reverse, $"EST #{rank} {track.Intent}");
    }
}
