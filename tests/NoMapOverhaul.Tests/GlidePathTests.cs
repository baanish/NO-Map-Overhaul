using System.Numerics;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.Runways;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>
/// The glide path scale: when a pilot is on final, and what the scale reads. The touchdown point is the origin and the
/// pilot lands northbound, heading 360, so final runs south of it. Positions are meters, X east and Y north.
/// </summary>
internal static class GlidePathTests
{
    private const float Nm = 1852f;
    private static readonly Vector2 North = new(0f, 1f);

    public static readonly (string Name, Action Test)[] All =
    {
        ("on final means airborne, up to 10 nm before touchdown, within 10 degrees of the centre line, and heading the landing way", OnFinalPinned),
        ("the scale's caret reaches the end at 100 m off the path and its label reads to 10 ft or 5 m with a sign", ScalePinned),
        ("the pattern's height is the glide path unfolded back along the legs, capped at 1500 ft or the path's height at the final turn", PatternHeightPinned),
        ("the circuit reads the path by place and heading, handing over halfway through the base turn", PatternDeviationPinned),
        ("pilot and controller read height above the runway on the circuit and on final", RunwayHeightPinned),
        ("the same position reads the same over high and low ground, for a runway well above sea level", GroundIgnoredPinned),
    };

    private static bool OnFinal(Vector2 at, float heading = 0f, float height = 300f) => GlidePath.OnFinal(at, heading, height, Vector2.Zero, North);

    private static void OnFinalPinned()
    {
        Expect(OnFinal(new Vector2(0f, -5f * Nm)), "expected 5 nm out on the centre line to be on final");
        Expect(OnFinal(new Vector2(0f, -9.9f * Nm)), "expected 9.9 nm out to be on final");
        Expect(!OnFinal(new Vector2(0f, -10.1f * Nm)), "expected 10.1 nm out to be too far");
        Expect(!OnFinal(new Vector2(0f, 50f)), "expected past the touchdown point to be off final");
        Expect(OnFinal(new Vector2(5f * Nm * 0.17f, -5f * Nm)), "expected 9.6 degrees off the centre line to be on final");
        Expect(!OnFinal(new Vector2(5f * Nm * 0.18f, -5f * Nm)), "expected 10.2 degrees off the centre line to be off final");
        Expect(OnFinal(new Vector2(140f, -300f)), "expected 140 m off the centre line close in to be on final");
        Expect(!OnFinal(new Vector2(160f, -300f)), "expected 160 m off the centre line close in to be off final");
        Expect(OnFinal(new Vector2(0f, -3f * Nm), heading: 29f), "expected a 29 degree crab to be on final");
        Expect(OnFinal(new Vector2(0f, -3f * Nm), heading: 331f), "expected a 29 degree crab the other way to be on final");
        Expect(!OnFinal(new Vector2(0f, -3f * Nm), heading: 31f), "expected 31 degrees off the landing heading to be off final");
        Expect(!OnFinal(new Vector2(0f, -3f * Nm), heading: 180f), "expected flying away from the runway to be off final");
        Expect(OnFinal(new Vector2(0f, -300f), height: 10f), "expected 10 m above touchdown to be on final");
        Expect(!OnFinal(new Vector2(0f, -100f), height: 3f), "expected an aircraft lining up on the ground to be off final");
        Expect(GlidePath.OnFinal(new Vector2(-5f * Nm, 0f), 90f, 300f, Vector2.Zero, new Vector2(1500f, 0f)),
            "expected a landing direction of any length, here eastbound, to work");
    }

    private static void RunwayHeightPinned()
    {
        var corners = new Vector2[ApproachPattern.CornerCount];
        ApproachPattern.Corners(Vector2.Zero, North * 2500f, true, 4630f, 926f, 463f, 0f, corners);
        var downwind = GlidePath.Deviation(new Vector2(-4630f, 0f), 180f, 487.68f, 487.68f, Vector2.Zero, North, corners)!.Value;
        ExpectText(GlidePath.Label(downwind, DistanceUnit.NauticalMiles, signZero: true), "+100ft");
        var final = new Vector2(0f, -3000f);
        var high = GlidePath.Deviation(final, 0f, 205f, 205f, Vector2.Zero, North, corners)!.Value;
        var low = GlidePath.Deviation(final, 0f, 155f, 155f, Vector2.Zero, North, null)!.Value;
        ExpectText(GlidePath.Label(high, DistanceUnit.Kilometres, signZero: true), "+25m");
        ExpectText(GlidePath.Label(low, DistanceUnit.Kilometres, signZero: true), "-25m");
        ExpectNear(GlidePath.Scale(low, DistanceUnit.Kilometres).Caret, -0.25f, "the controller's low reading");
    }

