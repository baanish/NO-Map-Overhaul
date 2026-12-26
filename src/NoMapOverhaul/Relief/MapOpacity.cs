using System;

namespace NoMapOverhaul.Relief;

internal static class MapOpacity
{
    // The game blends in linear light. Scale the cockpit's visible brightness, not its linear intensity.
    public static float Alpha(float original, float setting) =>
        setting == 1f ? original : Math.Max(0f, 1f - (1f - original) * MathF.Pow(2f - setting, 2.2f));
}
