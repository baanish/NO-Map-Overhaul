using System.Numerics;
using NoMapOverhaul.MapTools;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class PilotLayoutTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("a runway number stays by its threshold while the name and supply symbols make room", RunwayAndName),
        ("both marked runway numbers clear the road and a bend beyond either end at every heading", StripHeadings),
        ("marked runway numbers move together around traffic and hold their side while panning", StripTraffic),
        ("all four numbers, the bearing and both radii stay on a crowded minimap", CrowdedMinimap),
        ("captions move, then wrap, then shrink one step before accepting overlap", FittingOrder),
        ("a boxed-in measurement takes the least-covered spot clear of aircraft", LeastCovered),
        ("a bearing clears a circle by sliding toward the tail of its own arrow", BearingByTail),
        ("a long note wraps at its pin and keeps every word and typed line break", FullNote),
        ("a note pinned at the centre of a circle wraps only when it would cross the rim", CentreNote),
        ("a vehicle range can use a free diagonal when all four sides of its ring are busy", DiagonalRange),
        ("all full map waypoint numbers stay beside their points even among aircraft", FullWaypoints),
        ("later minimap waypoint numbers stay visible and take precedence over circle captions", MinimapWaypoints),
        ("a crowded waypoint clears the jets and approach tick before it covers either", CrowdedWaypoint),
        ("the pilot layout spreads blocked captions across frames in priority order", SearchBudget),
        ("a moving distance keeps its side until blocked and never moves its tick", MovingMark),
        ("the landing order steps clear of traffic and never hides", LandingOrder),
        ("the glide reading stays beside the aircraft and keeps its clear side as it moves", MovingGlide),
        ("a label entering the minimap clears an icon whose centre is still outside", MinimapEdge),
        ("the pilot layout avoids route legs and circle rims without moving their points", Drawings),
        ("switching to the controller layout restores full size and the original slots", Controller),
    };

    private static readonly LabelBox Area = LabelBox.Around(Vector2.Zero, new Vector2(200));
    private static readonly LabelBox[] Clear = Array.Empty<LabelBox>();

    private static void RunwayAndName()
    {
        var runway = new PlacedLabel
        {
            Role = PilotRole.ActiveRunway, Anchor = LabelAnchor.Note(Vector2.Zero), HalfSize = new(6, 5), Offset = new(0, -14),
        };
        var name = new PlacedLabel
        {
            Role = PilotRole.Airbase, Anchor = LabelAnchor.Note(Vector2.Zero), Offset = new(0, -22),
            HalfSize = new(70, 8),
        };
        var area = LabelBox.Around(Vector2.Zero, new Vector2(80, 45));
        var icon = LabelBox.Around(new Vector2(0, -14), new Vector2(2, 4));
        new LabelLayout().Place(new() { name, runway }, new[] { icon }, area);
        Expect(runway.Slot >= 0 && !runway.Box.Overlaps(icon) && runway.Center.Length() <= 21, "number left its end or hit the icon");
        Expect(name.Slot >= 0 && name.HalfSize.X == 70 && !name.Box.Overlaps(runway.Box), "the full name and glyphs need one free box");
    }

    private static List<PlacedLabel> Strip(Vector2 axis, bool patternLeft, float length = 120)
    {
        var half = new Vector2(6, 5);
        var (inset, side) = LabelLayout.StripOffsets(axis, length, 6, half, patternLeft);
        var end = axis * (length / 2) - inset;
        var a = new PlacedLabel { Role = PilotRole.ActiveRunway, Anchor = LabelAnchor.Note(-end), Offset = side, HalfSize = half };
        var b = new PlacedLabel { Role = PilotRole.Runway, Anchor = LabelAnchor.Note(end), Offset = side, HalfSize = half };
        a.OtherStripEnd = b;
        b.OtherStripEnd = a;
        return new() { a, b };
    }

    private static void StripHeadings()
    {
        var layout = new LabelLayout();
        for (var degrees = 0; degrees < 360; degrees += 5)
        foreach (var left in new[] { true, false })
        {
            var angle = degrees * MathF.PI / 180;
            var axis = new Vector2(MathF.Sin(angle), MathF.Cos(angle));
            var clearSide = new Vector2(axis.Y, -axis.X) * (left ? 1 : -1);
            var labels = Strip(axis, left);
            layout.Place(labels, Clear, Area);
            for (var i = 0; i < 2; i++)
            {
                var label = labels[i];
                var end = axis * (i == 0 ? -60 : 60);
                var bend = end * 1.02f;
                Expect(Vector2.Dot(label.Center, clearSide) > 0 && !label.Box.Grown(3).Crosses(-axis * 100, axis * 100),
                    "both numbers clear the strip and final on the side away from the pattern");
                Expect(!label.Box.Grown(3).Crosses(bend, bend + clearSide * 40), "the road can turn just past the end");
                Expect(!label.Small && Vector2.Distance(end, label.Center) < 21, "full size at the right end");
            }
        }
    }

    private static void StripTraffic()
    {
        var labels = Strip(Vector2.UnitY, true);
        var layout = new LabelLayout();
        var icon = LabelBox.Around(new Vector2(14, 50), new Vector2(5));
        layout.Place(labels, new[] { icon }, Area);
        Expect(labels.All(l => l.Center.X < 0), "a blocked far number brings both to the free side");
        layout.Place(labels, null, Area);
        layout.Place(labels, Clear, Area);
        Expect(labels.All(l => l.Center.X < 0), "a pan and a clear map keep the side");
        layout.Place(labels, new[] { icon }, Area, new() { (new(-14, -90), new(-14, -20)) });
        Expect(labels[0].Center.X > 0 && labels[1].Center.X < 0, "split only when the approach line and icon block opposite sides");
        labels = Strip(Vector2.UnitY, true, 10);
        layout.Place(labels, Clear, Area);
        Expect(!labels[0].Box.Overlaps(labels[1].Box) && labels[0].Center.Y < labels[1].Center.Y, "short strips keep distinct ends");
    }

    private static void CrowdedMinimap()
    {
        var layout = new LabelLayout();
        var map = LabelBox.Around(Vector2.Zero, new Vector2(140));
        var labels = new List<PlacedLabel>
        {
            new() { Anchor = LabelAnchor.Ring(new(70, 55), 36), HalfSize = new(18, 6), Text = "1.0nm" },
            new() { Anchor = LabelAnchor.Ring(new(-65, 70), 40), HalfSize = new(56, 6), WrappedHalf = new(32, 12), Text = "AFV APC range, 1.0nm" },
            new() { Anchor = LabelAnchor.Bearing(new(120, -35), new(10, 10)), HalfSize = new(30, 7), WrappedHalf = new(20, 13), Text = "297° 3.0nm" },
        };
        for (var i = 0; i < 4; i++)
            labels.Add(new PlacedLabel { Anchor = LabelAnchor.Waypoint(new(-100 + i * 35, -70 + i * 30)), HalfSize = new(3, 5), Order = i, Text = (i + 1).ToString() });
        layout.IndexCaptionAreas(labels, map);
        foreach (var caption in labels)
            layout.AddIcon(LabelBox.Around(caption.Anchor.Point, new Vector2(10)).Grown(LabelLayout.IconMargin));
        layout.Place(labels, new[] { map }, map);
        foreach (var caption in labels)
            Expect(caption.Slot >= 0 && map.Nearest(caption.Box.Min) == caption.Box.Min && map.Nearest(caption.Box.Max) == caption.Box.Max,
                caption.Text + " must fit on the map even when every spot is blocked");
        Expect(!labels[2].Box.Crosses(labels[2].Anchor.From, labels[2].Anchor.Point), "keep the bearing off its arrow");
    }

    private static void FittingOrder()
    {
        var layout = new LabelLayout();
        var range = new PlacedLabel { Anchor = LabelAnchor.Ring(Vector2.Zero, 30), HalfSize = new(40, 6), WrappedHalf = new(22, 12) };
        var labels = new List<PlacedLabel> { range };
        var block = LabelBox.Around(new(36, 40), new(2));
        layout.Place(labels, new[] { block }, Area);
        Expect(range.Slot == 1 && !range.Wrapped && !range.Small, "try moving before wrapping");
        var narrow = LabelBox.Around(Vector2.Zero, new Vector2(24, 60));
        layout.Place(labels, Clear, narrow);
        Expect(range.Wrapped && !range.Small && range.Slot == 1, "wrap before shrinking");
        layout.Place(labels, Clear, LabelBox.Around(Vector2.Zero, new Vector2(21, 60)));
        Expect(range.Small && range.Wrapped && range.TextScale == 0.9f, "one smaller step");
        var kept = range.Box;
        layout.Place(labels, Clear, LabelBox.Around(Vector2.Zero, new Vector2(22.5f, 60)));
        Expect(range.Box.Equals(kept), "a marginal opening must not toggle size or side");
        layout.Place(labels, Clear, Area);
        Expect(!range.Small && !range.Wrapped && range.Slot == 1, "restore full size once clear");
    }

    private static void FullNote()
    {
        const string text = "Hold east of field";
        Expect(LabelLayout.WrapText(text) == "Hold east\nof field", "wrap between words without cutting the note");
        Expect(LabelLayout.WrapText("Hold\neast of field") == null && LabelLayout.WrapText("Hold") == null, "respect typed lines and single words");
        var layout = new LabelLayout();
        var note = new PlacedLabel { Anchor = LabelAnchor.Note(Vector2.Zero), Text = text, HalfSize = new(55, 7), WrappedHalf = new(28, 14) };
        var name = new PlacedLabel { Role = PilotRole.Airbase, Anchor = LabelAnchor.Note(new(0, 30)), Offset = new(0, -22), HalfSize = new(40, 8) };
        var labels = new List<PlacedLabel> { name, note };
        layout.Place(labels, new[] { LabelBox.Around(new(45, 0), new(5)) }, Area);
        Expect(note.Wrapped && note.Slot >= 0 && note.Text == text && note.Center == Vector2.Zero, "keep every word at the pin");
        Expect(!name.Box.Overlaps(note.Box), "the base should give way to the note");
        layout.Place(labels, Clear, Area);
        Expect(!note.Wrapped && note.HalfSize.X == 55 && note.Center == Vector2.Zero, "one line fits again");
    }

    private static void CentreNote()
    {
        var layout = new LabelLayout();
        var point = new Vector2(15, 30);
        var note = new PlacedLabel
        {
            Anchor = LabelAnchor.Note(point), Text = "Hold east of field", HalfSize = new(47.5f, 5.525f), WrappedHalf = new(24.25f, 10.5f),
        };
        var circle = new PlacedLabel { Anchor = LabelAnchor.Ring(point, 50.87f), HalfSize = new(18, 6) };
        var labels = new List<PlacedLabel> { circle, note };
        layout.Place(labels, Clear, Area);
        Expect(!note.Wrapped && note.Center == point, "the full map has room for one line over the centre mark");
        circle.Anchor = LabelAnchor.Ring(point, 40.69f);
        layout.Place(labels, Clear, Area);
        Expect(note.Wrapped && note.Center == point && !note.Small, "keep both lines inside the minimap circle");
        circle.Anchor = LabelAnchor.Ring(point, 50.87f);
        layout.Place(labels, Clear, Area);
        Expect(!note.Wrapped && note.Center == point, "restore one line when the rim moves out");
    }

    private static void LeastCovered()
    {
        var layout = new LabelLayout();
        var radius = new PlacedLabel { Anchor = LabelAnchor.Ring(Vector2.Zero, 30), HalfSize = new(12, 5) };
        var labels = new List<PlacedLabel> { radius };
        var map = LabelBox.Around(Vector2.Zero, new Vector2(14, 46));
        var top = LabelBox.Around(new(0, 42), new(14, 5));
        var bottom = LabelBox.Around(new(0, -43), new(14, 2));
        layout.IndexCaptionAreas(labels, map);
        layout.Place(labels, new[] { top, bottom }, map);
        Expect(radius.Small && radius.Slot == 1, "the lower edge covers less text");
        layout.AddIcon(bottom.Grown(LabelLayout.IconMargin));
        layout.Place(labels, new[] { top, bottom }, map);
        Expect(radius.Small && radius.Slot == 0 && !radius.Box.Overlaps(bottom), "avoid the aircraft before comparing other overlap");
    }

    private static void BearingByTail()
    {
        var layout = new LabelLayout();
        var bearing = new PlacedLabel { Anchor = LabelAnchor.Bearing(new(-150, 0), Vector2.Zero), HalfSize = new(30, 7), WrappedHalf = new(18, 14) };
        var ring = new PlacedLabel { Anchor = LabelAnchor.Ring(new(-70, 0), 38), HalfSize = new(16, 6) };
        var labels = new List<PlacedLabel> { ring, bearing };
        var crowd = new LabelBox(new(-55, -120), new(120, 120));
        layout.Place(labels, new[] { crowd }, Area);
        Expect(bearing.Center.X == -150 && !bearing.Leader && !bearing.Small && !bearing.Wrapped, "use the last clear spot before wrapping");
        Expect(!bearing.Box.Crosses(bearing.Anchor.From, bearing.Anchor.Point) && bearing.Box.Max.X < -108, "keep the arrow and circle out of the digits");
        layout.IndexCaptionAreas(labels, Area);
        layout.AddIcon(bearing.Box.Grown(LabelLayout.IconMargin));
        var before = bearing.Center;
        layout.Place(labels, new[] { crowd }, Area);
        Expect(bearing.Center.X == before.X && bearing.Center.Y == -before.Y, "check both sides against aircraft near the tail");
        layout.Place(labels, null, Area);
        Expect(bearing.Center.Y == -before.Y && !bearing.Leader, "retain the tail slot as the map moves");
    }

    private static void SearchBudget()
    {
        var layout = new LabelLayout();
        var labels = new List<PlacedLabel>();
        for (var i = 0; i < 4; i++)
            labels.Add(new PlacedLabel { Anchor = LabelAnchor.Bearing(new(i * 25, -25), new(i * 25, 0)), HalfSize = new(5), Order = i });
        labels.Add(new PlacedLabel { Anchor = LabelAnchor.Waypoint(new(100, 0)), HalfSize = new(5), Role = PilotRole.NextWaypoint });
        var blocked = new[] { Area };
        layout.Place(labels, blocked, Area, searches: 2);
        Expect(layout.MoreSearches && labels[0].Small && !labels[1].Small && labels[4].Small, "next waypoint and first caption first");
        layout.Place(labels, blocked, Area, searches: 2);
        Expect(layout.MoreSearches && labels[1].Small && labels[2].Small && !labels[3].Small, "resume at the third caption");
        layout.Place(labels, blocked, Area, searches: 2);
        Expect(!layout.MoreSearches && labels[3].Small && labels[4].Small, "finish without hiding the next waypoint");
    }

    private static void MovingMark()
    {
        var layout = new LabelLayout();
        var mark = new PlacedLabel { Role = PilotRole.Distance, Anchor = LabelAnchor.Note(Vector2.Zero), Offset = new(14, 0), HalfSize = new(8, 5) };
        var labels = new List<PlacedLabel> { mark };
        layout.Place(labels, new[] { LabelBox.Around(new(14, 0), new(10)) }, Area);
        Expect(mark.Center == new Vector2(-14, 0), "the mark should use the other side");
        mark.Anchor = LabelAnchor.Note(new Vector2(20, 0));
        layout.Place(labels, null, Area);
        Expect(mark.Center == new Vector2(6, 0), "follow the tick during a pan");
        layout.Place(labels, Clear, Area);
        Expect(mark.Center == new Vector2(6, 0), "keep the clear side");
        layout.Place(labels, new[] { mark.Box }, Area);
        Expect(mark.Center == new Vector2(34, 0) && mark.Anchor.Point.X == 20, "move the caption, not its tick");
    }

    private static void LandingOrder()
    {
        var layout = new LabelLayout();
        var order = new PlacedLabel { Role = PilotRole.LandingOrder, Anchor = LabelAnchor.Note(Vector2.Zero), Offset = new(60, 40), HalfSize = new(30, 14) };
        var name = new PlacedLabel { Role = PilotRole.Airbase, Anchor = LabelAnchor.Note(new(60, 62)), Offset = new(0, -22), HalfSize = new(40, 8) };
        var labels = new List<PlacedLabel> { name, order };
        layout.Place(labels, Clear, Area);
        Expect(order.Center == new Vector2(60, 40) && !name.Box.Overlaps(order.Box), "the airbase name gives way");
        layout.Place(labels, new[] { LabelBox.Around(new(60, 40), new(10)) }, Area);
        Expect(order.Slot > 0 && !order.Box.Overlaps(LabelBox.Around(new(60, 40), new(10))), "clear of the icon");
        layout.Place(labels, new[] { Area }, Area);
        Expect(order.Slot >= 0 && !order.Small, "shown whole with no room");
    }

    private static void MovingGlide()
    {
        var layout = new LabelLayout();
        var glide = new PlacedLabel { Role = PilotRole.Deviation, Anchor = LabelAnchor.Note(Vector2.Zero), Offset = new(11, 0), HalfSize = new(13, 5) };
        var number = new PlacedLabel { Anchor = LabelAnchor.Waypoint(new(24, -15)), HalfSize = new(3, 5) };
        var labels = new List<PlacedLabel> { number, glide };
        layout.Place(labels, Clear, Area);
        Expect(glide.Box.Min.X == 11 && glide.Center.Y == 0 && !glide.Box.Overlaps(number.Box), "right of a nine-unit half icon, ahead of other labels");
        layout.Place(labels, Clear, Area, new() { (Vector2.Zero, new(80, 5)) });
        Expect(glide.Box.Max.X == -11 && glide.Center.Y == 0, "use the side away from the path");
        glide.Anchor = LabelAnchor.Note(new(10, 5));
        glide.Offset = new(0, 20);
        layout.Place(labels, Clear, Area, new() { (new(9, -50), new(11, 50)) });
        Expect(glide.Box.Max.X == -10 && glide.Center.Y == 5 && !glide.Small, "keep a two-unit gap after a turn and a larger icon");
        layout.Place(labels, Clear, Area, new() { (new(11, -50), new(9, 50)) });
        Expect(glide.Box.Max.X == -10, "do not flip near the middle");
        layout.Place(labels, Clear, Area, new() { (new(10, 5), new(-60, 5)) });
        Expect(glide.Box.Min.X == 30, "move back when the path crosses the left side");
    }

    private static void DiagonalRange()
    {
        var range = new PlacedLabel { Anchor = LabelAnchor.Ring(Vector2.Zero, 52), HalfSize = new(57, 6) };
        var blocked = new[] { new Vector2(46, 67), new Vector2(35, -60), new Vector2(75, 0), new Vector2(-95, 0) };
        var icons = Array.ConvertAll(blocked, point => LabelBox.Around(point, new Vector2(8)));
        new LabelLayout().Place(new() { range }, icons, Area);
        Expect(range.Slot >= 4 && !icons.Any(range.Box.Overlaps), "a diagonal is still free");
        Expect(MathF.Abs(range.Box.Nearest(Vector2.Zero).Length() - 56) < 0.001f, "the nearest corner must clear the rim by four");
    }

    private static void FullWaypoints()
    {
        var waypoint = new PlacedLabel { Anchor = LabelAnchor.Waypoint(Vector2.Zero), HalfSize = new(3, 5) };
        var layout = new LabelLayout();
        var labels = new List<PlacedLabel> { waypoint };
        var icons = new[] { LabelBox.Around(new(0, 14), new(4)) };
        var lines = new List<(Vector2, Vector2)> { (new(-30, -10), new(30, -10)), (new(-30, 0), new(30, 0)), (new(-30, 10), new(30, 10)) };
        layout.Place(labels, icons, Area, lines);
        Expect(waypoint.Slot >= 0 && !waypoint.Box.Overlaps(icons[0]), "cross a line before covering a jet");
        layout.Place(labels, new[] { Area }, Area);
        Expect(waypoint.Slot >= 0 && waypoint.Center.Length() < 18, "stay beside the point even among jets");
    }

    private static void MinimapWaypoints()
    {
        var map = LabelBox.Around(Vector2.Zero, new Vector2(140));
        var layout = new LabelLayout();
        var ring = new PlacedLabel { Anchor = LabelAnchor.Ring(new(0, -23.5f), 30), HalfSize = new(18, 6) };
        var number = new PlacedLabel { Anchor = LabelAnchor.Waypoint(Vector2.Zero), HalfSize = new(3, 4.5f), Order = 2 };
        var labels = new List<PlacedLabel> { ring, number };
        layout.Place(labels, Clear, map);
        Expect(number.Slot == 0 && ring.Slot != 0 && !number.Box.Overlaps(ring.Box), "the radius should give way");
        layout.Place(labels, new[] { map }, map);
        Expect(number.Slot >= 0 && number.Center.Length() < 18, "keep the later number beside its marker even in traffic");

        var bearing = new PlacedLabel { Anchor = LabelAnchor.Bearing(new(-80, 0), Vector2.Zero), HalfSize = new(30, 7), Order = 3 };
        ring.Anchor = LabelAnchor.Ring(new(LabelLayout.Gap + 30, -41), 30);
        ring.Slot = -1;
        layout.Place(new() { ring, bearing }, Clear, map);
        Expect(bearing.Slot == 0 && ring.Slot != 0 && !bearing.Box.Overlaps(ring.Box), "the bearing should also get first choice");
    }

    private static void CrowdedWaypoint()
    {
        var layout = new LabelLayout();
        var number = new PlacedLabel { Anchor = LabelAnchor.Waypoint(Vector2.Zero), HalfSize = new(2.6f, 4.5f) };
        var labels = new List<PlacedLabel> { number };
        var lines = new List<(Vector2, Vector2)> { (new(-69, -4), Vector2.Zero), (new(-4, -15), new(5, -15)) };
        layout.IndexCaptionAreas(labels, Area);
        layout.AddIcon(new LabelBox(new(-2.6f, -5.2f), new(18.4f, 15.8f)).Grown(LabelLayout.IconMargin));
        layout.AddIcon(new LabelBox(new(-14.2f, -1.2f), new(5.4f, 18.5f)).Grown(LabelLayout.IconMargin));
        layout.AddIcon(new LabelBox(new(-14.6f, -32.5f), new(6.9f, -11)).Grown(LabelLayout.IconMargin));
        layout.Place(labels, Clear, Area, lines);
        Expect(number.Box.Min.X == 8 && number.Box.Max.Y == -8, "fit below and right inside the icon clearance");
        layout.AddIcon(new LabelBox(new(6, -22), new(12, -11)).Grown(LabelLayout.IconMargin));
        layout.Place(labels, Clear, Area, lines);
        Expect(number.Box.Min.X == 12.5f && number.Box.Max.Y == -12.5f, "step one ring out when the gap closes");
        layout.Place(labels, null, Area);
        Expect(number.Box.Min.X == 12.5f && number.Slot >= 0, "keep the clear spot between searches");
    }

    private static void Drawings()
    {
        var first = new PlacedLabel { Anchor = LabelAnchor.Waypoint(new(-60, -60)), HalfSize = new(8, 6), Role = PilotRole.NextWaypoint };
        var second = new PlacedLabel { Anchor = LabelAnchor.Waypoint(new(60, 60)), HalfSize = new(8, 6) };
        var ring = new PlacedLabel { Anchor = LabelAnchor.Ring(Vector2.Zero, 32), HalfSize = new(16, 6) };
        var leg = (first.Anchor.Point, second.Anchor.Point);
        var path = (new Vector2(-40, 45), new Vector2(40, 45));
        new LabelLayout().Place(new() { first, second, ring }, Clear, Area, new() { leg, path });
        Expect(first.Slot >= 0 && !first.Box.Crosses(first.Anchor.Point, second.Anchor.Point), "the number must clear its leg");
        Expect(ring.Box.Nearest(Vector2.Zero).Length() > ring.Anchor.Radius && ring.Anchor.Point == Vector2.Zero, "the plate must clear its rim");
        Expect(!ring.Box.Grown(2).Crosses(path.Item1, path.Item2), "the radius should leave room by the approach");
    }

    private static void MinimapEdge()
    {
        var layout = new LabelLayout();
        var mark = new PlacedLabel { Role = PilotRole.Distance, Anchor = LabelAnchor.Note(new(350, 0)), Offset = new(14, 0), HalfSize = new(8, 5) };
        var labels = new List<PlacedLabel> { mark };
        layout.IndexCaptionAreas(labels, Area);
        Expect(!layout.HasCaptionAreas, "nothing can reach the view");
        mark.Anchor = LabelAnchor.Note(new(175, 0));
        layout.IndexCaptionAreas(labels, Area);
        var icon = LabelBox.Around(new(216, 0), new(31, 14));
        layout.AddIcon(icon);
        layout.Place(labels, Clear, Area);
        Expect(mark.Center == new Vector2(161, 0), "the near edge of the icon blocks the first slot");
        layout.IndexCaptionAreas(labels, Area);
        layout.AddIcon(mark.Box);
        layout.Place(labels, Clear, Area);
        Expect(mark.Center == new Vector2(189, 0), "the old obstacle must not linger after the icon moves");
    }

    private static void Controller()
    {
        var layout = new LabelLayout();
        var bearing = new PlacedLabel { Anchor = LabelAnchor.Bearing(new(-80, 0), Vector2.Zero), HalfSize = new(18, 6), WrappedHalf = new(10, 12) };
        var labels = new List<PlacedLabel> { bearing };
        layout.Place(labels, new[] { Area }, Area);
        Expect(bearing.Small, "expected a compact pilot caption");
        layout.Place(labels, Clear);
        LabelLayout.Candidate(bearing.Anchor, bearing.HalfSize, bearing.Slot, out _, out var expected);
        Expect(!bearing.Small && !bearing.Wrapped && bearing.Center == expected, "the controller layout must not inherit pilot sizing");
    }
}
