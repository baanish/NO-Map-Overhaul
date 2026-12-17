using System.Numerics;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.MapTools.Pen;
using NoMapOverhaul.MapTools.Racetrack;
using NoMapOverhaul.Sharing;
using NoMapOverhaul.Tracking;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>
/// The racetrack tool. Positions are meters, X east and Y north. The fake map has 10 m per icon unit, so a click within
/// 60 m of the start, or within 60 m of the inbound leg's line for the width, places nothing.
/// </summary>
internal static class RacetrackToolTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("three clicks place a racetrack as one pen line", ThreeClicksPlaceRacetrack),
        ("the racetrack lies on the side of the third click", RacetrackLiesOnClickedSide),
        ("the racetrack's arrowhead points along the inbound leg", ArrowheadPointsInbound),
        ("clicking the start again cancels a racetrack, and a click on the leg's line places nothing", RacetrackCancelsAndNeedsWidth),
        ("a racetrack reaches teammates as a pen line", RacetrackSharesAsPenLine),
    };

    private static PenStroke Place(Vector2 start, Vector2 fix, Vector2 side)
    {
        var map = new FakeContext();
        var tool = new RacetrackTool(map);
        tool.OnClick(At(start));
        tool.OnClick(At(fix));
        Expect(map.Shapes.Shapes.Count == 0, "expected nothing placed before the width is picked");
        tool.OnClick(At(side));
        Expect(map.Shapes.Shapes.Count == 1 && map.Shapes.Shapes[0] is PenStroke, "expected one pen line after the third click");
        Expect(!tool.InProgress, "expected the tool ready for the next racetrack");
        return (PenStroke)map.Shapes.Shapes[0];
    }

    private static void ThreeClicksPlaceRacetrack()
    {
        var stroke = Place(new Vector2(0, 0), new Vector2(0, 1000), new Vector2(500, 600));
        Expect(stroke.PointCount == RacetrackOutline.PointCount, $"expected {RacetrackOutline.PointCount} points, got {stroke.PointCount}");
        var points = stroke.Points;
        ExpectNear(points[0], new Vector2(0, 500), "the arrow's tip halfway along the inbound leg");
        ExpectNear(points[1], new Vector2(0, 1000), "the fix");
        ExpectNear(points[1 + RacetrackOutline.TurnSegments / 2], new Vector2(250, 1250), "the far side of the turn past the fix");
        ExpectNear(points[1 + RacetrackOutline.TurnSegments], new Vector2(500, 1000), "the outbound leg's start");
        ExpectNear(points[2 + RacetrackOutline.TurnSegments], new Vector2(500, 0), "the outbound leg's end");
        ExpectNear(points[2 + RacetrackOutline.TurnSegments + RacetrackOutline.TurnSegments / 2], new Vector2(250, -250), "the far side of the turn before the start");
        ExpectNear(points[2 + 2 * RacetrackOutline.TurnSegments], new Vector2(0, 0), "the inbound leg's start");
        foreach (var point in points)
        {
            var fromCenter = Vector2.Distance(point, new Vector2(250, 1000));
            Expect(point.Y <= 1000 || Math.Abs(fromCenter - 250) < 0.5f, $"expected {point} on the turn's half circle");
        }
    }

    private static void RacetrackLiesOnClickedSide()
    {
        var points = Place(new Vector2(0, 0), new Vector2(1000, 0), new Vector2(300, 400)).Points;
        ExpectNear(points[1 + RacetrackOutline.TurnSegments], new Vector2(1000, 400), "a left-hand pattern north of an eastbound leg");
        ExpectNear(points[1 + RacetrackOutline.TurnSegments / 2], new Vector2(1200, 200), "the turn past the fix");
    }

    private static void ArrowheadPointsInbound()
    {
        var points = Place(new Vector2(0, 0), new Vector2(0, 1000), new Vector2(-400, 0)).Points;
        var tip = new Vector2(0, 500);
        var arm = RacetrackOutline.ArrowSize * 400f;
        ExpectNear(points[^5], new Vector2(0, 0), "the outline closing at the inbound leg's start");
        ExpectNear(points[^4], tip, "the inbound leg running on to the tip");
        ExpectNear(points[^3], new Vector2(0.6f * arm, 500 - arm), "one arm behind the tip");
        ExpectNear(points[^2], tip, "the line back at the tip");
        ExpectNear(points[^1], new Vector2(-0.6f * arm, 500 - arm), "the other arm behind the tip");
    }

    private static void RacetrackCancelsAndNeedsWidth()
    {
        var map = new FakeContext();
        var tool = new RacetrackTool(map);
        tool.OnClick(At(new Vector2(0, 0)));
        Expect(tool.InProgress, "expected a placed start in progress");
        tool.OnClick(At(new Vector2(30, 30)));
        Expect(!tool.InProgress && map.Shapes.Shapes.Count == 0, "expected the start clicked again to cancel");

        tool.OnClick(At(new Vector2(0, 0)));
        tool.OnClick(At(new Vector2(0, 1000)));
        tool.OnClick(At(new Vector2(50, 2000)));
        Expect(tool.InProgress && map.Shapes.Shapes.Count == 0, "expected a click on the leg's line to place nothing");
        tool.OnClick(At(new Vector2(80, 500)));
        Expect(map.Shapes.Shapes.Count == 1, "expected a click past the reach to place the racetrack");
    }

    private static void RacetrackSharesAsPenLine()
    {
        var stroke = Place(new Vector2(-2000, 3000), new Vector2(4000, -1000), new Vector2(0, -2000));
        stroke.Channel = "a";
        var packet = new DrawingPacket(DrawingPacketKind.Snapshot, new SharedMissionEpoch(37, 1234.5, 7), Guid.NewGuid(), Guid.NewGuid(), 1,
            Array.Empty<string>(), new MapShape[] { stroke });
        Expect(DrawingProtocol.TryEncode(packet, out var bytes), "expected the racetrack to encode");
        Expect(DrawingProtocol.TryDecode(bytes, out var decoded) && decoded!.Shapes[0] is PenStroke, "expected a pen line to decode");
        var received = (PenStroke)decoded!.Shapes[0];
        Expect(received.PointCount == stroke.PointCount, "expected every point to arrive");
        for (var i = 0; i < stroke.PointCount; i++)
        {
            Expect(received.Points[i] == stroke.Points[i], $"expected point {i} unchanged");
        }
    }

    private static MapPointer At(Vector2 position) => new(position, null);

    private static void ExpectNear(Vector2 actual, Vector2 expected, string what) =>
        Expect(Vector2.Distance(actual, expected) < 1f, $"expected {what} at {expected}, got {actual}");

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
    }
}
