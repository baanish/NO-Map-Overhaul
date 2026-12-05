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
