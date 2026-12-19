using System;
using System.Globalization;
using System.Numerics;
using NoMapOverhaul.MapTools;

namespace NoMapOverhaul.Runways;

internal sealed class PatternSlope
{
    private const float Grade = 0.06f;
    private readonly (Vector2 End, Vector2 Direction, float Length, float Remaining)[] _legs = new (Vector2, Vector2, float, float)[3];
    private readonly float _level;
    private readonly float _halfWidth;

    public readonly (Vector3 Point, string? Label)[] Path = new (Vector3, string?)[5];
    public int Count { get; }

    public PatternSlope(Vector2[] corners, Vector2 touchdown, float offset, bool metric)
    {
        _halfWidth = offset * 0.5f;
        var levelDistance = Math.Max(1500 * NavFormat.MetersPerFoot / Grade, Vector2.Distance(corners[4], touchdown));
        _level = levelDistance * Grade;
        var remaining = 0f;
        Path[Count++] = (Point(touchdown, 0f), null);
        for (var leg = 2; leg >= 0; leg--)
        {
            var start = corners[leg + 2];
            var end = leg == 2 ? touchdown : corners[leg + 3];
            var length = Vector2.Distance(start, end);
            var direction = (end - start) / length;
            _legs[leg] = (end, direction, length, remaining);
            var bend = levelDistance - remaining;
            if (bend > 0f && bend < length)
            {
                Path[Count++] = (Point(end - direction * bend, _level), null);
            }

            remaining += length;
            var name = leg == 2 ? "FINAL" : leg == 1 ? "BASE" : "DOWNWIND";
            var height = Height(remaining);
            var value = metric ? Math.Round(height / 5) * 5 : Math.Round(height / NavFormat.MetersPerFoot / 10) * 10;
            Path[Count++] = (Point(start, height), name + " " + value.ToString("0", CultureInfo.InvariantCulture) + (metric ? " m" : " ft"));
        }
    }

    private static Vector3 Point(Vector2 ground, float height) => new(ground.X, height, ground.Y);

    private float Height(float remaining) => Math.Min(_level, remaining * Grade);

    public (Vector2 End, float EndHeight, Vector2 Aim, float AimHeight)? Guide(Vector2 at, Vector2 forward, float radarHeight)
    {
        for (var i = _legs.Length - 1; i >= 0; i--)
        {
            var (end, direction, length, remaining) = _legs[i];
            var toEnd = Vector2.Dot(end - at, direction);
            var across = end - at - direction * toEnd;
            if (toEnd > 0f && toEnd <= length + _halfWidth &&
                across.LengthSquared() <= _halfWidth * _halfWidth && Vector2.Dot(forward, direction) > 0.7f)
            {
                var aimBack = toEnd * 0.75f;
                return (end, Height(remaining) - radarHeight,
                    end - direction * aimBack, Height(remaining + aimBack) - radarHeight);
            }
        }
        return null;
    }
}
