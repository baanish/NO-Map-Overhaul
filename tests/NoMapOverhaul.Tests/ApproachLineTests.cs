using System.Numerics;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.MapTools.Runway;
using NoMapOverhaul.Runways;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>
/// The approach line's choice of runway end with a target and one-way runways, its dashes and distance marks in each
/// unit, the traffic pattern's corners and side, the way into the pattern, and the Runway tool that targets an end. Runway 09/27 runs 2 km east from the origin, as in <see cref="Program"/>.
/// </summary>
internal static class ApproachLineTests
{
    private const float Range = 5000f;
    private static readonly RunwayLine EastWest = new(new Vector2(0, 0), new Vector2(2000, 0));
    private static readonly RunwayLine OneWay = new(new Vector2(0, 0), new Vector2(2000, 0), reversable: false);
    private static readonly RunwayLine North = new(new Vector2(0, 3000), new Vector2(2000, 3000));

    public static readonly (string Name, Action Test)[] All =
    {
        ("a one-way runway shows its landing end from either side", OneWayRunwayShowsLandingEnd),
        ("a targeted end shows at any range and with no aircraft flying", TargetedEndShowsAtAnyRange),
        ("a targeted end wins over a nearer runway", TargetedEndWinsOverNearerRunway),
        ("with no aircraft flying and no target there's no line", NoAircraftNoTargetNoLine),
        ("marks fall on every whole kilometre", MarksEveryKilometre),
        ("marks fall on every whole nautical mile and statute mile", MarksEveryMile),
        ("a mark at the line's end when its length is whole units", MarkAtWholeLength),
        ("the first mark names the unit", FirstMarkNamesUnit),
        ("dashes repeat every half unit and the last is cut at the end", DashesEveryHalfUnit),
        ("every mark sits where a dash starts", MarksStartDashes),
        ("marks and then numbers hide as the map zooms out", MarksHideZoomedOut),
        ("clicking near a runway end targets it and clicking again clears it", ClickTargetsAndClears),
        ("clicking a one-way runway targets its landing end", ClickOneWayTargetsLandingEnd),
        ("a click away from every runway keeps the target", ClickAwayKeepsTarget),
        ("clicking another end moves the target", ClickAnotherEndMovesTarget),
        ("Clear and a new mission drop the target", ClearAndNewMissionDropTarget),
        ("the hover mark follows the end under the cursor", HoverFollowsCursor),
        ("the hover mark goes when the cursor leaves the map or the tool is switched off", HoverGoesOffMap),
        ("Left and Right set the targeted end's pattern side", OptionsSetPatternSide),
        ("a left-hand pattern's corners to 09", LeftPatternTo09),
        ("a right-hand pattern mirrors it across the centre line", RightPatternTo09),
        ("the pattern to 27 turns the other way round", LeftPatternTo27),
        ("base turns with the threshold 45 degrees behind, so final is as long as downwind is wide", BaseTurnsAt45Degrees),
        ("a pattern starts on the left, and on the right only on an Annex deck", PatternSideOnLandAndDecks),
        ("parallel runways' patterns start on the sides away from each other", ParallelPatternsTurnApart),
        ("in front of the runway the way in is a straight-in lined up 3 nm out", GuidanceStraightIn),
        ("abeam on the pattern side the way in is a 45 degree entry to midfield downwind", GuidanceDownwind45),
        ("on the other side or behind it the way in crosses midfield onto downwind", GuidanceMidfieldCrosswind),
        ("inside the circuit or on final there's no way in drawn", GuidanceNoneInCircuit),
    };

    private static void OneWayRunwayShowsLandingEnd()
    {
        Expect(ApproachSelector.Select(new[] { OneWay }, new Vector2(6000, 0), Range) is { Reverse: false }, "expected 09 from the east of a one-way runway");
        Expect(ApproachSelector.Select(new[] { OneWay }, new Vector2(1500, 0), Range) is { Reverse: false }, "expected 09 over its far half");
        Expect(ApproachSelector.Select(new[] { OneWay }, new Vector2(-4000, 0), Range) is { Reverse: false }, "expected 09 from the west");
    }

    private static void TargetedEndShowsAtAnyRange()
    {
        var targeted = new ApproachChoice(0, true);
        Expect(ApproachSelector.Select(new[] { EastWest }, new Vector2(80000, 0), Range, targeted) is { RunwayIndex: 0, Reverse: true }, "expected the target 80 km out");
        Expect(ApproachSelector.Select(new[] { EastWest }, null, Range, targeted) is { RunwayIndex: 0, Reverse: true }, "expected the target with no aircraft");
    }