    /// <summary>A runway 800 m above sea level, flown over a 250 m hill and a 300 m deep valley beside it.</summary>
    private static void GroundIgnoredPinned()
    {
        const float runway = 800f;
        var corners = new Vector2[ApproachPattern.CornerCount];
        ApproachPattern.Corners(Vector2.Zero, North * 2500f, true, 4630f, 926f, 463f, 0f, corners);
        foreach (var ground in new[] { runway - 300f, runway, runway + 250f })
        {
            float? Read(Vector2 at, float heading, float altitude) =>
                GlidePath.Deviation(at, heading, altitude - ground, altitude - runway, Vector2.Zero, North, corners);

            ExpectNear(Read(new Vector2(-4630f, 0f), 180f, 1300f)!.Value, 42.8f, $"downwind over ground at {ground} m");
            ExpectNear(Read(new Vector2(-2315f, -4630f), 90f, 1200f)!.Value, -16.7f, $"base over ground at {ground} m");
            ExpectNear(Read(new Vector2(0f, -5000f), 0f, 1080f)!.Value, -20f, $"final over ground at {ground} m");
        }

        ExpectNear(GlidePath.Deviation(new Vector2(0f, -5000f), 0f, 100f, -50f, Vector2.Zero, North, corners)!.Value, -350f,
            "airborne over a valley, below the runway");
        Expect(GlidePath.Deviation(new Vector2(0f, -500f), 0f, 0f, 30f, Vector2.Zero, North, corners) is null,
            "expected an aircraft on ground 30 m above the runway to read nothing");
    }

    private static void PatternHeightPinned()
    {
        ExpectNear(GlidePath.PatternHeight(4930f, 4930f), 295.8f, "the final turn at the glide path's own height");
        ExpectNear(GlidePath.PatternHeight(7245f, 4930f), 434.7f, "halfway along base");
        ExpectNear(GlidePath.PatternHeight(7620f, 4930f), 457.2f, "where the descent starts");
        ExpectNear(GlidePath.PatternHeight(14190f, 4930f), 457.2f, "level at 1500 ft on downwind");
        ExpectNear(GlidePath.PatternHeight(20000f, 10330f), 619.8f, "a long final's final turn raising the cap");
    }

    /// <summary>
    /// A left-hand circuit to a 2500 m runway at the default size: downwind 2.5 nm (4630 m) west of the centre line,
    /// upwind 0.5 nm past the far end and 0.25 nm beside, and the touchdown point 300 m past the threshold.
    /// </summary>
    private static float? Pattern(Vector2 at, float heading, float height = 400f, float stagger = 0f)
    {
        var corners = new Vector2[ApproachPattern.CornerCount];
        ApproachPattern.Corners(Vector2.Zero, new Vector2(0f, 2500f), true, 4630f, 926f, 463f, stagger, corners);
        return GlidePath.PatternDeviation(at, heading, height, height, new Vector2(0f, 300f), corners);
    }

