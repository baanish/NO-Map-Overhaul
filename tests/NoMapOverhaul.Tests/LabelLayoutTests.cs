using System.Numerics;
using NoMapOverhaul.MapTools;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>
/// Where map labels go: each kind's candidate slots, the priority order, and keeping a slot while it stays clear.
/// Positions are icon units, X right and Y up. Most labels are 40 by 16, and the gap to what they name is 6.
/// </summary>
internal static class LabelLayoutTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("a bearing label sits past its arrowhead when that's clear", BearingPastHeadWhenClear),
        ("a blocked bearing label sits beside the head, away from the shaft", BearingBesideHeadAwayFromShaft),
        ("a bearing label slides back along its shaft next", BearingSlidesBackAlongShaft),
        ("last, a bearing label takes a free slot on a leader", BearingFallsBackToLeader),
        ("with no clear slot a label keeps its first", NoClearSlotKeepsFirst),
        ("a radius tries 12, 2, then 10 o'clock on its ring", RadiusTriesClockPositions),
        ("the radius of a circle being placed sits above the cursor, inside the map", CursorLabelStaysOnMap),
        ("at the map's top edge it goes below the cursor without flipping back and forth", CursorLabelGoesBelowAtTopEdge),
        ("a waypoint number tries upper right, then upper left", WaypointTriesCorners),
        ("a note on a unit sits beside its icon, then round it, then further out", UnitNoteSitsBesideIcon),
        ("notes come first, then newer bearings, then radii", PriorityOrder),
        ("a label keeps its slot while it stays clear", LabelKeepsClearSlot),
        ("without obstacles labels keep their slots", NoObstaclesKeepsSlots),
        ("a label drawn twice takes the first one's slot", MirrorTakesOriginalSlot),
        ("a highlight of one of two identical drawings takes its own drawing's slot", MirrorTakesItsOwnDrawingsSlot),
        ("crowded bearings each take the first slot clear of everything", CrowdedBearingsTakeFirstClearSlot),
        ("data blocks of 4, 8 and 14 aircraft on one approach don't overlap", CrowdedBlocksStayApart),
        ("a data block keeps its place until something covers it", BlocksStayPutOnApproach),
        ("a data block with no clear place covers an icon, not another block", BlockCoversIconBeforeBlock),
        ("a crowded data block stays inside the map", CrowdedBlockStaysOnMap),
        ("a pan that takes a data block on a long leader off the map brings it back on", PanKeepsFarBlockOnMap),
        ("data blocks go closer together before one covers another", BlocksCloseUpBeforeOverlap),
        ("a data block on a long leader comes back in only after a zoom", ZoomBringsBlocksBackIn),
        ("indexed placement matches brute force across randomized maps and repeated passes", RandomizedPlacementMatchesBruteForce),
        ("indexed placement preserves touching edges and extreme coordinates", CellEdgesMatchBruteForce),
        ("label placement reuses its buffers while panning", PlacementReusesBuffers),
        ("minimap labels turn upright again only after a degree of turn", UprightStepsByADegree),
        ("minimap turns count across north", TurnsCountAcrossNorth),
    };

    private static void UprightStepsByADegree()
    {
        var step = MinimapHeading.UprightStepDegrees;
        Expect(!MinimapHeading.Turned(10f, 10.9f, step), "expected no turn under a degree");
        Expect(!MinimapHeading.Turned(10f, 9.1f, step), "expected no turn under a degree the other way");
        Expect(MinimapHeading.Turned(10f, 11f, step), "expected a turn at a degree");
        Expect(MinimapHeading.Turned(10f, 8.5f, step), "expected a turn past a degree the other way");
        Expect(!MinimapHeading.Turned(10f, 14.9f, MinimapHeading.RespaceStepDegrees), "expected no relayout under five degrees");
        Expect(MinimapHeading.Turned(10f, 15f, MinimapHeading.RespaceStepDegrees), "expected a relayout at five degrees");
        Expect(!MinimapHeading.Turned(10f, 10f, 0f), "expected a step of 0 to ignore no change");
        Expect(MinimapHeading.Turned(10f, 10.001f, 0f), "expected a step of 0 to count any change");
    }

    private static void TurnsCountAcrossNorth()
    {
        Expect(!MinimapHeading.Turned(359.6f, 0.3f, 1f), "expected 0.7 degrees across north to be no step");
        Expect(MinimapHeading.Turned(359.5f, 0.6f, 1f), "expected 1.1 degrees across north to be a step");
        Expect(MinimapHeading.Turned(0.4f, 359f, 1f), "expected 1.4 degrees back across north to be a step");
        Expect(MathF.Abs(MinimapHeading.Delta(350f, 10f) - 20f) < 1e-3f, "expected the short way round");
        Expect(MathF.Abs(MinimapHeading.Delta(10f, 350f) + 20f) < 1e-3f, "expected the short way round, turning left");
    }

    private static readonly Vector2 Half = new(20, 8);

    private static void BearingPastHeadWhenClear()
    {
        var label = Place(Bearing(new Vector2(0, 0), new Vector2(100, 0)));
        Expect(label.Slot == 0 && label.Center == new Vector2(126, 0) && !label.Leader, $"expected the label 6 past the head, got {label.Center}");
    }

    /// <summary>The shaft rises to the right from the head, as in the design's third arrow, so the label goes left.</summary>
    private static void BearingBesideHeadAwayFromShaft()
    {
        var blockPast = Box(-10, -40, 10, -10);
        var label = Place(Bearing(new Vector2(16, 106), Vector2.Zero), blockPast);
        Expect(label.Slot == 1 && label.Center.X < -20 && MathF.Abs(label.Center.Y) < 6, $"expected the label left of the head, got slot {label.Slot} at {label.Center}");
    }

    private static void BearingSlidesBackAlongShaft()
    {
        var aroundHead = Box(170, -30, 260, 30);
        var label = Place(Bearing(Vector2.Zero, new Vector2(200, 0)), aroundHead);
        Expect(label.Center == new Vector2(140, 14) && !label.Leader, $"expected the label above the shaft 30% back, got {label.Center}");
    }

    private static void BearingFallsBackToLeader()
    {
        var band = Box(-100, -30, 200, 30);
        var head = new Vector2(30, 0);
        var label = Place(Bearing(Vector2.Zero, head), band);
        var nearest = Vector2.Distance(head, label.Box.Nearest(head));
        Expect(label.Leader && !label.Box.Overlaps(band), $"expected a leader to a clear slot, got slot {label.Slot} at {label.Center}");
        Expect(nearest <= LabelLayout.LeaderReach + 0.01f, $"expected the slot within the leader's reach, got {nearest}");
        Expect(label.LeaderTo == label.Box.Nearest(head) && Vector2.Distance(label.LeaderFrom, head) <= LabelLayout.LeaderStart + 0.01f,
            "expected the leader from beside the head to the plate");
    }

    private static void NoClearSlotKeepsFirst()
    {
        var label = Place(Bearing(Vector2.Zero, new Vector2(100, 0)), Box(-500, -500, 500, 500));
        Expect(label.Slot == 0 && label.Center == new Vector2(126, 0), $"expected the first slot, got {label.Slot}");
    }

    private static void RadiusTriesClockPositions()
    {
        var ring = LabelAnchor.Ring(Vector2.Zero, 100);
        var noon = Box(-5, 95, 5, 105);
        var two = Place(Label(ring), noon);
        Expect(two.Slot == 1 && Near(two.Center, new Vector2(86.6f, 50)) && two.Origin == two.Center, $"expected 2 o'clock, got {two.Center}");
        var ten = Place(Label(ring), noon, Box(80, 45, 90, 55));
        Expect(ten.Slot == 2 && Near(ten.Center, new Vector2(-86.6f, 50)), $"expected 10 o'clock, got {ten.Center}");
    }

    private static void CursorLabelStaysOnMap()
    {
        Vector2 At(float x, float y) => Place(CursorLabel(x, y), Box(-1000, -1000, 1000, 1000)).Center;
        Expect(At(0, 0) == new Vector2(0, 14), $"expected 6 above the cursor whatever is there, got {At(0, 0)}");
        Expect(At(-440, 0) == new Vector2(-430, 14) && At(445, 0) == new Vector2(430, 14), "expected it moved just inside the side edges");
        Expect(At(0, -450) == new Vector2(0, -436), $"expected it above a cursor on the bottom edge, got {At(0, -450)}");
        Expect(At(-600, -600) == new Vector2(-430, -442), $"expected it on the map while a drag runs off it, got {At(-600, -600)}");
    }

    private static void CursorLabelGoesBelowAtTopEdge()
    {
        var label = CursorLabel(0, 428);
        Vector2 MoveTo(float y)
        {
            label.Anchor = LabelAnchor.Cursor(new Vector2(0, y));
            return Place(label).Center;
        }

        Expect(MoveTo(428) == new Vector2(0, 442), "expected it above while it just fits");
        Expect(MoveTo(429) == new Vector2(0, 397), "expected it below, clear of the pointer's arrow, once it doesn't");
        Expect(MoveTo(428) == new Vector2(0, 396) && MoveTo(423) == new Vector2(0, 391), "expected it to stay below as the cursor wavers");
        Expect(MoveTo(422) == new Vector2(0, 436) && MoveTo(428) == new Vector2(0, 442), "expected it back above with a gap to spare");
    }

    /// <summary>On a map 900 across, centred on the origin.</summary>
    private static PlacedLabel CursorLabel(float x, float y)
    {
        var label = Label(LabelAnchor.Cursor(new Vector2(x, y)));
        label.MapArea = Box(-450, -450, 450, 450);
        return label;
    }

    private static void WaypointTriesCorners()
    {
        var marker = LabelAnchor.Waypoint(Vector2.Zero);
        var free = Place(Label(marker));
        Expect(free.Center == new Vector2(27.5f, 15.5f), $"expected upper right, got {free.Center}");
        var blocked = Place(Label(marker), Box(10, 10, 50, 30));
        Expect(blocked.Center == new Vector2(-27.5f, 15.5f), $"expected upper left, got {blocked.Center}");
    }

    /// <summary>The icons are the obstacles the full map collects: 15 and 30 units across, grown by 4.5.</summary>
    private static void UnitNoteSitsBesideIcon()
    {
        var unit = LabelAnchor.UnitNote(Vector2.Zero);
        var icon = Box(-12, -12, 12, 12);
        var right = Place(Label(unit), icon);
        Expect(right.Slot == 0 && right.Center == new Vector2(36, 0) && !right.Box.Overlaps(icon), $"expected right of the icon, got {right.Center}");
        var left = Place(Label(unit), icon, Box(12, -40, 100, 40));
        Expect(left.Slot == 1 && left.Center == new Vector2(-36, 0), $"expected left of the icon, got {left.Center}");
        var above = Place(Label(unit), icon, Box(-100, -40, 100, 0));
        Expect(above.Slot == 2 && above.Center == new Vector2(0, 24), $"expected above the icon, got {above.Center}");
        var big = Place(Label(unit), Box(-19.5f, -19.5f, 19.5f, 19.5f));
        Expect(big.Slot == 4 && big.Center == new Vector2(46, 0), $"expected right of a big icon, further out, got {big.Center}");
    }

    private static void PriorityOrder()
    {
        var arrow = LabelAnchor.Bearing(Vector2.Zero, new Vector2(100, 0));
        var older = Label(arrow, order: 1, text: "older");
        var newer = Label(arrow, order: 2, text: "newer");
        var radius = Label(LabelAnchor.Ring(new Vector2(126, -8), 40), order: 3);
        var note = Label(LabelAnchor.Note(new Vector2(126, 30)), order: 4);
        new LabelLayout().Place(new List<PlacedLabel> { older, newer, radius, note }, new List<LabelBox>());
        Expect(newer.Slot == 0, $"expected the newer bearing past the head, got slot {newer.Slot}");
        Expect(older.Slot != 0 && !older.Box.Overlaps(newer.Box), $"expected the older bearing to step aside, got slot {older.Slot}");
        Expect(!radius.Box.Overlaps(newer.Box) && !radius.Box.Overlaps(older.Box), "expected the radius to give way to both bearings");
        Expect(note.Center == new Vector2(126, 30) && !older.Box.Overlaps(note.Box), "expected the note to stay put and the others to avoid it");
    }

    private static void LabelKeepsClearSlot()
    {
        var label = Label(Bearing(Vector2.Zero, new Vector2(100, 0)).Anchor);
        label.Slot = 1;
        var layout = new LabelLayout();
        layout.Place(new List<PlacedLabel> { label }, new List<LabelBox>());
        Expect(label.Slot == 1, $"expected the label to stay beside the head, got slot {label.Slot}");
        var blocked = label.Box;
        layout.Place(new List<PlacedLabel> { label }, new List<LabelBox> { blocked });
        Expect(label.Slot != 1 && !label.Box.Overlaps(blocked), $"expected the label to move once blocked, got slot {label.Slot}");
    }

    private static void NoObstaclesKeepsSlots()
    {
        var arrow = LabelAnchor.Bearing(Vector2.Zero, new Vector2(100, 0));
        var first = Label(arrow, order: 1, text: "a");
        var second = Label(arrow, order: 2, text: "b");
        second.Slot = 2;
        new LabelLayout().Place(new List<PlacedLabel> { first, second }, null);
        Expect(first.Slot == 0 && second.Slot == 2, $"expected slots 0 and 2 kept, got {first.Slot} and {second.Slot}");
    }

    /// <summary>The eraser redraws a hovered drawing as its highlight: an overlay label with the same anchor and text.</summary>
    private static void MirrorTakesOriginalSlot()
    {
        var arrow = LabelAnchor.Bearing(Vector2.Zero, new Vector2(100, 0));
        var stored = Label(arrow, order: 5);
        var highlight = Label(arrow, overlay: true);
        new LabelLayout().Place(new List<PlacedLabel> { stored, highlight }, new List<LabelBox>());
        Expect(stored.Slot == 0 && highlight.Center == stored.Center, $"expected both past the head, got {stored.Slot} and {highlight.Center}");
    }

    /// <summary>Two measurements between the same points: the newer takes the first slot, and the eraser hovers the newer.</summary>
    private static void MirrorTakesItsOwnDrawingsSlot()
    {
        var arrow = LabelAnchor.Bearing(Vector2.Zero, new Vector2(100, 0));
        var older = Label(arrow, order: 1);
        var newer = Label(arrow, order: 2);
        var highlight = Label(arrow, order: 2, overlay: true);
        new LabelLayout().Place(new List<PlacedLabel> { older, newer, highlight }, new List<LabelBox>());
        Expect(newer.Slot == 0 && older.Slot != 0, $"expected the newer past the head, got slots {older.Slot} and {newer.Slot}");
        Expect(highlight.Center == newer.Center, $"expected the highlight on the newer's label, got {highlight.Center}");
    }

    /// <summary>
    /// A blocked bearing checks its slots against only the boxes near it. Among hundreds of obstacles, each bearing, newest
    /// first, must still take the first slot a check against every obstacle and every newer bearing finds clear.
    /// </summary>
    private static void CrowdedBearingsTakeFirstClearSlot()
    {
        var random = new Random(7);
        Vector2 Around(float spread) => new Vector2(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f) * 2f * spread;
        var obstacles = new List<LabelBox>();
        for (var i = 0; i < 300; i++)
        {
            obstacles.Add(LabelBox.Around(Around(300f), new Vector2(10)).Grown(LabelLayout.IconMargin));
        }

        var labels = new List<PlacedLabel>();
        for (var i = 0; i < 16; i++)
        {
            var head = Around(80f);
            labels.Add(Label(LabelAnchor.Bearing(head + Around(200f), head), order: i, text: i.ToString()));
        }

        new LabelLayout().Place(labels, obstacles);
        var leaders = 0;
        var newerFirst = labels.OrderByDescending(label => label.Order).ToList();
        for (var i = 0; i < newerFirst.Count; i++)
        {
            var label = newerFirst[i];
            var blockers = obstacles.Concat(newerFirst.Take(i).Select(newer => newer.Box)).ToList();
            var expected = Enumerable.Range(0, LabelLayout.SlotCount(LabelKind.Bearing)).FirstOrDefault(slot => IsClear(label, slot, blockers));
            Expect(label.Slot == expected, $"expected bearing {label.Text} in slot {expected}, got {label.Slot}");
            leaders += label.Leader ? 1 : 0;
        }

        Expect(leaders > 0, "expected the crowd to push some bearings onto leaders");
    }

    /// <summary>A block with four lines, the last a runway line such as "EST #2 SNDRFT 36 2.9nm", at the default text size.</summary>
    private static readonly Vector2 BlockHalf = new(62.5f, 26.5f);

    /// <summary>
    /// The pairs of blocks that overlap with the eight places nearest the aircraft alone, falling back to the first, and
    /// with every place. The aircraft are half a mile apart at the scale where a mile is 50 units.
    /// </summary>
    private static void CrowdedBlocksStayApart()
    {
        foreach (var (count, east, nearest) in new[]
                 {
                     (4, false, 0), (8, false, 1), (14, false, 6),
                     (4, true, 1), (8, true, 9), (14, true, 26),
                 })
        {
            var (labels, icons) = Approach(count, east, seconds: 0);
            var before = OverlappingPairs(NearestPlaces(labels, icons));
            Expect(before == nearest, $"{count} aircraft flying {(east ? "east" : "north")}: expected {nearest} overlaps with the nearest places alone, got {before}");
            new LabelLayout().Place(labels, icons);
            var after = OverlappingPairs(labels.Select(label => label.Box).ToList());
            Expect(after == 0, $"{count} aircraft flying {(east ? "east" : "north")}: expected no overlaps, got {after}");
            Expect(count > 8 || !labels.Any(label => icons.Any(label.Box.Overlaps)), $"{count} aircraft flying {(east ? "east" : "north")}: expected every block clear of the icons");
        }
    }

    /// <summary>A minute of refreshes, the aircraft closing on each other, with one more joining the middle of the line halfway.</summary>
    private static void BlocksStayPutOnApproach()
    {
        foreach (var east in new[] { false, true })
        {
            var layout = new LabelLayout();
            var (labels, _) = Approach(9, east, seconds: 0);
            var joining = labels[4];
            joining.Order = 100;
            var moves = 0;
            for (var second = 0; second < 60; second++)
            {
                var (now, icons) = Approach(9, east, second);
                for (var i = 0; i < labels.Count; i++)
                {
                    labels[i].Anchor = now[i].Anchor;
                }

                var shown = second < 30 ? labels.Where(label => label != joining).ToList() : labels;
                var kept = shown.Select(label => label.Slot).ToList();
                layout.Place(shown, icons);
                Expect(OverlappingPairs(shown.Select(label => label.Box).ToList()) == 0, $"flying {(east ? "east" : "north")}, second {second}: expected no overlaps");
                for (var i = 0; i < shown.Count; i++)
                {
                    if (kept[i] < 0 || kept[i] == shown[i].Slot)
                    {
                        continue;
                    }

                    moves++;
                    LabelLayout.Candidate(shown[i].Anchor, BlockHalf, kept[i], out _, out var center);
                    var old = LabelBox.Around(center, BlockHalf);
                    Expect(icons.Any(old.Overlaps) || shown.Any(other => other != shown[i] && old.Overlaps(other.Box)),
                        $"flying {(east ? "east" : "north")}, second {second}: block {i} left a place nothing covered");
                }
            }

            Expect(moves <= 10, $"flying {(east ? "east" : "north")}: expected at most 10 moves in a minute between nine blocks, got {moves}");
        }
    }

    private static void BlockCoversIconBeforeBlock()
    {
        var icons = new List<LabelBox> { Box(-1000, -1000, 1000, 1000) };
        var labels = new List<PlacedLabel> { Block(Vector2.Zero, 0), Block(new Vector2(20, 0), 1) };
        var layout = new LabelLayout();
        layout.Place(labels, icons);
        Expect(OverlappingPairs(labels.Select(label => label.Box).ToList()) == 0, "expected the blocks apart with icons everywhere");
        var slots = labels.Select(label => label.Slot).ToList();
        layout.Place(labels, icons);
        Expect(slots.SequenceEqual(labels.Select(label => label.Slot)), "expected both to stay there");
    }

    /// <summary>The nearest places are taken, and the first clear one beyond them is off the map's right edge.</summary>
    private static void CrowdedBlockStaysOnMap()
    {
        var nearby = Box(-160, -90, 160, 90);
        var open = Block(Vector2.Zero, 0);
        Place(open, nearby);
        var edge = Block(Vector2.Zero, 0);
        edge.MapArea = Box(-500, -500, open.Box.Max.X - 1, open.Box.Max.Y - 1);
        Place(edge, nearby);
        Expect(!open.Box.Overlaps(nearby) && !edge.Box.Overlaps(nearby), "expected both clear of what's nearby");
        Expect(edge.MapArea.Contains(edge.Box), $"expected the block inside the map, got {edge.Box.Min} to {edge.Box.Max}");
    }

    /// <summary>The map's top edge comes down past the block, which hangs above its aircraft.</summary>
    private static void PanKeepsFarBlockOnMap()
    {
        var nearby = Box(-160, -90, 160, 90);
        var block = Block(Vector2.Zero, 0);
        block.MapArea = Box(-450, -450, 450, 450);
        var layout = new LabelLayout();
        layout.Place(new List<PlacedLabel> { block }, new List<LabelBox> { nearby });
        Expect(block.Box.Max.Y > 80, $"expected the block above the new edge at first, got {block.Box.Max.Y}");
        block.MapArea = Box(-450, -450, 450, 80);
        layout.Place(new List<PlacedLabel> { block }, new List<LabelBox> { nearby });
        Expect(block.MapArea.Contains(block.Box) && !block.Box.Overlaps(nearby), $"expected a clear place on the map, got {block.Box.Min} to {block.Box.Max}");
        block.Slot = 57;
        layout.Place(new List<PlacedLabel> { block }, new List<LabelBox> { Box(-1000, -1000, 1000, 1000) });
        Expect(block.Slot != 57, "expected it not to stay off the map with no clear place either");
    }

    private static void BlocksCloseUpBeforeOverlap()
    {
        var labels = Enumerable.Range(0, 10).Select(i => Block(new Vector2(-54 + 12 * i, 0), i)).ToList();
        foreach (var label in labels)
        {
            label.MapArea = Box(-450, -450, 450, 450);
        }

        new LabelLayout().Place(labels, new List<LabelBox>());
        var pairs = OverlappingPairs(labels.Select(label => label.Box).ToList());
        Expect(pairs == 0, $"expected no overlaps, got {pairs}");
    }

    private static void ZoomBringsBlocksBackIn()
    {
        var block = Block(Vector2.Zero, 0);
        var layout = new LabelLayout();
        var labels = new List<PlacedLabel> { block };
        layout.Place(labels, new List<LabelBox> { Box(-160, -90, 160, 90) });
        var far = block.Slot;
        Expect(far >= 8, $"expected a place on a long leader, got {far}");
        layout.Place(labels, new List<LabelBox>());
        Expect(block.Slot == far, $"expected it to stay there, got {block.Slot}");
        layout.Place(labels, new List<LabelBox>(), zoomed: true);
        Expect(block.Slot == 0, $"expected it back beside the aircraft after a zoom, got {block.Slot}");
    }

    /// <summary>
    /// Aircraft in trail down one approach, newest last, each a little to one side of the centre line and the ones behind
    /// faster, with the icons, the runway's numbers and the airbase's name as obstacles.
    /// </summary>
    private static (List<PlacedLabel> Labels, List<LabelBox> Icons) Approach(int count, bool east, int seconds)
    {
        Vector2 At(float along, float right) => east ? new(along, -right) : new(right, along);
        var labels = new List<PlacedLabel>();
        var icons = new List<LabelBox>
        {
            LabelBox.Around(Vector2.Zero, new Vector2(8, 5)),
            LabelBox.Around(At(40, 0), new Vector2(8, 5)),
            LabelBox.Around(At(20, 0) - new Vector2(0, 30), new Vector2(65, 7)),
        };
        for (var i = 0; i < count; i++)
        {
            var at = At(-15f - 25f * i + (2f + 0.1f * i) * seconds, i % 3 * 8f - 8f);
            labels.Add(Block(at, i));
            icons.Add(LabelBox.Around(at, new Vector2(7.5f)).Grown(LabelLayout.IconMargin));
        }

        return (labels, icons);
    }

    private static PlacedLabel Block(Vector2 at, int order) =>
        new() { Anchor = LabelAnchor.Track(at), HalfSize = BlockHalf, Order = order, Text = order.ToString() };

    private static List<LabelBox> NearestPlaces(List<PlacedLabel> labels, List<LabelBox> icons)
    {
        var placed = new List<LabelBox>();
        foreach (var label in labels.OrderByDescending(label => label.Order))
        {
            var places = Enumerable.Range(0, 8).Select(slot =>
            {
                LabelLayout.Candidate(label.Anchor, label.HalfSize, slot, out _, out var center);
                return LabelBox.Around(center, label.HalfSize);
            }).ToList();
            var clear = places.FindIndex(box => !icons.Any(box.Overlaps) && !placed.Any(box.Overlaps));
            placed.Add(places[Math.Max(clear, 0)]);
        }

        return placed;
    }

    private static int OverlappingPairs(List<LabelBox> boxes)
    {
        var pairs = 0;
        for (var i = 0; i < boxes.Count; i++)
        {
            pairs += boxes.Skip(i + 1).Count(boxes[i].Overlaps);
        }

        return pairs;
    }

    /// <summary>The layout's rules for a slot, checked against every box.</summary>
    private static bool IsClear(PlacedLabel label, int slot, List<LabelBox> blockers)
    {
        LabelLayout.Candidate(label.Anchor, label.HalfSize, slot, out _, out var center);
        var box = LabelBox.Around(center, label.HalfSize);
        var head = label.Anchor.Point;
        return !box.Crosses(label.Anchor.From, head) &&
               (!LabelLayout.IsLeaderSlot(LabelKind.Bearing, slot) || Vector2.Distance(box.Nearest(head), head) <= LabelLayout.LeaderReach) &&
               !blockers.Any(box.Overlaps);
    }

    private static PlacedLabel Bearing(Vector2 from, Vector2 head) => Label(LabelAnchor.Bearing(from, head));

    private static void RandomizedPlacementMatchesBruteForce()
    {
        var random = new Random(26022);
        var layout = new LabelLayout();
        var reference = new BruteForceLayout();
        Vector2 Around(float spread) => new(random.NextSingle() * spread - spread / 2, random.NextSingle() * spread - spread / 2);
        float Coordinate() => random.Next(6) switch
        {
            0 => random.Next(-16, 17) * 64f,
            1 => MathF.BitIncrement(random.Next(-16, 17) * 64f),
            2 => MathF.BitDecrement(random.Next(-16, 17) * 64f),
            3 => BitConverter.Int32BitsToSingle(random.Next(0x7f800000)) * (random.Next(2) == 0 ? -1 : 1),
            _ => random.NextSingle() * 2000 - 1000,
        };

        for (var scene = 0; scene < 300; scene++)
        {
            var labels = new List<PlacedLabel>();
            var originals = new List<PlacedLabel>();
            var obstacles = new List<LabelBox>();
            var obstacleCount = random.Next(90, 180);
            for (var i = 0; i < obstacleCount; i++)
            {
                var at = i % 3 == 0 ? new Vector2(Coordinate(), Coordinate()) : Around(800);
                var half = i % 11 == 0 ? new Vector2(4000, 1200) : new Vector2(random.Next(0, 45), random.Next(0, 25));
                if (i % 11 == 0 && scene % 9 != 0)
                {
                    at += new Vector2(5000);
                }

                obstacles.Add(LabelBox.Around(at, half));
            }

            var count = random.Next(80, 200);
            for (var i = 0; i < count; i++)
            {
                var at = i % 7 == 0 ? new Vector2(Coordinate(), Coordinate()) : Around(scene % 2 == 0 ? 250 : 2500);
                if (i % 17 == 0 && scene % 11 != 0)
                {
                    at += new Vector2(10000, -10000);
                }

                var anchor = (i % 5) switch
                {
                    0 => LabelAnchor.Note(at),
                    1 => LabelAnchor.UnitNote(at),
                    2 => LabelAnchor.Waypoint(at),
                    3 => LabelAnchor.Bearing(at + Around(500), at),
                    _ => LabelAnchor.Ring(at, random.NextSingle() * 400),
                };
                var label = Label(anchor, order: i / 2, text: (i / 2).ToString());
                label.HalfSize = i % 17 == 0 ? new Vector2(1500, 800) : new Vector2(random.Next(0, 55), random.Next(0, 20));
                label.Slot = random.Next(-3, LabelLayout.SlotCount(anchor.Kind) + 3);
                if (i > 0 && i % 13 == 0)
                {
                    var original = labels[i - 1];
                    label.Anchor = original.Anchor;
                    label.Order = i % 2 == 0 ? original.Order : 0;
                    label.Text = original.Text;
                    label.Overlay = true;
                }

                labels.Add(label);
                originals.Add(new PlacedLabel
                {
                    Anchor = label.Anchor, HalfSize = label.HalfSize, Order = label.Order,
                    Text = label.Text, Overlay = label.Overlay, Slot = label.Slot,
                });
            }

            for (var pass = 0; pass < 6; pass++)
            {
                if (pass == 2 || pass == 5)
                {
                    var shift = Around(3000);
                    for (var i = 0; i < labels.Count; i++)
                    {
                        var anchor = labels[i].Anchor;
                        var moved = anchor.Kind switch
                        {
                            LabelKind.Note => LabelAnchor.Note(anchor.Point + shift),
                            LabelKind.UnitNote => LabelAnchor.UnitNote(anchor.Point + shift),
                            LabelKind.Waypoint => LabelAnchor.Waypoint(anchor.Point + shift),
                            LabelKind.Bearing => LabelAnchor.Bearing(anchor.From + shift, anchor.Point + shift),
                            _ => LabelAnchor.Ring(anchor.Point + shift, anchor.Radius),
                        };
                        labels[i].Anchor = originals[i].Anchor = moved;
                    }

                    obstacles.Reverse();
                    obstacles.RemoveRange(0, obstacles.Count / 3);
                }

                IReadOnlyList<LabelBox>? blockers = pass switch { 3 => Array.Empty<LabelBox>(), 4 => null, _ => obstacles };
                layout.Place(labels, blockers);
                reference.Place(originals, blockers);
                for (var i = 0; i < labels.Count; i++)
                {
                    Expect(labels[i].Slot == originals[i].Slot,
                        $"scene {scene}, pass {pass}, label {i}: expected brute-force slot {originals[i].Slot}, got {labels[i].Slot}");
                }
            }
        }
    }

    private static void CellEdgesMatchBruteForce()
    {
        var layout = new LabelLayout();
        var reference = new BruteForceLayout();
        foreach (var coordinate in new[] { -float.MaxValue, -1e30f, -137438953472f, -128f, -64f, -float.Epsilon, 0f, 64f, 128f, 137438953472f, 1e30f, float.MaxValue })
        {
            foreach (var kind in Enum.GetValues<LabelKind>())
            {
                var at = new Vector2(coordinate, coordinate);
                var anchor = kind switch
                {
                    LabelKind.Note => LabelAnchor.Note(at),
                    LabelKind.UnitNote => LabelAnchor.UnitNote(at),
                    LabelKind.Waypoint => LabelAnchor.Waypoint(at),
                    LabelKind.Bearing => LabelAnchor.Bearing(at - new Vector2(200, 0), at),
                    _ => LabelAnchor.Ring(at, 100),
                };
                var label = Label(anchor);
                var original = Label(anchor);
                LabelLayout.Candidate(anchor, Half, 0, out _, out var center);
                var box = LabelBox.Around(center, Half);
                var blockers = new[]
                {
                    new LabelBox(new Vector2(box.Max.X, box.Min.Y), box.Max + new Vector2(64, 0)),
                    new LabelBox(new Vector2(MathF.BitDecrement(box.Max.X), box.Min.Y), box.Max + new Vector2(64, 0)),
                    new LabelBox(new Vector2(box.Min.X - 64, box.Min.Y), new Vector2(box.Min.X, box.Max.Y)),
                    new LabelBox(center, center),
                    new LabelBox(new Vector2(-float.MaxValue), new Vector2(float.MaxValue)),
                };
                foreach (var blocker in blockers)
                {
                    label.Slot = original.Slot = -1;
                    layout.Place(new List<PlacedLabel> { label }, new[] { blocker });
                    reference.Place(new List<PlacedLabel> { original }, new[] { blocker });
                    Expect(label.Slot == original.Slot,
                        $"{kind} at {coordinate}, blocker {blocker.Min}..{blocker.Max}: expected slot {original.Slot}, got {label.Slot}");
                }
            }
        }
    }

    private static void PlacementReusesBuffers()
    {
        var labels = new List<PlacedLabel>();
        var obstacles = new LabelBox[40];
        for (var i = 0; i < 120; i++)
        {
            var at = new Vector2(i % 12 * 28, i / 12 * 28);
            labels.Add(Label(i % 2 == 0 ? LabelAnchor.Bearing(at - new Vector2(100, 40), at) : LabelAnchor.Waypoint(at), order: i));
        }

        for (var i = 0; i < obstacles.Length; i++)
        {
            obstacles[i] = LabelBox.Around(new Vector2(i % 8 * 40, i / 8 * 40), new Vector2(12));
        }

        var layout = new LabelLayout();
        void PanAndPlace(int pass)
        {
            var shift = new Vector2(pass % 2 == 0 ? 64 : -64, 0);
            foreach (var label in labels)
            {
                var anchor = label.Anchor;
                label.Anchor = anchor.Kind == LabelKind.Bearing
                    ? LabelAnchor.Bearing(anchor.From + shift, anchor.Point + shift)
                    : LabelAnchor.Waypoint(anchor.Point + shift);
                label.Slot = -1;
            }

            for (var i = 0; i < obstacles.Length; i++)
            {
                obstacles[i] = new LabelBox(obstacles[i].Min + shift, obstacles[i].Max + shift);
            }

            layout.Place(labels, obstacles);
        }

        for (var pass = 0; pass < 100; pass++)
        {
            PanAndPlace(pass);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var pass = 0; pass < 100; pass++)
        {
            PanAndPlace(pass);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Expect(allocated == 0, $"expected no allocations after warming the grid, got {allocated} bytes");
    }

    private static PlacedLabel Label(LabelAnchor anchor, int order = 0, bool overlay = false, string text = "x") =>
        new() { Anchor = anchor, HalfSize = Half, Order = order, Overlay = overlay, Text = text };

    private static PlacedLabel Place(PlacedLabel label, params LabelBox[] obstacles)
    {
        new LabelLayout().Place(new List<PlacedLabel> { label }, obstacles);
        return label;
    }

    private static LabelBox Box(float x0, float y0, float x1, float y1) => new(new Vector2(x0, y0), new Vector2(x1, y1));

    private static bool Near(Vector2 a, Vector2 b) => Vector2.Distance(a, b) < 0.1f;

    /// <summary>Linear reference: scans every obstacle and already placed box, with the same bearing near filter.</summary>
    private sealed class BruteForceLayout
    {
        private const int FirstLeader = 11;
        private readonly List<PlacedLabel> _order = new();
        private readonly List<LabelBox> _placed = new();

        /// <summary>This pass's obstacles, copied out of the caller's list once rather than read through it for every slot.</summary>
        private LabelBox[] _obstacles = Array.Empty<LabelBox>();
        private int _obstacleCount;

        /// <summary>The obstacles and placed labels that reach the label being placed, which only they can block.</summary>
        private readonly List<LabelBox> _near = new();

        public void Place(List<PlacedLabel> labels, IReadOnlyList<LabelBox>? obstacles)
        {
            _order.Clear();
            foreach (var label in labels)
            {
                label.MirrorOf = label.Overlay ? FindOriginal(labels, label) : null;
                if (label.MirrorOf == null)
                {
                    _order.Add(label);
                }
            }

            _order.Sort(PriorityOrder.Instance);
            _placed.Clear();
            CopyObstacles(obstacles);
            foreach (var label in _order)
            {
                var count = LabelLayout.SlotCount(label.Anchor.Kind);
                var kept = label.Slot >= 0 && label.Slot < count ? label.Slot : 0;
                label.Take(obstacles == null ? kept : Choose(label, kept, count));
                _placed.Add(label.Box);
            }

            foreach (var label in labels)
            {
                if (label.MirrorOf is { } original)
                {
                    label.CopyFrom(original);
                }
            }
        }

        private static PlacedLabel? FindOriginal(List<PlacedLabel> labels, PlacedLabel copy)
        {
            foreach (var label in labels)
            {
                if (!label.Overlay && (copy.Order == 0 || label.Order == copy.Order) && label.Anchor.Equals(copy.Anchor) &&
                    string.Equals(label.Text, copy.Text, StringComparison.Ordinal))
                {
                    return label;
                }
            }

            return null;
        }

        private int Choose(PlacedLabel label, int kept, int count)
        {
            if (label.Slot >= 0 && IsClear(label, kept, near: false))
            {
                return kept;
            }

            var near = label.Anchor.Kind == LabelKind.Bearing;
            if (near)
            {
                GatherNear(label);
            }

            for (var slot = 0; slot < count; slot++)
            {
                if (IsClear(label, slot, near))
                {
                    return slot;
                }
            }

            return 0;
        }

        /// <summary>
        /// Clear of every obstacle, every label placed so far, and, for a bearing, its own shaft. With <paramref name="near"/>
        /// it checks only the boxes <see cref="GatherNear"/> gathered for this label.
        /// </summary>
        private bool IsClear(PlacedLabel label, int slot, bool near) =>
            Fits(label, slot, out var box) &&
            (near ? !OverlapsAny(box, _near) : !OverlapsAny(box, _obstacles, _obstacleCount) && !OverlapsAny(box, _placed));

        /// <summary>The label's box in the slot, and false where a bearing's box would cross its own shaft or a leader would reach too far.</summary>
        private static bool Fits(PlacedLabel label, int slot, out LabelBox box)
        {
            var anchor = label.Anchor;
            box = SlotBox(label, slot);
            if (anchor.Kind == LabelKind.Bearing && box.Crosses(anchor.From, anchor.Point))
            {
                return false;
            }

            // A leader slot sets its box's side, not its corner, at the ring's distance; a corner past the reach is too far.
            return !LabelLayout.IsLeaderSlot(anchor.Kind, slot) || Vector2.Distance(box.Nearest(anchor.Point), anchor.Point) <= LabelLayout.LeaderReach;
        }

        private static LabelBox SlotBox(PlacedLabel label, int slot)
        {
            LabelLayout.Candidate(label.Anchor, label.HalfSize, slot, out _, out var center);
            return LabelBox.Around(center, label.HalfSize);
        }

        /// <summary>
        /// Fills <see cref="_near"/> with the obstacles and placed labels that overlap the ground a bearing's slots cover.
        /// A leader slot only fits with its box's nearest point within <see cref="LeaderReach"/> of the head, so the leader
        /// slots together cover no more than that reach plus the box's size around the head, and a unit more for rounding.
        /// </summary>
        private void GatherNear(PlacedLabel label)
        {
            var reach = LabelBox.Around(label.Anchor.Point, new Vector2(LabelLayout.LeaderReach + 1f) + 2f * label.HalfSize);
            for (var slot = 0; slot < FirstLeader; slot++)
            {
                var box = SlotBox(label, slot);
                reach = new LabelBox(Vector2.Min(reach.Min, box.Min), Vector2.Max(reach.Max, box.Max));
            }

            _near.Clear();
            for (var i = 0; i < _obstacleCount; i++)
            {
                if (reach.Overlaps(_obstacles[i]))
                {
                    _near.Add(_obstacles[i]);
                }
            }

            foreach (var placed in _placed)
            {
                if (reach.Overlaps(placed))
                {
                    _near.Add(placed);
                }
            }
        }

        private void CopyObstacles(IReadOnlyList<LabelBox>? obstacles)
        {
            _obstacleCount = obstacles?.Count ?? 0;
            if (_obstacles.Length < _obstacleCount)
            {
                _obstacles = new LabelBox[Math.Max(_obstacleCount, 2 * _obstacles.Length)];
            }

            for (var i = 0; i < _obstacleCount; i++)
            {
                _obstacles[i] = obstacles![i];
            }
        }

        private static bool OverlapsAny(LabelBox box, LabelBox[] boxes, int count)
        {
            for (var i = 0; i < count; i++)
            {
                if (box.Overlaps(boxes[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool OverlapsAny(LabelBox box, List<LabelBox> boxes)
        {
            for (var i = 0; i < boxes.Count; i++)
            {
                if (box.Overlaps(boxes[i]))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Notes, fixed or on units, and waypoint numbers in drawing order, then labels being drawn now, then bearings and radii newest first.</summary>
        private sealed class PriorityOrder : IComparer<PlacedLabel>
        {
            public static readonly PriorityOrder Instance = new();

            public int Compare(PlacedLabel? x, PlacedLabel? y)
            {
                var tier = Tier(x!).CompareTo(Tier(y!));
                if (tier != 0)
                {
                    return tier;
                }

                return Tier(x!) == 0 ? x!.Order.CompareTo(y!.Order) : y!.Order.CompareTo(x!.Order);
            }

            private static int Tier(PlacedLabel label) => label.Anchor.Kind switch
            {
                LabelKind.Note or LabelKind.UnitNote or LabelKind.Waypoint => 0,
                _ when label.Overlay => 1,
                LabelKind.Bearing => 2,
                _ => 3,
            };
        }
    }
}
