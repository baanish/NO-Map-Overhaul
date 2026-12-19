using System.Numerics;
using NoMapOverhaul.Runways;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class PatternSlopeTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("the cockpit guide aims at each turn then touchdown, relative to radar height", Heights),
        ("the cockpit guide follows a flipped and delayed base but ignores departures and distant flights", Circuit),
    };

    private static void Heights()
    {
        var corners = new Vector2[6];
        ApproachPattern.Corners(Vector2.Zero, new(0, 2000), true, 4000, 500, 0, 0, corners);
        var downwind = PatternSlope.Guide(new(-4000, 0), -Vector2.UnitY, 500, corners, new(0, 200), 4000);
        Expect(downwind is { } d && d.End == corners[3] && Math.Abs(d.AimHeight + 42.8f) < 0.01f, "level at 1500 ft");
        var onBase = PatternSlope.Guide(new(-2000, -4000), Vector2.UnitX, 400, corners, new(0, 200), 4000);
        Expect(onBase is { } b && b.End == corners[4] && Math.Abs(b.EndHeight + 148) < 0.01f, "252 m at intercept");
        var final = PatternSlope.Guide(new(0, -1800), Vector2.UnitY, 120, corners, new(0, 200), 4000);
        Expect(final is { } f && f.End == new Vector2(0, 200) && f.EndHeight == -120 &&
            Math.Abs(f.AimHeight + 30) < 0.01f, "6 percent down to touchdown");
    }

    private static void Circuit()
    {
        var corners = new Vector2[6];
        ApproachPattern.Corners(Vector2.Zero, new(0, 2000), false, 4000, 500, 0, 1800, corners);
        var guide = PatternSlope.Guide(new(4000, 0), -Vector2.UnitY, 400, corners, Vector2.Zero, 4000);
        Expect(guide?.End == new Vector2(4000, -5800), "right downwind turns later");
        Expect(PatternSlope.Guide(new(0, 200), Vector2.UnitY, 100, corners, Vector2.Zero, 4000) == null, "past touchdown");
        Expect(PatternSlope.Guide(new(0, -12000), Vector2.UnitY, 500, corners, Vector2.Zero, 4000) == null, "outside circuit");
    }
}