    private static void TargetedEndWinsOverNearerRunway() =>
        Expect(ApproachSelector.Select(new[] { EastWest, North }, new Vector2(-500, 3000), Range, new ApproachChoice(0, false)) is { RunwayIndex: 0, Reverse: false },
            "expected the targeted south runway over the north one underneath");

    private static void NoAircraftNoTargetNoLine() =>
        Expect(ApproachSelector.Select(new[] { EastWest }, null, Range) is null, "expected no line");

    private static void MarksEveryKilometre()
    {
        Expect(ApproachLineLayout.MarkCount(5000f, DistanceUnit.Kilometres, 1f) == 5, "expected 5 marks on a 5 km line");
        ExpectNear(ApproachLineLayout.MarkMeters(1, DistanceUnit.Kilometres), 1000f);
        ExpectNear(ApproachLineLayout.MarkMeters(5, DistanceUnit.Kilometres), 5000f);
    }

    private static void MarksEveryMile()
    {
        Expect(ApproachLineLayout.MarkCount(5000f, DistanceUnit.NauticalMiles, 1f) == 2, "expected 2 marks on a 5 km line in nm");
        ExpectNear(ApproachLineLayout.MarkMeters(1, DistanceUnit.NauticalMiles), 1852f);
        ExpectNear(ApproachLineLayout.MarkMeters(2, DistanceUnit.NauticalMiles), 3704f);
        Expect(ApproachLineLayout.MarkCount(5000f, DistanceUnit.StatuteMiles, 1f) == 3, "expected 3 marks on a 5 km line in miles");
        ExpectNear(ApproachLineLayout.MarkMeters(3, DistanceUnit.StatuteMiles), 4828.032f);
    }

    private static void MarkAtWholeLength()
    {
        Expect(ApproachLineLayout.MarkCount(3704f, DistanceUnit.NauticalMiles, 1f) == 2, "expected a mark at the end of a 2 nm line");
        Expect(ApproachLineLayout.MarkCount(3703f, DistanceUnit.NauticalMiles, 1f) == 1, "expected no mark past the end");
        Expect(ApproachLineLayout.MarkCount(30000f, DistanceUnit.Kilometres, 1f) == ApproachLineLayout.MaxMarks, "expected 30 marks on the longest line");
    }

    private static void FirstMarkNamesUnit()
    {
        ExpectText(ApproachLineLayout.MarkNumber(1, DistanceUnit.Kilometres), "1km");
        ExpectText(ApproachLineLayout.MarkNumber(1, DistanceUnit.NauticalMiles), "1nm");
        ExpectText(ApproachLineLayout.MarkNumber(1, DistanceUnit.StatuteMiles), "1mi");
        ExpectText(ApproachLineLayout.MarkNumber(2, DistanceUnit.NauticalMiles), "2");
        ExpectText(ApproachLineLayout.MarkNumber(30, DistanceUnit.Kilometres), "30");
    }

    private static void DashesEveryHalfUnit()
    {
        Expect(ApproachLineLayout.DashCount(5000f, DistanceUnit.Kilometres) == 10, "expected 10 dashes on 5 km");
        ExpectDash(ApproachLineLayout.Dash(0, 5000f, DistanceUnit.Kilometres), 0f, 300f);
        ExpectDash(ApproachLineLayout.Dash(9, 5000f, DistanceUnit.Kilometres), 4500f, 4800f);

        Expect(ApproachLineLayout.DashCount(5000f, DistanceUnit.NauticalMiles) == 6, "expected 6 dashes on 5 km in nm");
        ExpectDash(ApproachLineLayout.Dash(0, 5000f, DistanceUnit.NauticalMiles), 0f, 555.6f);
        ExpectDash(ApproachLineLayout.Dash(5, 5000f, DistanceUnit.NauticalMiles), 4630f, 5000f);
    }

    private static void MarksStartDashes()
    {
        foreach (var unit in new[] { DistanceUnit.Kilometres, DistanceUnit.NauticalMiles, DistanceUnit.StatuteMiles })
        {
            for (var mark = 1; mark <= ApproachLineLayout.MarkCount(10000f, unit, 1f); mark++)
            {
                ExpectNear(ApproachLineLayout.Dash(mark * 2, 10000f, unit).From, ApproachLineLayout.MarkMeters(mark, unit));
            }
        }
    }

