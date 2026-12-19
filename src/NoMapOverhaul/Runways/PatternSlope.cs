using System;
using System.Numerics;

namespace NoMapOverhaul.Runways;

internal static class PatternSlope
{
    public static (Vector2 End, float EndHeight, Vector2 Aim, float AimHeight)? Guide(
        Vector2 at, Vector2 forward, float radarHeight, Vector2[] corners, Vector2 touchdown, float offset)
    {
        var final = Vector2.Distance(corners[4], touchdown);
        var level = Math.Max(457.2f, final * 0.06f);
        var remaining = 0f;
        for (var leg = 4; leg >= 2; leg--)
        {
            var start = corners[leg];
            var end = leg == 4 ? touchdown : corners[leg + 1];
            var length = Vector2.Distance(start, end);
            var direction = (end - start) / length;
            var toEnd = Vector2.Dot(end - at, direction);
            var across = end - at - direction * toEnd;
            if (toEnd > 0f && toEnd <= length + offset * 0.5f &&
                across.LengthSquared() <= offset * offset * 0.25f && Vector2.Dot(forward, direction) > 0.7f)
            {
                var aimBack = toEnd * 0.75f;
                return (end, Math.Min(level, remaining * 0.06f) - radarHeight,
                    end - direction * aimBack, Math.Min(level, (remaining + aimBack) * 0.06f) - radarHeight);
            }

            remaining += length;
        }

        return null;
    }
}
