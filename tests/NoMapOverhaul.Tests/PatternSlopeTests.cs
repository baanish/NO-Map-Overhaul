using System.Numerics;
using NoMapOverhaul.Runways;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class PatternSlopeTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("the cockpit guide aims at each turn then touchdown, at heights above the runway", Heights),
        ("the cockpit guide follows a flipped and delayed base but ignores departures and distant flights", Circuit),
        ("the full cockpit pattern marks the turn heights and starts down exactly where the six percent path meets level flight", TurnHeights),
        ("gear-up range is measured from the nearest point on the runway", GearUpRange),
        ("the gear-up slider sets the range in nautical miles", GearUpRangeSetting),
        ("the cockpit follows the map's arcs and marks the target halfway through each turn", Turns),
        ("legs already flown drop off the cockpit pattern and come back past touchdown", FlownLegs),
    };

    private static void Turns()
    {
        var corners = new Vector2[6];
        ApproachPattern.Corners(Vector2.Zero, new(0, 2000), false, 4000, 500, 0, 0, corners);
        var slope = new PatternSlope(corners, new(0, 200), 4000, false, TurnPath.RadiusMeters);
        var cuts = new float[6];
        TurnPath.Cuts(corners, 6, TurnPath.RadiusMeters, cuts);
        var arc = new Vector2[TurnPath.MaxPoints(90)];
        var labels = new[] { "DOWNWIND 1500 ft", "BASE 1500 ft", "FINAL 830 ft" };
        for (var i = 2; i <= 4; i++)
        {
            var count = TurnPath.Arc(corners[i - 1], corners[i], corners[i + 1], cuts[i], arc);
            var turn = slope.Path.Single(p => p.Label == labels[i - 2]).Point;
            Expect(Vector2.Distance(new(turn.X, turn.Z), arc[count / 2]) < 0.01f, "map turn midpoint");
        }
        var downwind = slope.Guide(new(4000, 0), -Vector2.UnitY);
        Expect(downwind is { } d && Math.Abs(d.End.Y + 4000 - TurnPath.RadiusMeters) < 0.01f, "aim line stops at the tangent");
        var early = slope.Guide(new(5000, -4000), -Vector2.UnitX);
        Expect(early is { } e && Math.Abs(e.Aim.X - 4000 + TurnPath.RadiusMeters) < 0.01f, "the aim circle stays on the line before the leg starts");
        var handoff = slope.Path[slope.FinalTurnExit].Point;
        Expect(Math.Abs(handoff.X) < 0.01f && Math.Abs(handoff.Z + 4000 - TurnPath.RadiusMeters) < 0.01f, "stock final begins at the exit tangent");
        Expect(slope.Path.Skip(slope.FinalTurnExit).Count(p => p.Label != null) == 3, "all turn labels stay before the hand-off");
    }

    private static void FlownLegs()
    {
        var corners = new Vector2[6];
        ApproachPattern.Corners(Vector2.Zero, new(0, 2000), false, 4000, 500, 0, 0, corners);
        var slope = new PatternSlope(corners, new(0, 200), 4000, false, TurnPath.RadiusMeters);
        ExpectAhead("before joining", "FINAL 830 ft", "BASE 1500 ft", "DOWNWIND 1500 ft");
        slope.DropFlownLegs(new(4000, 0), -Vector2.UnitY);
        ExpectAhead("on downwind", "FINAL 830 ft", "BASE 1500 ft");
        slope.DropFlownLegs(new(3700, -3700), new(-0.6f, -0.8f));
        ExpectAhead("turning base", "FINAL 830 ft", "BASE 1500 ft");
        slope.DropFlownLegs(new(3744, -3744), new(-0.8f, -0.6f));
        var last = slope.Path[slope.Remaining - 1].Point;
        Expect(Vector2.Distance(new(last.X, last.Z), new(3744, -3744)) < 130f, "the rest of the turn onto base stays");
        slope.DropFlownLegs(new(2000, -4000), -Vector2.UnitX);
        ExpectAhead("on base", "FINAL 830 ft");
        slope.DropFlownLegs(new(0, -4500), Vector2.UnitY);
        ExpectAhead("straight in, before the turn onto final");
        slope.DropFlownLegs(new(0, -2000), Vector2.UnitY);
        ExpectAhead("on final");
        Expect(slope.Remaining == slope.FinalTurnExit + 1, "only the straight final is left");
        slope.DropFlownLegs(new(0, 1500), Vector2.UnitY);
        ExpectAhead("going around", "FINAL 830 ft", "BASE 1500 ft", "DOWNWIND 1500 ft");

        void ExpectAhead(string when, params string[] labels) =>
            Expect(slope.Path.Take(slope.Remaining).Where(p => p.Label != null).Select(p => p.Label).SequenceEqual(labels), when);
    }

    private static void GearUpRange()
    {
        var end = new Vector2(0, 3000);
        var range = new PatternSlope.GearUpRange(4);
        Expect(range.Contains(new(7408, 1500), Vector2.Zero, end), "abeam midfield at the limit");
        Expect(!range.Contains(new(7409, 1500), end, Vector2.Zero), "outside the limit with the opposite end selected");
        Expect(range.Contains(new(0, -7408), Vector2.Zero, end), "four nautical miles before the threshold");
        Expect(!range.Contains(new(0, 10409), Vector2.Zero, end), "past the far end, not an infinite line");
    }

    private static void GearUpRangeSetting()
    {
        var end = new Vector2(0, 3000);
        foreach (var (nm, meters) in new[] { (1f, 1852), (2.5f, 4630), (10f, 18520) })
        {
            var range = new PatternSlope.GearUpRange(nm);
            Expect(range.Contains(new(meters, 1500), Vector2.Zero, end), "at the selected range");
            Expect(!range.Contains(new(meters + 1, 1500), Vector2.Zero, end), "one metre beyond the selected range");
        }
    }

    private static void Heights()
    {
        var corners = new Vector2[6];
        ApproachPattern.Corners(Vector2.Zero, new(0, 2000), true, 4000, 500, 0, 0, corners);
        var slope = new PatternSlope(corners, new(0, 200), 4000, false);
        var downwind = slope.Guide(new(-4000, 0), -Vector2.UnitY);
        Expect(downwind is { } d && d.End == corners[3] && Math.Abs(d.AimHeight - 457.2f) < 0.01f, "level at 1500 ft");
        var onBase = slope.Guide(new(-2000, -4000), Vector2.UnitX);
        Expect(onBase is { } b && b.End == corners[4] && Math.Abs(b.EndHeight - 252) < 0.01f, "252 m at intercept");
        var final = slope.Guide(new(0, -1800), Vector2.UnitY);
        Expect(final is { } f && f.End == new Vector2(0, 200) && f.EndHeight == 0 &&
            Math.Abs(f.AimHeight - 90) < 0.01f, "6 percent down to touchdown");
    }

    private static void Circuit()
    {
        var corners = new Vector2[6];
        ApproachPattern.Corners(Vector2.Zero, new(0, 2000), false, 4000, 500, 0, 1800, corners);
        var slope = new PatternSlope(corners, Vector2.Zero, 4000, false);
        var guide = slope.Guide(new(4000, 0), -Vector2.UnitY);
        Expect(guide?.End == new Vector2(4000, -5800), "right downwind turns later");
        Expect(slope.Guide(new(0, 200), Vector2.UnitY) == null, "past touchdown");
        Expect(slope.Guide(new(0, -12000), Vector2.UnitY) == null, "outside circuit");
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