    /// <summary>A kilometre mark needs 8 icon units of screen between marks, and a number 20.</summary>
    private static void MarksHideZoomedOut()
    {
        Expect(ApproachLineLayout.MarkCount(5000f, DistanceUnit.Kilometres, 125f) == 5, "expected marks at 8 icon units apart");
        Expect(ApproachLineLayout.MarkCount(5000f, DistanceUnit.Kilometres, 126f) == 0, "expected no marks under 8 icon units apart");
        Expect(ApproachLineLayout.NumbersShown(DistanceUnit.Kilometres, 50f), "expected numbers at 20 icon units apart");
        Expect(!ApproachLineLayout.NumbersShown(DistanceUnit.Kilometres, 51f), "expected no numbers under 20 icon units apart");
        Expect(ApproachLineLayout.NumbersShown(DistanceUnit.NauticalMiles, 92f), "expected nm numbers at 92 m per icon unit");
    }

    /// <summary>The fake context has 10 m per icon unit, so a click picks a runway within 120 m of its strip.</summary>
    private static void ClickTargetsAndClears()
    {
        var (tool, target) = NewTool(EastWest);
        tool.OnClick(At(-80, 30));
        Expect(target.Targeted is { RunwayIndex: 0, Reverse: false }, $"expected 09 targeted, got {target.Targeted}");
        Expect(tool.Options.Count == 3, "expected Left, Right and Clear while targeted");
        tool.OnClick(At(300, 0));
        Expect(target.Targeted is null, "expected the targeted end clicked again to clear");
        Expect(tool.Options.Count == 0, "expected no buttons with nothing targeted");
    }

    private static void ClickOneWayTargetsLandingEnd()
    {
        var (tool, target) = NewTool(OneWay);
        tool.OnClick(At(2050, 0));
        Expect(target.Targeted is { RunwayIndex: 0, Reverse: false }, "expected the one-way runway's landing end");
    }

    private static void ClickAwayKeepsTarget()
    {
        var (tool, target) = NewTool(EastWest);
        tool.OnClick(At(1900, 0));
        tool.OnClick(At(1000, 500));
        Expect(target.Targeted is { RunwayIndex: 0, Reverse: true }, "expected 27 still targeted after a click 500 m off the runway");
    }

    private static void ClickAnotherEndMovesTarget()
    {
        var (tool, target) = NewTool(EastWest, North);
        tool.OnClick(At(0, 0));
        tool.OnClick(At(2000, 3050));
        Expect(target.Targeted is { RunwayIndex: 1, Reverse: true }, "expected the north runway's east end");
    }

    private static void ClearAndNewMissionDropTarget()
    {
        var (tool, target) = NewTool(EastWest);
        tool.OnClick(At(0, 0));
        tool.OnOption(2);
        Expect(target.Targeted is null, "expected Clear to drop the target");
        tool.OnClick(At(0, 0));
        tool.OnMissionStart();
        Expect(target.Targeted is null, "expected a new mission to drop the target");
    }

    private static void HoverFollowsCursor()
    {
        var (tool, target) = NewTool(EastWest);
        tool.OnPointerMove(At(100, 0));
        tool.OnFrame(new NoLabels());
        Expect(target.Hovered is { RunwayIndex: 0, Reverse: false }, "expected 09 marked");
        tool.OnPointerMove(At(200, 0));
        tool.OnFrame(new NoLabels());
        Expect(target.HoverCalls == 1, "expected no new mark while still on 09");
        tool.OnPointerMove(At(1800, 0));
        tool.OnFrame(new NoLabels());
        Expect(target.Hovered is { RunwayIndex: 0, Reverse: true }, "expected 27 marked");
        tool.OnPointerMove(At(1000, 1000));
        tool.OnFrame(new NoLabels());
        Expect(target.Hovered is null, "expected no mark away from the runway");
    }

    /// <summary>Clicking Clear in the strip takes the cursor off the map, so the mark goes then too.</summary>
    private static void HoverGoesOffMap()
    {
        var (tool, target) = NewTool(EastWest);
        tool.OnPointerMove(At(100, 0));
        tool.OnFrame(new NoLabels());
        tool.OnPointerLeave();
        tool.OnFrame(new NoLabels());
        Expect(target.Hovered is null, "expected no mark once the cursor left the map");
        tool.OnPointerMove(At(100, 0));
        tool.OnFrame(new NoLabels());
        tool.OnDeactivate();
        tool.OnFrame(new NoLabels());
        Expect(target.Hovered is null, "expected no mark once the tool was switched off");
    }

    private static void OptionsSetPatternSide()
    {
        var (tool, target) = NewTool(EastWest);
        Expect(tool.PickedOption == -1, "expected nothing picked with nothing targeted");
        tool.OnClick(At(0, 0));
        Expect(tool.PickedOption == 0, "expected Left picked for a usual end");
        tool.OnOption(1);
        Expect(!target.PatternLeft && tool.PickedOption == 1, "expected Right to put the pattern on the right");
        tool.OnOption(0);
        Expect(target.PatternLeft && tool.PickedOption == 0, "expected Left to put it back");
        Expect(target.Targeted is { RunwayIndex: 0, Reverse: false }, "expected the side buttons to keep the target");
    }

