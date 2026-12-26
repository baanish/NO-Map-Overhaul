using System;
using System.Numerics;

namespace NoMapOverhaul.Relief;

internal static class MapLight
{
    public const int Initial = 315;
    public const int Step = 15;

    public static int Bearing(int degrees) => ((degrees % 360 + 360 + Step / 2) % 360) / Step * Step;

    public static Vector3 Sun(int bearing)
    {
        float azimuth = Bearing(bearing) * (MathF.PI / 180f);
        float horizontal = MathF.Sqrt(0.75f);
        return new Vector3(MathF.Sin(azimuth) * horizontal, MathF.Cos(azimuth) * horizontal, 0.5f);
    }
}
