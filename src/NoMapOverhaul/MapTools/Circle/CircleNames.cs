using System;
using System.Collections.Generic;

namespace NoMapOverhaul.MapTools.Circle;

internal interface ICircleNames
{
    string? CircleName(CircleShape circle);
}

internal sealed class CircleNames
{
    private readonly Dictionary<uint, CircleShape> _largest = new();
    private IReadOnlyList<MapShape> _local = Array.Empty<MapShape>();
    private IReadOnlyList<MapShape> _received = Array.Empty<MapShape>();
    private string _channel = string.Empty;
    private float _otherOpacity;

    public void Update(IReadOnlyList<MapShape> local, IReadOnlyList<MapShape> received, string channel, float otherOpacity)
    {
        if (ReferenceEquals(local, _local) && ReferenceEquals(received, _received) &&
            channel == _channel && otherOpacity == _otherOpacity)
        {
            return;
        }

        _local = local;
        _received = received;
        _channel = channel;
        _otherOpacity = otherOpacity;
        _largest.Clear();
        Collect(local);
        Collect(received);
    }

    public bool IsLargest(CircleShape circle) =>
        _largest.TryGetValue(circle.Center.UnitId, out var leader) && ReferenceEquals(leader, circle);

    private void Collect(IReadOnlyList<MapShape> shapes)
    {
        for (var i = shapes.Count - 1; i >= 0; i--)
        {
            if (shapes[i] is not CircleShape circle || !circle.Center.IsAnchored || circle.Color.A == 0 ||
                (circle.Channel != _channel && (byte)(circle.Color.A * _otherOpacity) == 0) ||
                !float.IsFinite(circle.Radius) || circle.Radius <= 0f)
            {
                continue;
            }

            var unit = circle.Center.UnitId;
            if (!_largest.TryGetValue(unit, out var leader) || circle.Radius > leader.Radius)
            {
                _largest[unit] = circle;
            }
        }
    }
}