    /// <summary>Downwind 2.5 nm off, so base turns 2.5 nm out, and upwind 0.5 nm past the far end: the settings' defaults.</summary>
    private static void LeftPatternTo09() =>
        ExpectCorners(Pattern(EastWest.Start, EastWest.End, left: true),
            new(2000, 0), new(2926, 0), new(2926, 4630), new(-4630, 4630), new(-4630, 0), new(0, 0));

    private static void RightPatternTo09() =>
        ExpectCorners(Pattern(EastWest.Start, EastWest.End, left: false),
            new(2000, 0), new(2926, 0), new(2926, -4630), new(-4630, -4630), new(-4630, 0), new(0, 0));

    /// <summary>Landing west, left is south.</summary>
    private static void LeftPatternTo27() =>
        ExpectCorners(Pattern(EastWest.End, EastWest.Start, left: true),
            new(0, 0), new(-926, 0), new(-926, -4630), new(6630, -4630), new(6630, 0), new(2000, 0));

    private static void BaseTurnsAt45Degrees()
    {
        var corners = Pattern(EastWest.Start, EastWest.End, left: true);
        var toBaseTurn = corners[3] - corners[5];
        ExpectNear(MathF.Atan2(toBaseTurn.Y, -toBaseTurn.X) * 180f / MathF.PI, 45f);
        ExpectNear(Vector2.Distance(corners[4], corners[5]), Offset);
    }

    private static void PatternSideOnLandAndDecks()
    {
        Expect(ApproachPattern.DefaultLeft(null, ""), "expected a lone runway on the left");
        Expect(ApproachPattern.DefaultLeft(null, "C"), "expected a centre runway on the left");
        Expect(!ApproachPattern.DefaultLeft("AssaultCarrier1", ""), "expected the Annex on the right");
        Expect(ApproachPattern.DefaultLeft("FleetCarrier1", ""), "expected the Hyperion on the left");
        Expect(!ApproachPattern.DefaultLeft("AssaultCarrier1", "L"), "expected the ship, not its lanes, to pick the side");
        Expect(ApproachPattern.DefaultLeft("FleetCarrier1", "R"), "expected the ship, not its lanes, to pick the side");
    }

    /// <summary>06L and 06R a kilometre apart, landing east, then the same runways from the west as 24R and 24L.</summary>
    private static void ParallelPatternsTurnApart()
    {
        var lines = new[] { EastWest, new RunwayLine(new Vector2(0, -1000), new Vector2(2000, -1000)) };
        var north = RunwayNames.ParallelSide(lines, 0);
        var south = RunwayNames.ParallelSide(lines, 1);
        Expect(north == "L" && south == "R", $"expected L and R, got {north} and {south}");
        Expect(ApproachPattern.DefaultLeft(null, north), "expected the north runway's circuit north, on its left landing east");
        Expect(!ApproachPattern.DefaultLeft(null, south), "expected the south runway's circuit south, on its right landing east");
        Expect(!ApproachPattern.DefaultLeft(null, RunwayNames.Mirrored(north)), "expected the north runway's circuit north, on its right landing west");
        Expect(ApproachPattern.DefaultLeft(null, RunwayNames.Mirrored(south)), "expected the south runway's circuit south, on its left landing west");
    }

    private static void GuidanceStraightIn()
    {
        var route = Guidance(new Vector2(-20000, 3000));
        Expect(route.Kind == JoinKind.StraightIn, $"expected a straight-in from 20 km out, got {route.Kind}");
        ExpectPoint(route.Waypoint, new Vector2(-5556, 0));
        ExpectPoint(route.Join, new Vector2(-5556, 0));
    }

    private static void GuidanceDownwind45()
    {
        var route = Guidance(new Vector2(1000, 15000));
        Expect(route.Kind == JoinKind.Downwind45, $"expected a 45 degree entry from abeam on the north, got {route.Kind}");
        ExpectPoint(route.Join, new Vector2(1000, 4630));
        ExpectPoint(route.Waypoint, new Vector2(1000 + 3273.9f, 4630 + 3273.9f));
        Expect(Guidance(new Vector2(-6000, 10000)).Kind == JoinKind.Downwind45, "expected a 45 degree entry from wide of final on the north");
        Expect(Guidance(new Vector2(20000, 500)).Kind == JoinKind.Downwind45, "expected a 45 degree entry from behind the runway, north of its line");
    }

