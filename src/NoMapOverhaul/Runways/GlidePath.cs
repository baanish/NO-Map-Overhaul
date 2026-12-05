using System;
using System.Globalization;
using NoMapOverhaul.MapTools;
using FlatVector = System.Numerics.Vector2;

namespace NoMapOverhaul.Runways;

/// <summary>
/// The scale beside a tracked pilot's data block in ATC mode, read like an ILS glide slope needle: the caret is
/// <see cref="Caret"/> of the way from the centre to the top (high) or bottom (low), and <see cref="Text"/> is the
/// signed deviation beside it, such as "+120ft".
/// </summary>
public readonly struct GlideScale : IEquatable<GlideScale>
{
    public GlideScale(float caret, string text)
    {
        Caret = caret;
        Text = text;
    }

    /// <summary>From -1, the bottom of the scale, to 1, the top. 0 is on the glide path.</summary>
    public float Caret { get; }

    public string Text { get; }

    public bool Equals(GlideScale other) => Caret == other.Caret && Text == other.Text;

    public override bool Equals(object? obj) => obj is GlideScale other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(Caret, Text);
}

/// <summary>
/// When a pilot counts as on final, and how far off the glide path reads on the scale. The deviation itself is the
/// game's own: <c>RunwayUsage.GetGlideslopeError</c>, the height above a path rising 6 m per 100 m (about 3.4°) back
/// from the runway end's touchdown point, which is what the game's AI flies and its HUD glide slope draws. Positive is high.
/// </summary>
public static class GlidePath
{
    /// <summary>
    /// Final reaches 10 nm out from the touchdown point, as far as ATC tracks aircraft round an airbase
    /// (<see cref="AtcView.TrackRadius"/>). The path is about 3,600 ft up there.
    /// </summary>
    public const float FinalMeters = AtcView.TrackRadius;

    /// <summary>How far off the extended centre line, seen from the touchdown point, still counts as final: about a localizer's width.</summary>
    public const float FinalDegrees = 10f;

    /// <summary>Close in, final is at least this wide either side of the centre line, so a pilot a little off it over the threshold stays on.</summary>
    public const float MinHalfWidthMeters = 150f;

    /// <summary>The pilot's heading is within this of the landing direction, so crossing the final or flying away from the runway doesn't count.</summary>
    public const float HeadingDegrees = 30f;

    /// <summary>
    /// The pilot is at least this high above the touchdown point. An aircraft lining up for takeoff on the same end sits
    /// a few meters above it, the height of its gear; one on the path 300 m out is 18 m up.
    /// </summary>
    public const float MinHeightMeters = 10f;

    /// <summary>A deviation this large puts the caret at the end of the scale, about 330 ft: the label still reads the full number.</summary>
    public const float FullScaleMeters = 100f;

    /// <summary>
    /// The pilot is on final: airborne, ahead of the touchdown point and within <see cref="FinalMeters"/> of it, inside
    /// the final's wedge round the extended centre line, and heading the landing way.
    /// </summary>
    /// <param name="aircraft">Global meters: X east, Y north.</param>
    /// <param name="heading">Degrees true.</param>
    /// <param name="height">Meters above the touchdown point.</param>
    /// <param name="touchdown">The game's touchdown point, global meters.</param>
    /// <param name="landing">The landing direction, any length.</param>
    public static bool OnFinal(FlatVector aircraft, float heading, float height, FlatVector touchdown, FlatVector landing)
    {
        if (height < MinHeightMeters || landing.LengthSquared() <= 0f)
        {
            return false;
        }

        landing = FlatVector.Normalize(landing);
        var relative = aircraft - touchdown;
        var outward = -FlatVector.Dot(relative, landing);
        if (outward <= 0f || outward > FinalMeters)
        {
            return false;
        }

        var lateral = MathF.Abs(relative.X * landing.Y - relative.Y * landing.X);
        if (lateral > MathF.Max(MinHalfWidthMeters, outward * MathF.Tan(FinalDegrees * MathF.PI / 180f)))
        {
            return false;
        }

        var radians = heading * MathF.PI / 180f;
        var facing = new FlatVector(MathF.Sin(radians), MathF.Cos(radians));
        return FlatVector.Dot(facing, landing) >= MathF.Cos(HeadingDegrees * MathF.PI / 180f);
    }

    /// <summary>The scale for a deviation in meters, positive high: the label to 10 ft, or to 5 m in metric units.</summary>
    public static GlideScale Scale(float deviation, DistanceUnit unit) =>
        new(Math.Clamp(deviation / FullScaleMeters, -1f, 1f), Label(deviation, unit));

    /// <summary>"+120ft", "-80ft", "+35m", or "0ft" on the path.</summary>
    public static string Label(float deviation, DistanceUnit unit)
    {
        var metric = unit == DistanceUnit.Kilometres;
        var step = metric ? 5.0 : 10.0;
        var value = (long)(Math.Round((metric ? deviation : deviation / NavFormat.MetersPerFoot) / step, MidpointRounding.AwayFromZero) * step);
        return (value > 0 ? "+" : string.Empty) + value.ToString(CultureInfo.InvariantCulture) + (metric ? "m" : "ft");
    }
}
