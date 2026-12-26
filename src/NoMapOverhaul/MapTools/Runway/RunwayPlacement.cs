using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using NoMapOverhaul.Runways;

namespace NoMapOverhaul.MapTools.Runway;

internal sealed class RunwayPlacement
{
    private readonly List<(Vector2[] Road, int Segment, Vector2 Start)> _roads = new();
    private readonly float _reach;
    private readonly Vector2 _start;

    public RunwayPlacement(Vector2 start, float metersPerUnit)
    {
        _start = start;
        _reach = Math.Min(50f, 8f * metersPerUnit);
    }

    public void AddRoad<T>(IReadOnlyList<T> points, Func<T, Vector2> flat)
    {
        if (points.Count < 2) return;
        var last = flat(points[0]);
        var nearest = _reach * _reach;
        var segment = 0;
        var start = _start;
        for (var i = 1; i < points.Count; i++)
        {
            var next = flat(points[i]);
            var projected = Project(_start, last, next);
            var distance = Vector2.DistanceSquared(projected, _start);
            if (distance < nearest)
            {
                nearest = distance;
                segment = i;
                start = projected;
            }
            last = next;
        }
        if (segment == 0) return;
        var road = new Vector2[points.Count];
        for (var i = 0; i < road.Length; i++) road[i] = flat(points[i]);
        _roads.Add((road, segment, start));
    }

    public bool Snap(Vector2 cursor, out RunwayLine line)
    {
        line = new RunwayLine(_start, cursor);
        var best = float.MaxValue;
        foreach (var (road, segment, start) in _roads)
        {
            var nearest = _reach * _reach;
            var end = cursor;
            var last = 0;
            for (var i = 1; i < road.Length; i++)
            {
                var point = Project(cursor, road[i - 1], road[i]);
                var distance = Vector2.DistanceSquared(cursor, point);
                if (distance < nearest)
                {
                    nearest = distance;
                    last = i;
                    end = point;
                }
            }
            var cost = nearest + Vector2.DistanceSquared(_start, start);
            if (last == 0 || cost >= best || start == end) continue;
            var candidate = new RunwayLine(start, end);
            var i0 = Math.Min(segment, last);
            var i1 = Math.Max(segment, last);
            while (i0 < i1 && candidate.DistanceTo(road[i0]) <= 5f) i0++;
            if (i0 != i1) continue;
            best = cost;
            line = candidate;
        }
        return best < float.MaxValue;
    }

    private static Vector2 Project(Vector2 point, Vector2 a, Vector2 b)
    {
        var delta = b - a;
        var length = delta.LengthSquared();
        return length == 0f ? a : a + Math.Clamp(Vector2.Dot(point - a, delta) / length, 0f, 1f) * delta;
    }

    public static string Readout(RunwayLine line, float rise, DistanceUnit unit, bool snapped)
    {
        var length = Vector2.Distance(line.Start, line.End);
        var grade = (100f * rise / length).ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture);
        var heading = NavFormat.Bearing(NavFormat.BearingDegrees(line.Start, line.End));
        return $"{(snapped ? "Road" : "Free")}  {NavFormat.Distance(length, unit)}  {heading}  grade {grade}%";
    }
}