    private static void GuidanceMidfieldCrosswind()
    {
        var route = Guidance(new Vector2(1000, -15000));
        Expect(route.Kind == JoinKind.MidfieldCrosswind, $"expected a midfield crossing from abeam on the south, got {route.Kind}");
        ExpectPoint(route.Waypoint, new Vector2(1000, -4630));
        ExpectPoint(route.Join, new Vector2(1000, 4630));
        Expect(Guidance(new Vector2(20000, -3000)).Kind == JoinKind.MidfieldCrosswind, "expected a midfield crossing from behind the runway, south of its line");
    }

    private static void GuidanceNoneInCircuit()
    {
        Expect(Guidance(new Vector2(1000, 4630)).Kind == JoinKind.None, "expected none on downwind");
        Expect(Guidance(new Vector2(-3000, 100)).Kind == JoinKind.None, "expected none on final");
        Expect(Guidance(new Vector2(2500, 0)).Kind == JoinKind.None, "expected none on upwind");
        Expect(Guidance(new Vector2(1000, 0)).Kind == JoinKind.None, "expected none over the runway");
    }

    private const float Offset = 2.5f * 1852f;

    /// <summary>To 09 with a left-hand pattern, on the north, at the settings' defaults.</summary>
    private static JoinRoute Guidance(Vector2 aircraft) =>
        ApproachGuidance.Choose(aircraft, EastWest.Start, EastWest.End, left: true, Offset, 0.5f * 1852f);

    private static void ExpectPoint(Vector2 actual, Vector2 expected) =>
        Expect(Vector2.Distance(actual, expected) < 1f, $"expected {expected}, got {actual}");

    private static Vector2[] Pattern(Vector2 threshold, Vector2 farEnd, bool left)
    {
        var corners = new Vector2[ApproachPattern.CornerCount];
        ApproachPattern.Corners(threshold, farEnd, left, Offset, 0.5f * 1852f, corners);
        return corners;
    }

    private static void ExpectCorners(Vector2[] actual, params Vector2[] expected)
    {
        for (var i = 0; i < expected.Length; i++)
        {
            Expect(Vector2.Distance(actual[i], expected[i]) < 0.01f, $"expected corner {i} at {expected[i]}, got {actual[i]}");
        }
    }

    private static (RunwayTool Tool, FakeTarget Target) NewTool(params RunwayLine[] runways)
    {
        var target = new FakeTarget(runways);
        return (new RunwayTool(new FakeContext(), target), target);
    }

    private static MapPointer At(float x, float y) => new(new Vector2(x, y), null);

    private static void ExpectNear(float actual, float expected) =>
        Expect(MathF.Abs(actual - expected) < 0.01f, $"expected {expected}, got {actual}");

    private static void ExpectDash((float From, float To) dash, float from, float to)
    {
        ExpectNear(dash.From, from);
        ExpectNear(dash.To, to);
    }

    private sealed class FakeTarget : IRunwayTarget
    {
        public FakeTarget(IReadOnlyList<RunwayLine> lines) => Lines = lines;

        public IReadOnlyList<RunwayLine> Lines { get; }

        public ApproachChoice? Targeted { get; private set; }

        public bool PatternLeft { get; set; } = true;

        public ApproachChoice? Hovered { get; private set; }

        public int HoverCalls { get; private set; }

        public void Target(ApproachChoice? end)
        {
            Targeted = end;
            PatternLeft = true;
        }

        public void Hover(ApproachChoice? end)
        {
            Hovered = end;
            HoverCalls++;
        }
    }

    private sealed class NoLabels : IWorldLabels
    {
        public void Add(Vector3 position, string text, ShapeColor color)
        {
        }

        public void Ring(Vector3 center, float radius, ShapeColor color, object owner)
        {
        }
    }

    private sealed class FakeContext : IMapToolContext
    {
        public ShapeStore Shapes { get; } = new();
        public ShapeColor Color => new(255, 255, 255);
        public float LineWidth => 1.5f;
        public DistanceUnit Units => DistanceUnit.NauticalMiles;
        public float MetersPerIconUnit => 10f;
        public float TextSize => 10f;
        public MapPoint? OwnAircraft => null;

        public bool TryResolve(MapPoint point, out Vector2 position)
        {
            position = point.Position;
            return true;
        }

        public bool TryResolveWorld(MapPoint point, out Vector3 position)
        {
            position = new Vector3(point.Position.X, 0f, point.Position.Y);
            return true;
        }

        public float GroundElevation(Vector2 position) => 0f;

        public bool IsUnitGone(uint unitId) => false;
    }
}