    private static void PatternDeviationPinned()
    {
        ExpectText(Label(Pattern(new Vector2(-4630f, 0f), 180f, height: 457.2f)), "0ft");
        ExpectText(Label(Pattern(new Vector2(-4630f, 0f), 180f, height: 500f)), "+140ft");
        ExpectText(Label(Pattern(new Vector2(-2315f, -4630f), 90f)), "-110ft");
        ExpectText(Label(Pattern(new Vector2(-10f, -4630f), 90f, height: 295.8f)), "0ft");
        ExpectText(Label(Pattern(new Vector2(-2315f, -4630f - 5400f), 90f, stagger: 5400f)), "-720ft");
        ExpectText(Label(Pattern(new Vector2(-4630f, -4630f), 136f)), "-190ft");
        ExpectText(Label(Pattern(new Vector2(-4630f, -4630f), 134f)), "-190ft");
        ExpectNear(Pattern(new Vector2(-4630f + 2300f, -4630f), 134f)!.Value, 400f - 0.06f * 7260f, "on base 15 m short of halfway");
        Expect(Pattern(new Vector2(-4630f, -2000f), 136f) is not null, "expected 44 degrees off downwind to be downwind");
        Expect(Pattern(new Vector2(-4630f, -2000f), 134f) is null, "expected 46 degrees off downwind, away from base, to read nothing");
        Expect(Pattern(new Vector2(-2315f, -4630f), 31f) is not null, "expected 59 degrees off base to be base");
        Expect(Pattern(new Vector2(-2315f, -4630f), 29f) is null, "expected 61 degrees off base to read nothing");
        Expect(Pattern(new Vector2(-4630f + 2300f, 0f), 180f) is not null, "expected 2300 m inside downwind to be on it");
        Expect(Pattern(new Vector2(-4630f + 2400f, 0f), 180f) is null, "expected 2400 m inside downwind, past half the offset, to be off it");
        ExpectText(Label(Pattern(new Vector2(463f, 1000f), 0f)), "-190ft");
        ExpectText(Label(Pattern(new Vector2(-2000f, 3426f), 270f)), "-190ft");
        Expect(Pattern(new Vector2(0f, 1000f), 0f) is null, "the runway itself is not upwind");
        ExpectText(GlidePath.Label(25f, DistanceUnit.Kilometres, signZero: true), "+25m");
        ExpectText(GlidePath.Label(-25f, DistanceUnit.NauticalMiles, signZero: true), "-80ft");
        ExpectText(GlidePath.Label(-1f, DistanceUnit.NauticalMiles, signZero: true), "+0ft");
        Expect(Pattern(new Vector2(-4630f, 0f), 180f, height: 5f) is null, "expected an aircraft on the ground to read nothing");
        var tight = new Vector2[ApproachPattern.CornerCount];
        ApproachPattern.Corners(Vector2.Zero, new Vector2(0f, 2500f), true, 926f, 926f, 463f, 0f, tight);
        foreach (var heading in new[] { 134.99f, 135.01f })
        {
            ExpectNear(GlidePath.PatternDeviation(new Vector2(-790f, -790f), heading, 200f, 200f, new Vector2(0f, 300f), tight)!.Value,
                69.81f, "halfway around a tight base turn");
        }
    }

    private static string Label(float? deviation) => deviation is { } value ? GlidePath.Label(value, DistanceUnit.NauticalMiles) : "null";

    private static void ExpectNear(float actual, float expected, string what) =>
        Expect(MathF.Abs(actual - expected) < 0.05f, $"expected {what} at {expected} m, got {actual}");

    private static void ScalePinned()
    {
        var high = GlidePath.Scale(36.6f, DistanceUnit.NauticalMiles);
        ExpectText(high.Text, "+120ft");
        Expect(MathF.Abs(high.Caret - 0.366f) < 1e-4f, $"expected the caret 0.366 up, got {high.Caret}");
        var low = GlidePath.Scale(-24.4f, DistanceUnit.StatuteMiles);
        ExpectText(low.Text, "-80ft");
        Expect(low.Caret < 0f, "expected the caret below centre when low");
        ExpectText(GlidePath.Scale(250f, DistanceUnit.NauticalMiles).Text, "+820ft");
        Expect(GlidePath.Scale(250f, DistanceUnit.NauticalMiles).Caret == 1f, "expected the caret at the top past full scale");
        Expect(GlidePath.Scale(-250f, DistanceUnit.NauticalMiles).Caret == -1f, "expected the caret at the bottom past full scale");
        ExpectText(GlidePath.Scale(1.4f, DistanceUnit.NauticalMiles).Text, "0ft");
        ExpectText(GlidePath.Scale(-1.4f, DistanceUnit.NauticalMiles).Text, "0ft");
        ExpectText(GlidePath.Scale(36.6f, DistanceUnit.Kilometres).Text, "+35m");
        ExpectText(GlidePath.Scale(-22.5f, DistanceUnit.Kilometres).Text, "-25m");
    }
}
