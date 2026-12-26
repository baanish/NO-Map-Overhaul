using System.Numerics;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.MapTools.BearingRange;
using NoMapOverhaul.MapTools.Circle;
using NoMapOverhaul.MapTools.Eraser;
using NoMapOverhaul.MapTools.Text;
using NoMapOverhaul.Tracking;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>
/// The bearing/range and circle tools, driven through their pointer events against a fake map. Positions are meters,
/// X east and Y north. The fake map has 10 m per icon unit, so a click within 60 m of the first point counts as the
/// same point, and its ground is 120 m above sea level everywhere.
/// </summary>
internal static class MeasureToolTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("two clicks measure bearing and range", TwoClicksMeasure),
        ("a measured end follows its unit, freezes while its track is stale, and resumes when spotted", MeasuredEndFollowsUnit),
        ("clicking the start again cancels a measurement", ClickingStartAgainCancels),
        ("a unit stacked above the start still measures", StackedUnitStillMeasures),
        ("a measurement's 3D label sits on its end", WorldLabelSitsOnEnd),
        ("a target overhead reads its height as range, and a level pair its map distance", RangeRunsThroughTheAir),
        ("the label hangs from the arrowhead", LabelHangsFromArrowhead),
        ("measurement text is built only when it changes", MeasureTextBuiltOnlyOnChange),
        ("dragging from the centre draws a circle", DraggingDrawsCircle),
        ("clicking the centre then the edge draws a circle", ClickCenterThenEdge),
        ("clicking the centre again cancels a circle", ClickingCenterAgainCancels),
        ("stock gradient edges project from the ring rect, not the configured ranges", CircleGradientEdges),
        ("circle range snap uses the nearest ring within ten percent", CircleSnapWindow),
        ("circle preview and placement snap to the centre unit unless Alt is held", CircleAltBypassesSnap),
        ("double-tapping Circle places the weapon ring, not the detection ring", ThreatCircleUsesWeaponRing),
        ("range labels use short names without losing unit distinctions", CircleShortNames),
        ("undo, redo and erasing a rim label move the name between circles without changing notes", CircleLabelHistory),
        ("one free drawing slot fits a named circle", CircleLabelAtCap),
        ("the largest visible circle gets the name across local and received drawings", LargestVisibleCircle),
        ("a circle name follows its unit on the rim and shows in the cockpit only with the ring", CircleNameFollowsRim),
        ("a circle's centre follows its unit and freezes when lost", CircleFollowsUnit),
        ("a circle holds the centre unit while dragging and releases it on completion", CircleHoldsUnitDuringDrag),
        ("a circle holds the centre unit between clicks and releases it on cancellation", CircleHoldsUnitUntilCancelled),
        ("a circle's edge stays at the cursor beside a unit", CircleEdgeIgnoresUnits),
        ("a circle's 3D ring sits level with its centre", CircleRingsSitLevelWithCentre),
        ("the eraser and undo take measurements and circles", EraserAndUndoTakeBoth),
        ("the eraser's highlight moves off a measurement whose unit moves away", EraserHighlightFollowsMovingUnit),
        ("previews follow the cursor only once started", PreviewsFollowCursorOnceStarted),
        ("a placed start or centre is in progress until dropped", PlacedPointsAreInProgress),
        ("two key presses inside the window are a double tap, and a third starts over", DoubleTapNeedsTwoQuickPresses),
        ("a double tap measures from the player's aircraft", DoubleTapMeasuresFromOwnAircraft),
        ("a double tap with no aircraft only says so", DoubleTapWithoutAircraftSaysSo),
    };

    private const float Nm = NavFormat.MetersPerNauticalMile;
    private static readonly ShapeColor White = new(255, 255, 255);

    private static void TwoClicksMeasure()
    {
        var map = new FakeMap();
        var tool = new BearingRangeTool(map);
        tool.OnClick(At(0, 0));
        Expect(map.Shapes.Shapes.Count == 0, "expected no shape after the first click");
        tool.OnClick(At(3 * Nm, 3 * Nm));
        var canvas = Draw(map);
        Expect(canvas.Arrows.Count == 1 && canvas.Arrows[0].To == new Vector2(3 * Nm, 3 * Nm), "expected one arrow to the second click");
        ExpectText(canvas.Labels[0].Text, "045° 4.2nm");
    }

    private static void MeasuredEndFollowsUnit()
    {
        var map = new FakeMap();
        map.Positions[7] = new Vector3(0, 3000, Nm);
        var tool = new BearingRangeTool(map);
        tool.OnClick(At(0, 0));
        tool.OnClick(OnUnit(map, 7));
        ExpectText(Draw(map).Labels[0].Text, "000° 1.8nm 9.8k ft");

        map.Positions[7] = new Vector3(2 * Nm, 3000, 0);
        ExpectText(Draw(map).Labels[0].Text, "090° 2.5nm 9.8k ft");

        map.States[7] = TrackState.Stale;
        var stale = Draw(map);
        ExpectText(stale.Labels[0].Text, "090° 2.5nm 9.8k ft\nlost");
        Expect(stale.Arrows[0].To == new Vector2(2 * Nm, 0), "expected a stale end to stay where the unit was last known");
        var labels = new RecordingLabels();
        tool.OnFrame(labels);
        Expect(labels.Added[0].Position == new Vector3(2 * Nm, 3000, 0), "expected a stale end's 3D label at the last known altitude");
        ExpectText(labels.Added[0].Text, "090° 2.5nm 9.8k ft\nlost");

        map.States[7] = TrackState.Live;
        map.Positions[7] = new Vector3(3 * Nm, 5000, 0);
        ExpectText(Draw(map).Labels[0].Text, "090° 4.0nm 16k ft");
    }

    private static void ClickingStartAgainCancels()
    {
        var map = new FakeMap();
        map.Positions[7] = new Vector3(5000, 0, 5000);
        var tool = new BearingRangeTool(map);
        tool.OnClick(At(0, 0));
        tool.OnClick(At(40, 0));
        tool.OnClick(OnUnit(map, 7));
        tool.OnClick(OnUnit(map, 7));
        Expect(map.Shapes.Shapes.Count == 0, "expected clicking the same point or unit twice to add nothing");
        tool.OnClick(At(0, 1000));
        Expect(map.Shapes.Shapes.Count == 0, "expected the cancelled measurement to start over");
    }

    /// <summary>Two units 50 m apart on the map, inside the same-point reach, but 2 km apart in altitude; then a unit right over a fixed point.</summary>
    private static void StackedUnitStillMeasures()
    {
        var map = new FakeMap { Units = DistanceUnit.Kilometres };
        map.Positions[7] = new Vector3(0, 3000, 0);
        map.Positions[8] = new Vector3(50, 5120, 0);
        var tool = new BearingRangeTool(map);
        tool.OnClick(OnUnit(map, 7));
        tool.OnClick(OnUnit(map, 8));
        tool.OnClick(At(50, 0));
        tool.OnClick(OnUnit(map, 8));
        var canvas = Draw(map);
        Expect(canvas.Labels.Count == 2, $"expected both measurements, got {canvas.Labels.Count}");
        ExpectText(canvas.Labels[0].Text, "090° 2.1km 5100 m");
        ExpectText(canvas.Labels[1].Text, "000° 5.0km 5100 m");
    }

    private static void WorldLabelSitsOnEnd()
    {
        var map = new FakeMap();
        map.Positions[7] = new Vector3(0, 3000, -Nm);
        var tool = new BearingRangeTool(map);
        tool.OnClick(At(0, 0));
        tool.OnClick(At(Nm, 0));
        tool.OnClick(At(0, 0));
        tool.OnClick(OnUnit(map, 7));

        var labels = new RecordingLabels();
        tool.OnFrame(labels);
        Expect(labels.Added.Count == 2, $"expected a 3D label per arrow, got {labels.Added.Count}");
        Expect(labels.Added[0].Position == new Vector3(Nm, 120, 0), "expected a fixed end's label on the ground");
        ExpectText(labels.Added[0].Text, "090° 1.0nm");
        Expect(labels.Added[1].Position == new Vector3(0, 3000, -Nm), "expected a unit's label at its altitude");
        ExpectText(labels.Added[1].Text, "180° 1.8nm 9.8k ft");
    }

    /// <summary>The ground is 120 m up everywhere, so a unit 5120 m above a fixed point is 5 km from it.</summary>
    private static void RangeRunsThroughTheAir()
    {
        var map = new FakeMap { Units = DistanceUnit.Kilometres };
        map.Positions[7] = new Vector3(0, 5120, 0);
        map.Positions[8] = new Vector3(0, 3000, 0);
        map.Positions[9] = new Vector3(3000, 3000, 4000);
        map.Shapes.Add(new BearingRangeShape(new MapPoint(Vector2.Zero), new MapPoint(Vector2.Zero, 7), 120f, 0f, White));

        var tool = new BearingRangeTool(map);
        tool.OnClick(OnUnit(map, 8));
        tool.OnPointerMove(At(3840, 0));
        var preview = new RecordingCanvas(map);
        tool.DrawOverlay(preview);
        ExpectText(preview.Labels[0].Text, "090° 4.8km");
        tool.OnClick(OnUnit(map, 9));

        var canvas = Draw(map);
        ExpectText(canvas.Labels[0].Text, "000° 5.0km 5100 m");
        ExpectText(canvas.Labels[1].Text, "037° 5.0km 3000 m");
    }

    /// <summary>On a unit, the label hangs from just past its icon: the marker radius, 10 units of 10 m, beyond the head.</summary>
    private static void LabelHangsFromArrowhead()
    {
        var map = new FakeMap();
        map.Positions[7] = new Vector3(0, 0, 2000);
        var tool = new BearingRangeTool(map);
        tool.OnClick(At(0, 0));
        tool.OnClick(At(1000, 0));
        tool.OnClick(At(0, 0));
        tool.OnClick(OnUnit(map, 7));
        var canvas = Draw(map);
        Expect(canvas.Labels[0].Anchor.Equals(LabelAnchor.Bearing(Vector2.Zero, new Vector2(1000, 0))), "expected a fixed end's label on the head");
        Expect(canvas.Labels[1].Anchor.Equals(LabelAnchor.Bearing(Vector2.Zero, new Vector2(0, 2100))), "expected a unit's label past its icon");
    }

    private static void MeasureTextBuiltOnlyOnChange()
    {
        var label = new MeasureLabel();
        var first = label.BearingRange(Vector3.Zero, new Vector3(0, 0, 4.21f * Nm), false, DistanceUnit.NauticalMiles, lost: false);
        var same = label.BearingRange(Vector3.Zero, new Vector3(0.1f, 0, 4.24f * Nm), false, DistanceUnit.NauticalMiles, lost: false);
        Expect(ReferenceEquals(first, same), "expected the same text to be reused");
        ExpectText(label.BearingRange(Vector3.Zero, new Vector3(0, 0, 4.21f * Nm), false, DistanceUnit.Kilometres, lost: false), "000° 7.8km");
        ExpectText(label.BearingRange(Vector3.Zero, new Vector3(0, 0, 4.21f * Nm), false, DistanceUnit.Kilometres, lost: true), "000° 7.8km\nlost");

        var northeast = Vector3.Normalize(new Vector3(1, 0, 1));
        var level = new Vector3(0, 5500, 0);
        var climbing = label.BearingRange(level, northeast * 22000f + new Vector3(0, 5480, 0), true, DistanceUnit.Kilometres, lost: false);
        ExpectText(climbing, "045° 22km 5500 m");
        Expect(ReferenceEquals(climbing, label.BearingRange(level, northeast * 22000f + new Vector3(0, 5520, 0), true, DistanceUnit.Kilometres, lost: false)),
               "expected a climb within the shown 100 m to reuse the text");
        ExpectText(label.BearingRange(level, northeast * 22000f + new Vector3(0, 5560, 0), true, DistanceUnit.Kilometres, lost: true), "045° 22km 5600 m\nlost");
        var angels18 = new Vector3(0, 18000 * NavFormat.MetersPerFoot, 0);
        ExpectText(label.BearingRange(angels18, northeast * 12 * Nm + angels18, true, DistanceUnit.NauticalMiles, lost: false), "045° 12nm 18k ft");
        ExpectText(label.BearingRange(angels18, northeast * 12 * Nm + angels18, false, DistanceUnit.NauticalMiles, lost: false), "045° 12nm");
        var angels98 = new Vector3(0, 9800 * NavFormat.MetersPerFoot, 0);
        ExpectText(label.BearingRange(angels18, northeast * 12 * Nm + angels98, true, DistanceUnit.NauticalMiles, lost: false), "045° 12nm 9.8k ft");
        ExpectText(label.BearingRange(angels18, northeast * 12 * Nm + angels18, true, DistanceUnit.StatuteMiles, lost: false), "045° 14mi 18k ft");
        ExpectText(label.BearingRange(angels18, northeast * 12 * Nm + angels18, true, DistanceUnit.Kilometres, lost: true), "045° 22km 5500 m\nlost");
        ExpectText(label.BearingRange(angels18, new Vector3(12 * Nm, 0, 0) + angels18, true, DistanceUnit.Kilometres, lost: false), "090° 22km 5500 m");
        ExpectText(label.BearingRange(Vector3.Zero, new Vector3(0, 0, 4.24f * Nm), false, DistanceUnit.NauticalMiles, lost: false), "000° 4.2nm");
        ExpectText(label.BearingRange(Vector3.Zero, new Vector3(0, 0, 4.26f * Nm), false, DistanceUnit.NauticalMiles, lost: false), "000° 4.3nm");

        var radius = new MeasureLabel();
        var ring = radius.Radius(5 * Nm, DistanceUnit.NauticalMiles, lost: false);
        Expect(ReferenceEquals(ring, radius.Radius(5.01f * Nm, DistanceUnit.NauticalMiles, lost: false)), "expected the same radius text to be reused");
        ExpectText(ring, "5.0nm");

        var westSouthwest = new Vector3(MathF.Sin(256f * MathF.PI / 180f), 0, MathF.Cos(256f * MathF.PI / 180f)) * 5 * Nm;
        ExpectText(radius.BearingRange(Vector3.Zero, westSouthwest, false, DistanceUnit.NauticalMiles, lost: false), "256° 5.0nm");
        ExpectText(radius.Radius(5 * Nm, DistanceUnit.NauticalMiles, lost: false), "5.0nm");
    }

    private static void DraggingDrawsCircle()
    {
        var map = new FakeMap();
        var tool = new CircleTool(map);
        tool.OnPointerDown(At(0, 0));
        tool.OnPointerDrag(At(1000, 1000));
        tool.OnPointerUp(At(3000, 4000));
        var canvas = Draw(map);
        Expect(canvas.Circles.Count == 1 && canvas.Circles[0].Radius == 5000f, "expected a 5 km circle");
        Expect(canvas.Lines == 2, "expected a cross on a fixed centre");
        ExpectText(canvas.Labels[0].Text, "2.7nm");
        Expect(canvas.Labels[0].Anchor.Equals(LabelAnchor.Ring(Vector2.Zero, 5000f)), "expected the radius on the ring");
    }

    private static void ClickCenterThenEdge()
    {
        var map = new FakeMap();
        var tool = new CircleTool(map);
        Click(tool, At(0, 0));
        Expect(map.Shapes.Shapes.Count == 0, "expected a click to place only the centre");
        Click(tool, At(1000, 0));
        Expect(Draw(map).Circles is [{ Radius: 1000f }], "expected the second click to set the radius");
    }

    private static void ClickingCenterAgainCancels()
    {
        var map = new FakeMap();
        var tool = new CircleTool(map);
        Click(tool, At(0, 0));
        Click(tool, At(30, 0));
        Expect(map.Shapes.Shapes.Count == 0, "expected a second click on the centre to add nothing");
        Click(tool, At(1000, 0));
        Expect(map.Shapes.Shapes.Count == 0, "expected the cancelled circle to start over from a new centre");
    }

    private static void CircleGradientEdges()
    {
        const float mapWidthMeters = 100000f;
        const float stockUnitsPerMeter = 950f / mapWidthMeters;
        const float iconUnitsPerMeter = 900f / mapWidthMeters;
        var weapon = CircleRanges.GradientEdgeRadius(2f * 15000f * stockUnitsPerMeter, iconUnitsPerMeter);
        var detection = CircleRanges.GradientEdgeRadius(2f * 25000f * stockUnitsPerMeter, iconUnitsPerMeter);
        Expect(MathF.Abs(weapon - 15833.333f) < 0.01f, "expected the weapon gradient to end at 15,833.33 m");
        Expect(MathF.Abs(detection - 26388.889f) < 0.01f, "expected the detection gradient to end at 26,388.89 m");
        var ranges = new CircleRanges("Boltstrike", weapon, detection);
        Expect(ranges.Snap(17200f, false) == weapon, "expected the snap window above the configured weapon range");
        Expect(ranges.Snap(14000f, false) is null, "expected no snap inside the old window but too far from the visible rim");
    }

    private static void CircleSnapWindow()
    {
        var ranges = new CircleRanges("Boltstrike", 15000f, 17000f);
        Expect(ranges.Snap(13499f, false) is null, "expected no snap below the inner edge");
        Expect(ranges.Snap(13500f, false) == 15000f, "expected the inner edge to count");
        Expect(ranges.Snap(15999f, false) == 15000f, "expected the nearer weapon ring in the overlap");
        Expect(ranges.Snap(16001f, false) == 17000f, "expected the nearer detection ring in the overlap");
        Expect(ranges.Snap(18700f, false) == 17000f, "expected the outer edge to count");
        Expect(ranges.Snap(18701f, false) is null, "expected no snap past the outer edge");
        Expect(default(CircleRanges).Snap(0f, false) is null, "expected no snap without a ring");
    }

    private static void CircleAltBypassesSnap()
    {
        var map = new FakeMap { Units = DistanceUnit.Kilometres };
        map.Positions[9] = Vector3.Zero;
        map.Names[9] = "Boltstrike";
        var alt = false;
        var weapon = CircleRanges.GradientEdgeRadius(285f, 0.009f);
        var tool = new CircleTool(map, id => id == 9 ? new CircleRanges("T9K41 Boltstrike", weapon, 22000f) : default,
            freeRadius: () => alt);
        Expect(tool.Options.Count == 0, "expected no preset buttons");
        tool.OnPointerDown(OnUnit(map, 9));
        var edge = At(17200, 0);
        tool.OnPointerDrag(edge);
        var snapped = new RecordingCanvas(map);
        tool.DrawOverlay(snapped);
        Expect(snapped.Circles is [{ Radius: var previewRadius }] && previewRadius == weapon, "expected the drag to snap to the weapon rim");
        ExpectText(snapped.Labels[0].Text, "Boltstrike range, 16km");
        tool.OnPointerUp(edge);
        Expect(Draw(map).Circles is [{ Radius: var placedRadius }] && placedRadius == weapon, "expected the stored circle to keep the snapped radius");
        Expect(map.Shapes.Shapes is [CircleShape], "expected one drawing for the named circle");
        ExpectText(Draw(map).Labels[0].Text, "Boltstrike range, 16km");

        tool.OnPointerDown(OnUnit(map, 9));
        tool.OnPointerDrag(edge);
        TakeOverlayInvalid(tool);
        alt = true;
        tool.ObserveModifiers();
        Expect(TakeOverlayInvalid(tool), "expected Alt to refresh the preview even without mouse movement");
        var free = new RecordingCanvas(map);
        tool.DrawOverlay(free);
        Expect(free.Circles is [{ Radius: 17200f }], "expected Alt to keep the cursor radius");
        ExpectText(free.Labels[0].Text, "17km");
        tool.OnPointerUp(edge);
        Expect(Draw(map).Circles is [{ Radius: var savedWeapon }, { Radius: 17200f }] && savedWeapon == weapon,
            "expected Alt to keep the free radius on release");
        Expect(map.Shapes.Shapes is [CircleShape, CircleShape], "expected no separately stored name");
        Expect(Draw(map).Labels.Select(label => label.Text).SequenceEqual(new[] { "16km", "Boltstrike range, 17km" }),
            "expected the larger Alt circle to take the name");
    }

    private static void ThreatCircleUsesWeaponRing()
    {
        var map = new FakeMap();
        map.Positions[9] = new Vector3(1000, 0, 1000);
        map.Positions[10] = new Vector3(2000, 0, 2000);
        var enabled = true;
        var tool = new CircleTool(map, id => id == 9 ? new CircleRanges("Boltstrike", 15000f, 25000f)
            : new CircleRanges("Radar", 0f, 25000f), () => enabled);
        Expect(!tool.OnKeyPress(1f) && tool.CapturesDrag, "expected the first press to leave Circle in drag mode");
        Expect(tool.OnKeyPress(1.2f) && !tool.CapturesDrag && tool.InProgress, "expected a double tap to arm a threat circle");
        tool.OnClick(OnUnit(map, 10));
        Expect(map.Shapes.Shapes.Count == 0 && tool.InProgress && tool.Warning, "expected a detection-only unit to warn and leave threat mode armed");
        ExpectText(tool.Status, "No visible weapon range. Click another unit.");
        tool.OnClick(OnUnit(map, 9));
        Expect(map.Shapes.Shapes is [CircleShape { Radius: 15000f, Center.UnitId: 9 }],
            "expected a single weapon ring anchored to the clicked unit");
        Expect(!tool.InProgress && tool.CapturesDrag && !tool.Warning, "expected to clear the warning and return to drag mode");

        enabled = false;
        Expect(!tool.OnKeyPress(2f) && !tool.OnKeyPress(2.2f) && tool.CapturesDrag, "expected assist off to block threat mode");
    }

    private static void CircleShortNames()
    {
        ExpectText(CircleRanges.ShortUnitName("T9K41 Boltstrike"), "Boltstrike");
        ExpectText(CircleRanges.ShortUnitName("Alkyon AB-4"), "Alkyon");
        ExpectText(CircleRanges.ShortUnitName("Argus Class Frigate"), "Argus");
        ExpectText(CircleRanges.ShortUnitName("AeroSentry SPAAG"), "SPAAG");
        ExpectText(CircleRanges.ShortUnitName("HLT Radar Truck"), "Radar Truck");
        ExpectText(CircleRanges.ShortUnitName("HLT Fire Control"), "Fire Control");
        ExpectText(CircleRanges.ShortUnitName("HLT Flatbed"), "Flatbed");
        ExpectText(CircleRanges.ShortUnitName("HLT Fuel Tanker"), "Fuel Tanker");
        ExpectText(CircleRanges.ShortUnitName("HLT Tractor"), "Tractor");
        ExpectText(CircleRanges.ShortUnitName("HLT-CRAM"), "CRAM");
        ExpectText(CircleRanges.ShortUnitName("HLT-HEL"), "HEL");
        ExpectText(CircleRanges.ShortUnitName("MSV CRAM"), "CRAM");
        ExpectText(CircleRanges.ShortUnitName("MSV Fire Control"), "Fire Control");
        ExpectText(CircleRanges.ShortUnitName("MSV Flatbed"), "Flatbed");
        ExpectText(CircleRanges.ShortUnitName("MSV Fuel Tanker"), "Fuel Tanker");
        ExpectText(CircleRanges.ShortUnitName("MSV Tractor"), "Tractor");
        ExpectText(CircleRanges.ShortUnitName("AFV6 AA"), "AFV AA");
        ExpectText(CircleRanges.ShortUnitName("LCV25 AA"), "LCV AA");
        ExpectText(CircleRanges.ShortUnitName("LCV25 AT"), "LCV AT");
        ExpectText(CircleRanges.ShortUnitName("LCV57 AT"), "LCV AT");
        ExpectText(CircleRanges.ShortUnitName("LCV45 Recon Truck"), "Recon Truck");
        ExpectText(CircleRanges.ShortUnitName("AFV6 APC"), "AFV APC");
        ExpectText(CircleRanges.ShortUnitName("AFV8 APC"), "AFV APC");
        ExpectText(CircleRanges.ShortUnitName("AFV8 IFV"), "AFV IFV");
        ExpectText(CircleRanges.ShortUnitName("AFV70 IFV"), "AFV IFV");
        ExpectText(CircleRanges.ShortUnitName("AFV8 Mobile Air Defense"), "Mobile Air Defense");
        ExpectText(CircleRanges.ShortUnitName("Hexhound SAM"), "Hexhound SAM");
        ExpectText(CircleRanges.ShortUnitName("Linebreaker IFV"), "Linebreaker IFV");
        ExpectText(CircleRanges.ShortUnitName("AT-145 Emplacement"), "AT-145 Emplacement");
        ExpectText(CircleRanges.ShortUnitName("Copper Finch"), "Copper Finch");
        ExpectText(CircleRanges.ShortUnitName("KJ-42 Copper Finch"), "Copper Finch");
        ExpectText(CircleRanges.ShortUnitName("KJ-42 AB-4"), "KJ-42 AB-4");
        ExpectText(CircleRanges.ShortUnitName("HLT "), "HLT ");
    }

    private static void CircleLabelHistory()
    {
        var map = new FakeMap { Units = DistanceUnit.Kilometres };
        map.Positions[9] = new Vector3(50f, 0f, 50f);
        map.Names[9] = "Boltstrike";
        var store = map.Shapes;
        var color = ShapeColor.Palette[0];
        var center = new MapPoint(new Vector2(50, 50), 9);
        var small = new CircleShape(center, 10000f, 0f, color);
        var large = new CircleShape(center, 15000f, 0f, color);
        var note = new TextNote(center, 0f, "Boltstrike", color);
        Expect(store.Add(note) && store.Add(small) && store.Add(large), "expected three drawings");
        ExpectText(Draw(map).Labels[2].Text, "Boltstrike range, 15km");
        Expect(store.Undo() && store.Shapes is [TextNote, CircleShape], "expected one undo to remove the large circle");
        ExpectText(Draw(map).Labels[1].Text, "Boltstrike range, 10km");
        Expect(store.Redo() && store.Shapes is [TextNote, CircleShape, CircleShape], "expected one redo to restore the large circle");
        ExpectText(Draw(map).Labels[2].Text, "Boltstrike range, 15km");

        var eraser = new EraserTool(map);
        var labelPoint = new Vector2(50f, 15100f);
        Expect(ReferenceEquals(new ShapeHitTest(map).Find(store.Shapes, labelPoint, 1f), large), "expected to pick the label 50 m beyond the stroke");
        eraser.OnPointerMove(At(labelPoint.X, labelPoint.Y));
        eraser.OnFrame(new RecordingLabels());
        var highlight = new RecordingCanvas(map);
        eraser.DrawOverlay(highlight);
        Expect(highlight.Circles is [{ Radius: 15000f }] && highlight.Labels is [{ Text: "Boltstrike range, 15km" }],
            "expected the highlighted circle to keep its label");
        eraser.OnClick(At(labelPoint.X, labelPoint.Y));
        Expect(store.Shapes is [TextNote surviving, CircleShape remaining] && surviving == note && remaining == small,
            "expected erasing the labelled circle to leave the note and the smaller circle");
        Expect(Draw(map).Labels.Select(label => label.Text).SequenceEqual(new[] { "Boltstrike", "Boltstrike range, 10km" }),
            "expected the hand-typed note to stay and the name to move");
    }

    private static void CircleLabelAtCap()
    {
        var map = new FakeMap { Units = DistanceUnit.Kilometres };
        map.Shapes.MaxShapes = 1;
        map.Positions[9] = new Vector3(1000, 0, 1000);
        map.Names[9] = "Radar Truck";
        var tool = new CircleTool(map, _ => new CircleRanges("HLT Radar Truck", 0f, 25000f));
        Click(tool, OnUnit(map, 9));
        Click(tool, At(26000f, 1000f));
        Expect(map.Shapes.Shapes is [CircleShape { Radius: 25000f }] && map.Shapes.IsFull,
            "expected a snapped circle to use the last slot");
        ExpectText(Draw(map).Labels[0].Text, "Radar Truck range, 25km");
        Expect(map.Shapes.Undo() && map.Shapes.Shapes.Count == 0, "expected undo to free the slot");
    }

    private static void LargestVisibleCircle()
    {
        var names = new CircleNames();
        var at = new MapPoint(Vector2.Zero, 9);
        var local = new CircleShape(at, 5000f, 0f, White);
        var equal = new CircleShape(at, 5000f, 0f, White);
        var remote = new CircleShape(at, 7500f, 0f, White);
        var other = new CircleShape(new MapPoint(Vector2.Zero, 10), 3000f, 0f, White);
        var fixedCircle = new CircleShape(new MapPoint(Vector2.Zero), 20000f, 0f, White);
        var invisible = new CircleShape(at, 20000f, 0f, new ShapeColor(255, 255, 255, 0));
        var empty = new CircleShape(new MapPoint(Vector2.Zero, 11), 0f, 0f, White);
        var store = new ShapeStore();
        store.Add(local);
        store.Add(fixedCircle);
        store.Add(invisible);
        store.Add(empty);
        var received = new MapShape[] { equal, remote, other };
        remote.Channel = "Wing";
        names.Update(store, received, 0.5f);
        Expect(names.IsLargest(remote) && names.IsLargest(other) && !names.IsLargest(local) && !names.IsLargest(equal) &&
            !names.IsLargest(fixedCircle) && !names.IsLargest(invisible) && !names.IsLargest(empty),
            "expected one positive visible unit-anchored winner per unit");
        names.Update(store, received, 0f);
        Expect(names.IsLargest(local) && !names.IsLargest(remote), "expected a hidden other-channel circle not to take the name");
        Expect(names.IsLargest(remote, cockpit: true), "expected the cockpit name to ignore map-only opacity");
        store.DrawingChannel = "Wing";
        names.Update(store, received, 0f);
        Expect(names.IsLargest(remote) && !names.IsLargest(local), "expected the visible circle to get the name after changing channels");
        store.DrawingChannel = string.Empty;
        names.Update(store, new MapShape[] { equal, other }, 0.5f);
        Expect(names.IsLargest(local) && !names.IsLargest(equal), "expected equal radii to prefer the local circle");

        store.DrawingChannel = "Wing";
        var larger = new CircleShape(at, 8500f, 0f, White);
        store.Add(larger);
        store.DrawingChannel = string.Empty;
        var none = Array.Empty<MapShape>();
        names.Update(store, none, 0f);
        Expect(names.IsLargest(local), "expected the local circle to be named before leaving the team");
        store.KeepLocal();
        names.Update(store, none, 0f);
        Expect(names.IsLargest(larger), "expected the largest circle to get the name once its channel becomes local");
    }

    private static void CircleNameFollowsRim()
    {
        var map = new FakeMap { Units = DistanceUnit.Kilometres };
        var circle = new CircleShape(new MapPoint(Vector2.Zero, 9), 15833.33f, 0f, White);
        map.Received = new MapShape[] { circle };
        map.Names[9] = "Boltstrike";
        var canvas = new RecordingCanvas(map);
        circle.Draw(canvas);
        ExpectText(canvas.Labels[0].Text, "16km\nlost");

        foreach (var position in new[] { new Vector3(1000, 120, 2500), new Vector3(2000, 225, 3500) })
        {
            map.Positions[9] = position;
            canvas = new RecordingCanvas(map);
            circle.Draw(canvas);
            var (anchor, text) = canvas.Labels.Single();
            ExpectText(text, "Boltstrike range, 16km");
            LabelLayout.Candidate(anchor, Vector2.One, 0, out var rim, out var labelCenter);
            Expect(rim == new Vector2(position.X, position.Z + circle.Radius), "expected the name anchored on the exact north rim");
            Expect(labelCenter == rim + Vector2.UnitY * 5, "expected the name's lower edge four units outside the rim");
            var hud = new RecordingLabels();
            circle.AddWorldRing(map, hud);
            Expect(hud.Added is [{ Position: var labelAt, Text: "Boltstrike" }] && labelAt == position + Vector3.UnitZ * circle.Radius,
                "expected the cockpit name on the same world rim at unit altitude");
        }

        var noRing = new RecordingLabels { AcceptRings = false };
        circle.AddWorldRing(map, noRing);
        Expect(noRing.Added.Count == 0, "expected no floating name when its cockpit ring is hidden");
        map.States[9] = TrackState.Stale;
        canvas = new RecordingCanvas(map);
        circle.Draw(canvas);
        ExpectText(canvas.Labels[0].Text, "Boltstrike range, 16km\nlost");
        var lost = new RecordingLabels();
        circle.AddWorldRing(map, lost);
        ExpectText(lost.Added.Single().Text, "Boltstrike\nlost");
    }

    private static void CircleFollowsUnit()
    {
        var map = new FakeMap { Units = DistanceUnit.Kilometres };
        map.Positions[9] = new Vector3(1000, 0, 1000);
        var tool = new CircleTool(map);
        Click(tool, OnUnit(map, 9));
        Click(tool, At(6000, 1000));
        map.Positions[9] = new Vector3(2000, 0, 3000);
        var canvas = Draw(map);
        Expect(canvas.Circles[0].Center == new Vector2(2000, 3000), "expected the ring to follow the unit");
        Expect(canvas.Lines == 0, "expected no cross over a unit's icon");

        map.States[9] = TrackState.Unknown;
        map.Positions.Remove(9);
        var lost = Draw(map);
        ExpectText(lost.Labels[0].Text, "5.0km\nlost");
        Expect(lost.Circles[0].Center == new Vector2(2000, 3000), "expected a destroyed unit's ring to stay where it was last known");
    }

    private static void CircleHoldsUnitDuringDrag()
    {
        var map = new FakeMap();
        map.Positions[9] = Vector3.Zero;
        var tool = new CircleTool(map);
        tool.OnPointerDown(OnUnit(map, 9));
        tool.OnPointerDrag(At(1000, 0));
        Expect(tool.CenterUnitId == 9, "expected the centre unit while dragging off its icon");
        tool.OnPointerUp(At(1000, 0));
        Expect(tool.CenterUnitId == 0, "expected the completed circle to release the centre unit");
    }

    private static void CircleHoldsUnitUntilCancelled()
    {
        var map = new FakeMap();
        map.Positions[9] = Vector3.Zero;
        var tool = new CircleTool(map);
        Click(tool, OnUnit(map, 9));
        tool.OnPointerMove(At(1000, 0));
        Expect(tool.CenterUnitId == 9, "expected the centre unit between clicks");
        Click(tool, OnUnit(map, 9));
        Expect(tool.CenterUnitId == 0, "expected a second click on the centre to release the unit");
        Click(tool, OnUnit(map, 9));
        tool.OnDeactivate();
        Expect(tool.CenterUnitId == 0, "expected deactivation to release the unit");
    }

    /// <summary>The cursor is within snapping reach of a unit's icon 100 m past it, which the centre would take but the edge mustn't.</summary>
    private static void CircleEdgeIgnoresUnits()
    {
        var map = new FakeMap();
        map.Positions[9] = new Vector3(3100, 0, 0);
        var besideUnit = new MapPointer(new Vector2(3000, 0), new MapPoint(new Vector2(3100, 0), 9));
        var tool = new CircleTool(map);
        tool.OnPointerDown(At(0, 0));
        tool.OnPointerDrag(besideUnit);
        var preview = new RecordingCanvas(map);
        tool.DrawOverlay(preview);
        Expect(preview.Circles is [{ Radius: 3000f }], "expected the preview's edge at the cursor");
        tool.OnPointerUp(besideUnit);
        Expect(Draw(map).Circles is [{ Radius: 3000f }], "expected the radius to reach the cursor, not the unit");
    }

    private static void CircleRingsSitLevelWithCentre()
    {
        var map = new FakeMap();
        map.Positions[9] = new Vector3(1000, 4000, 1000);
        var tool = new CircleTool(map);
        Click(tool, At(0, 0));
        Click(tool, At(3000, 0));
        Click(tool, OnUnit(map, 9));
        Click(tool, At(1000, 3000));

        var labels = new RecordingLabels();
        tool.OnFrame(labels);
        Expect(labels.Rings.Count == 2, $"expected a 3D ring per circle, got {labels.Rings.Count}");
        Expect(labels.Rings[0] == (new Vector3(1000, 4000, 1000), 2000f), "expected the newest ring first, at its unit's altitude");
        Expect(labels.Rings[1] == (new Vector3(0, 120, 0), 3000f), "expected a fixed centre's ring on the ground");
    }

    private static void EraserAndUndoTakeBoth()
    {
        var map = new FakeMap();
        var measure = new BearingRangeTool(map);
        measure.OnClick(At(0, 0));
        measure.OnClick(At(1000, 0));
        var circle = new CircleTool(map);
        circle.OnPointerDown(At(0, 5000));
        circle.OnPointerUp(At(1000, 5000));
        Expect(map.Shapes.Shapes.Count == 2, "expected an arrow and a circle");

        var eraser = new EraserTool(map);
        eraser.OnClick(At(500, 30));
        eraser.OnClick(At(0, 6000));
        Expect(map.Shapes.Shapes.Count == 0, "expected the eraser to take the arrow and the ring");
        map.Shapes.Undo();
        map.Shapes.Undo();
        Expect(map.Shapes.Shapes.Count == 2, "expected undo to bring both back");
    }

    /// <summary>The cursor sits 40 m from an arrow to a unit and 60 m from a fixed one, then the unit flies off.</summary>
    private static void EraserHighlightFollowsMovingUnit()
    {
        var map = new FakeMap();
        map.Positions[7] = new Vector3(0, 0, 1000);
        var measure = new BearingRangeTool(map);
        measure.OnClick(At(0, 0));
        measure.OnClick(OnUnit(map, 7));
        measure.OnClick(At(100, 0));
        measure.OnClick(At(100, 1000));

        var eraser = new EraserTool(map);
        eraser.OnPointerMove(At(40, 500));
        eraser.OnFrame(new RecordingLabels());
        var highlight = new RecordingCanvas(map);
        eraser.DrawOverlay(highlight);
        Expect(highlight.Arrows is [{ To: { X: 0f, Y: 1000f } }], "expected the arrow to the unit highlighted");
        TakeOverlayInvalid(eraser);

        map.Positions[7] = new Vector3(1000, 0, 1000);
        eraser.OnFrame(new RecordingLabels());
        Expect(TakeOverlayInvalid(eraser), "expected the highlight to change with the cursor still");
        highlight = new RecordingCanvas(map);
        eraser.DrawOverlay(highlight);
        Expect(highlight.Arrows is [{ To: { X: 100f, Y: 1000f } }], "expected the fixed arrow now under the cursor highlighted");
    }

    private static void PreviewsFollowCursorOnceStarted()
    {
        var map = new FakeMap();
        var measure = new BearingRangeTool(map);
        measure.OnPointerMove(At(100, 0));
        Expect(!TakeOverlayInvalid(measure), "expected no measurement redraw before a start is picked");
        measure.OnClick(At(0, 0));
        TakeOverlayInvalid(measure);
        measure.OnPointerMove(At(500, 0));
        Expect(TakeOverlayInvalid(measure), "expected the measurement preview to follow the cursor");

        var circle = new CircleTool(map);
        circle.OnPointerMove(At(100, 0));
        Expect(!TakeOverlayInvalid(circle), "expected no circle redraw before a centre is picked");
        Click(circle, At(0, 0));
        TakeOverlayInvalid(circle);
        circle.OnPointerMove(At(500, 0));
        Expect(TakeOverlayInvalid(circle), "expected the circle preview to follow the cursor");
    }

    /// <summary>What a right-click cancels: the host drops it through OnDeactivate.</summary>
    private static void PlacedPointsAreInProgress()
    {
        var map = new FakeMap();
        var measure = new BearingRangeTool(map);
        measure.OnClick(At(0, 0));
        Expect(measure.InProgress, "expected a placed start to be in progress");
        measure.OnDeactivate();
        Expect(!measure.InProgress, "expected a dropped start to be gone");

        var circle = new CircleTool(map);
        Click(circle, At(0, 0));
        Expect(circle.InProgress, "expected a placed centre to be in progress");
        circle.OnDeactivate();
        Expect(!circle.InProgress, "expected a dropped centre to be gone");
    }

    private static void DoubleTapNeedsTwoQuickPresses()
    {
        var tap = new DoubleTap();
        Expect(!tap.Press(10f), "expected a first press to be a single tap");
        Expect(tap.Press(10f + DoubleTap.Window - 0.01f), "expected a second press inside the window to be a double tap");
        Expect(!tap.Press(10f + DoubleTap.Window), "expected a third quick press to start over");
        Expect(tap.Press(10f + DoubleTap.Window + 0.1f), "expected a fourth quick press to make the next double tap");

        var slow = new DoubleTap();
        Expect(!slow.Press(20f) && !slow.Press(20f + DoubleTap.Window + 0.01f), "expected two presses outside the window to be single taps");
        Expect(slow.Press(20f + DoubleTap.Window + 0.2f), "expected the later press to start the window again");
    }

    /// <summary>A start already placed gives way to the aircraft, which the arrow then follows.</summary>
    private static void DoubleTapMeasuresFromOwnAircraft()
    {
        var map = new FakeMap();
        map.Positions[1] = new Vector3(0, 3000, 0);
        map.OwnAircraft = new MapPoint(Vector2.Zero, 1);
        var tool = new BearingRangeTool(map);
        tool.OnClick(At(5000, 5000));
        tool.StartAtOwnAircraft();
        Expect(tool.InProgress && tool.Status.StartsWith("From your aircraft", StringComparison.Ordinal) && !tool.Warning,
            $"expected the start on the aircraft, got \"{tool.Status}\"");
        tool.OnClick(At(0, Nm));
        var shape = map.Shapes.Shapes.Single() as BearingRangeShape;
        Expect(shape is { From.UnitId: 1, To.IsAnchored: false }, "expected a measurement from the aircraft to the clicked point");
        Expect(!tool.InProgress && !tool.Status.StartsWith("From", StringComparison.Ordinal), "expected the next measurement to start with a click");
    }

    private static void DoubleTapWithoutAircraftSaysSo()
    {
        var map = new FakeMap();
        var tool = new BearingRangeTool(map);
        tool.OnClick(At(0, 0));
        tool.StartAtOwnAircraft();
        Expect(tool.Warning && tool.Status == "No aircraft to measure from.", $"expected a warning, got \"{tool.Status}\"");
        Expect(tool.InProgress, "expected the placed start kept");
        tool.OnClick(At(0, Nm));
        Expect(!tool.Warning && map.Shapes.Shapes.Count == 1, "expected the click to measure from the placed start and clear the warning");
    }

    private static MapPointer At(float x, float y) => new(new Vector2(x, y), null);

    /// <summary>A click on a unit's icon, as the input routing reports it: anchored at the icon's current position.</summary>
    private static MapPointer OnUnit(FakeMap map, uint id)
    {
        var at = new Vector2(map.Positions[id].X, map.Positions[id].Z);
        return new MapPointer(at, new MapPoint(at, id));
    }

    private static void Click(MapTool tool, MapPointer pointer)
    {
        tool.OnPointerDown(pointer);
        tool.OnPointerUp(pointer);
    }

    private static RecordingCanvas Draw(FakeMap map)
    {
        var canvas = new RecordingCanvas(map);
        var shapes = map.Shapes.Shapes;
        for (var i = 0; i < shapes.Count; i++)
        {
            shapes[i].Draw(canvas);
        }

        return canvas;
    }

    /// <summary>
    /// Units sit at the global positions their side reports (X east, Y altitude, Z north), live unless
    /// <see cref="States"/> says otherwise. Resolved through <see cref="KnownPositions"/>, as the game side does.
    /// </summary>
    private sealed class FakeMap : IMapToolContext, ICircleNames
    {
        private readonly KnownPositions _known = new();
        private readonly CircleNames _circleNames = new();

        public Dictionary<uint, Vector3> Positions { get; } = new();
        public Dictionary<uint, string> Names { get; } = new();
        public IReadOnlyList<MapShape> Received { get; set; } = Array.Empty<MapShape>();
        public Dictionary<uint, TrackState> States { get; } = new();
        public ShapeStore Shapes { get; } = new();
        public ShapeColor Color => White;
        public float LineWidth => 1.5f;
        public DistanceUnit Units { get; set; } = DistanceUnit.NauticalMiles;
        public float MetersPerIconUnit => 10f;
        public float TextSize => 10f;
        public MapPoint? OwnAircraft { get; set; }

        public string? CircleName(CircleShape circle, bool cockpit = false)
        {
            _circleNames.Update(Shapes, Received, 0.5f);
            var unit = circle.Center.UnitId;
            return _circleNames.IsLargest(circle, cockpit) && Positions.ContainsKey(unit) && Names.TryGetValue(unit, out var name) ? name : null;
        }

        public bool TryResolve(MapPoint point, out Vector2 position)
        {
            var found = TryResolveWorld(point, out var world);
            position = new Vector2(world.X, world.Z);
            return found;
        }

        public bool TryResolveWorld(MapPoint point, out Vector3 position)
        {
            if (!point.IsAnchored)
            {
                position = new Vector3(point.Position.X, 0f, point.Position.Y);
                return true;
            }

            var state = !Positions.TryGetValue(point.UnitId, out var reported) ? TrackState.Unknown
                : States.TryGetValue(point.UnitId, out var set) ? set
                : TrackState.Live;
            if (!_known.TryResolve(point.UnitId, state, reported, out position))
            {
                position = new Vector3(point.Position.X, 0f, point.Position.Y);
            }

            return state == TrackState.Live;
        }

        public float GroundElevation(Vector2 position) => 120f;
    }

    private sealed class RecordingCanvas : IMapCanvas, ICircleNames
    {
        private readonly IMapView _view;

        public RecordingCanvas(IMapView view) => _view = view;

        public List<(Vector2 From, Vector2 To)> Arrows { get; } = new();
        public List<(Vector2 Center, float Radius)> Circles { get; } = new();
        public List<(LabelAnchor Anchor, string Text)> Labels { get; } = new();
        public int Lines { get; private set; }

        public DistanceUnit Units => _view.Units;
        public float MetersPerIconUnit => _view.MetersPerIconUnit;
        public float TextSize => _view.TextSize;
        public MapPoint? OwnAircraft => _view.OwnAircraft;

        public string? CircleName(CircleShape circle, bool cockpit = false) => circle.NameOn(_view, cockpit);

        public bool TryResolve(MapPoint point, out Vector2 position) => _view.TryResolve(point, out position);
        public bool TryResolveWorld(MapPoint point, out Vector3 position) => _view.TryResolveWorld(point, out position);
        public void Line(Vector2 from, Vector2 to, ShapeColor color) => Lines++;
        public void Arrow(Vector2 from, Vector2 to, ShapeColor color) => Arrows.Add((from, to));
        public void Polyline(IReadOnlyList<Vector2> points, ShapeColor color) => Lines++;
        public void Circle(Vector2 center, float radius, ShapeColor color) => Circles.Add((center, radius));

        public void Marker(Vector2 position, ShapeColor color)
        {
        }

        public void Label(LabelAnchor anchor, string text, ShapeColor color, NoMapOverhaul.Runways.GlideScale? glide = null, LineAccent? accent = null, float textScale = 1f) => Labels.Add((anchor, text));
    }

    private sealed class RecordingLabels : IWorldLabels
    {
        public bool AcceptRings { get; init; } = true;
        public List<(Vector3 Position, string Text)> Added { get; } = new();
        public List<(Vector3 Center, float Radius)> Rings { get; } = new();

        public void Add(Vector3 position, string text, ShapeColor color) => Added.Add((position, text));
        public void AddBelow(Vector3 position, string text, ShapeColor color, LineAccent? accent = null) => Added.Add((position, text));
        public bool TryRing(Vector3 center, float radius, ShapeColor color, object owner)
        {
            if (!AcceptRings) return false;
            Rings.Add((center, radius));
            return true;
        }
    }
}
