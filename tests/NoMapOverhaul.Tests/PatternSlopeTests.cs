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
        ("the full cockpit pattern marks the turn heights and starts down exactly where the six percent path meets level flight", TurnHeights),
    };

    private static void Heights()
    {
        var corners = new Vector2[6];
        ApproachPattern.Corners(Vector2.Zero, new(0, 2000), true, 4000, 500, 0, 0, corners);
        var slope = new PatternSlope(corners, new(0, 200), 4000, false);
        var downwind = slope.Guide(new(-4000, 0), -Vector2.UnitY, 500);
        Expect(downwind is { } d && d.End == corners[3] && Math.Abs(d.AimHeight + 42.8f) < 0.01f, "level at 1500 ft");
        var onBase = slope.Guide(new(-2000, -4000), Vector2.UnitX, 400);
        Expect(onBase is { } b && b.End == corners[4] && Math.Abs(b.EndHeight + 148) < 0.01f, "252 m at intercept");
        var final = slope.Guide(new(0, -1800), Vector2.UnitY, 120);
        Expect(final is { } f && f.End == new Vector2(0, 200) && f.EndHeight == -120 &&
            Math.Abs(f.AimHeight + 30) < 0.01f, "6 percent down to touchdown");
    }

    private static void Circuit()
    {
        var corners = new Vector2[6];
        ApproachPattern.Corners(Vector2.Zero, new(0, 2000), false, 4000, 500, 0, 1800, corners);
        var slope = new PatternSlope(corners, Vector2.Zero, 4000, false);
        var guide = slope.Guide(new(4000, 0), -Vector2.UnitY, 400);
        Expect(guide?.End == new Vector2(4000, -5800), "right downwind turns later");
        Expect(slope.Guide(new(0, 200), Vector2.UnitY, 100) == null, "past touchdown");
        Expect(slope.Guide(new(0, -12000), Vector2.UnitY, 500) == null, "outside circuit");
    }

    private static void TurnHeights()
    {
        var corners = new Vector2[6];
        ApproachPattern.Corners(Vector2.Zero, new(0, 2000), true, 4000, 500, 0, 0, corners);
        var slope = new PatternSlope(corners, new(0, 200), 4000, false);
        Expect(slope.Count == 5 && slope.Path[0].Point == new Vector3(0, 0, 200), "touchdown is the zero height end");
        Expect(slope.Path[1].Label == "FINAL 830 ft" && slope.Path[3].Label == "BASE 1500 ft" &&
            slope.Path[4].Label == "DOWNWIND 1500 ft", "height of each turn");
        Expect(Vector3.Distance(slope.Path[2].Point, new(-3420, 457.2f, -4000)) < 0.01f, "start down on base");
        var metric = new PatternSlope(corners, new(0, 200), 4000, true);
        Expect(metric.Path[1].Label == "FINAL 250 m" && metric.Path[3].Label == "BASE 455 m", "metric heights");
    }
}
