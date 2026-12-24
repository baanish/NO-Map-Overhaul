using System.Numerics;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.MapTools.BearingRange;
using NoMapOverhaul.MapTools.Circle;
using NoMapOverhaul.MapTools.Eraser;
using NoMapOverhaul.MapTools.Pen;
using NoMapOverhaul.MapTools.Recolor;
using NoMapOverhaul.MapTools.Text;
using NoMapOverhaul.MapTools.Waypoint;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>
/// The map tools' shared logic: the shape store and its history, distance and bearing text, the eraser's hit test, and recolouring.
/// Positions are meters, X east and Y north. The fake map has 10 m per icon unit, so the eraser reaches 80 m.
/// </summary>
internal static class MapToolTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("undo and redo step through edits", UndoRedoStepThroughEdits),
        ("a new edit drops the redo steps", NewEditDropsRedo),
        ("clear is one undo step", ClearIsOneUndoStep),
        ("the shape cap refuses adds but not undo", ShapeCapRefusesAddsNotUndo),
        ("the point cap counts every shape", PointCapCountsEveryShape),
        ("replace keeps the id and the draw order", ReplaceKeepsIdAndOrder),
        ("reset forgets the history", ResetForgetsHistory),
        ("a destroyed unit takes its arrows, circles, notes and route waypoints, and no undo brings them back", DestroyedUnitTakesItsDrawings),
        ("restore brings back the shapes and the history", RestoreBringsBackShapesAndHistory),
        ("history keeps the last 100 steps", HistoryKeepsLastSteps),
        ("bearings are three digits true", BearingsAreThreeDigitsTrue),
        ("distances round per unit", DistancesRoundPerUnit),
        ("altitudes round per unit", AltitudesRoundPerUnit),
        ("the game's unit system picks the unit", GameUnitSystemPicksUnit),
        ("the hit test measures lines, rings, and labels", HitTestMeasuresShapes),
        ("the hit test finds a label where the map placed it", HitTestFindsPlacedLabel),
        ("the hit test reaches a wide arrow's barbs", HitTestReachesArrowBarbs),
        ("the topmost of overlapping shapes is hit", TopmostShapeIsHit),
        ("the eraser takes the nearest shape in reach", EraserTakesNearestInReach),
        ("the eraser misses beyond reach", EraserMissesBeyondReach),
        ("an erased shape comes back with undo", ErasedShapeComesBackWithUndo),
        ("the eraser redraws its highlight only for a different shape", EraserHighlightRedrawsOnlyForDifferentShape),
        ("recolour gives a drawing the picked colour as one undo step, on its channel", RecolorIsOneUndoStepOnItsChannel),
        ("recolour leaves a drawing already in the picked colour alone", RecolorSkipsSameColor),
        ("every shape recolours with its geometry and text", EveryShapeRecolorsWithItsGeometry),
        ("the recolour preview redraws for a new colour on the same shape", RecolorPreviewFollowsTheColor),
        ("right-click is the game's unless the menu is open with no unit to order", RightClickIsGamesUnlessMenuOpen),
        ("right-click cancels mid-draw, else removes the tool's own mark, else deletes a drawing", RightClickCancelsElseDeletes),
    };

    private static readonly ShapeColor White = new(255, 255, 255);
    private static readonly ShapeColor Red = new(255, 64, 64);

    private static void UndoRedoStepThroughEdits()
    {
        var store = new ShapeStore();
        var a = Line(0, 0, 100, 0);
        var b = Line(0, 100, 100, 100);
        store.Add(a);
        store.Add(b);
        ExpectShapes(store, a, b);
        Expect(store.Undo() && store.Undo() && !store.Undo(), "expected exactly two undo steps");
        ExpectShapes(store);
        Expect(store.Redo(), "expected a redo step");
        ExpectShapes(store, a);
        Expect(store.Redo() && !store.Redo(), "expected exactly two redo steps");
        ExpectShapes(store, a, b);
    }

    private static void NewEditDropsRedo()
    {
        var store = new ShapeStore();
        var a = Line(0, 0, 100, 0);
        var c = Line(0, 200, 100, 200);
        store.Add(a);
        store.Add(Line(0, 100, 100, 100));
        store.Undo();
        store.Add(c);
        ExpectShapes(store, a, c);
        Expect(!store.CanRedo, "expected the undone shape to be gone for good");
    }

    private static void ClearIsOneUndoStep()
    {
        var store = new ShapeStore();
        store.Clear();
        Expect(!store.CanUndo, "expected clearing nothing to add no step");
        var a = Line(0, 0, 100, 0);
        var b = Line(0, 100, 100, 100);
        store.Add(a);
        store.Add(b);
        store.Clear();
        ExpectShapes(store);
        store.Undo();
        ExpectShapes(store, a, b);
    }

    private static void ShapeCapRefusesAddsNotUndo()
    {
        var store = new ShapeStore { MaxShapes = 2 };
        var a = Line(0, 0, 100, 0);
        var b = Line(0, 100, 100, 100);
        Expect(store.Add(a) && store.Add(b), "expected room for two shapes");
        Expect(store.IsFull && !store.Add(Line(0, 200, 100, 200)), "expected a third shape to be refused");
        ExpectShapes(store, a, b);
        store.Remove(a);
        store.MaxShapes = 1;
        store.Undo();
        ExpectShapes(store, a, b);
    }

    private static void PointCapCountsEveryShape()
    {
        var store = new ShapeStore { MaxPoints = 10 };
        var six = Line(0, 0, 100, 0, points: 6);
        Expect(store.Add(six), "expected 6 points to fit");
        Expect(!store.Add(Line(0, 0, 100, 0, points: 5)), "expected 11 points to be refused");
        Expect(store.Add(Line(0, 0, 100, 0, points: 4)), "expected exactly 10 points to fit");
        Expect(!store.Replace(six, Line(0, 0, 100, 0, points: 7)), "expected growing past the cap to be refused");
        Expect(store.Replace(six, Line(0, 0, 100, 0, points: 2)), "expected shrinking to be allowed");
        Expect(store.PointCount == 6, $"expected 6 points in total, got {store.PointCount}");
    }

    private static void ReplaceKeepsIdAndOrder()
    {
        var store = new ShapeStore();
        var a = Line(0, 0, 100, 0);
        var b = Line(0, 100, 100, 100);
        var c = Line(0, 200, 100, 200);
        var edited = Line(0, 150, 100, 150);
        store.Add(a);
        store.Add(b);
        store.Add(c);
        Expect(store.Replace(b, edited), "expected the replace to succeed");
        ExpectShapes(store, a, edited, c);
        Expect(edited.Id == b.Id && edited.Id != a.Id, "expected the replacement to keep the old id");
        store.Undo();
        ExpectShapes(store, a, b, c);
    }

    private static void ResetForgetsHistory()
    {
        var store = new ShapeStore();
        store.Add(Line(0, 0, 100, 0));
        store.Add(Line(0, 100, 100, 100));
        store.Undo();
        store.Reset();
        ExpectShapes(store);
        Expect(!store.CanUndo && !store.CanRedo, "expected no history after a reset");
    }

    /// <summary>
    /// Arrows with either end on the unit, and circles and notes on it, go from every step, and the route loses the
    /// unit's waypoint under the same id. Drawings on other units or fixed points stay.
    /// </summary>
    private static void DestroyedUnitTakesItsDrawings()
    {
        static MapPoint On(uint unit) => new(new Vector2(unit * 100f, 0), unit);
        var fixedPoint = new MapPoint(new Vector2(900, 0));
        var route = new WaypointRoute(White, new RouteWaypoint(fixedPoint, 0)).With(new RouteWaypoint(On(7), 0));
        var other = new CircleShape(On(8), 500f, 0, White);
        var line = Line(0, 0, 100, 0);
        var store = new ShapeStore();
        store.Add(new BearingRangeShape(On(7), fixedPoint, 0, 0, White));
        store.Add(route);
        store.Add(new BearingRangeShape(On(8), On(7), 0, 0, White));
        store.Add(other);
        store.Add(new CircleShape(On(7), 500f, 0, White));
        store.Add(line);
        store.Add(new TextNote(On(7), 0, "SAM", White));
        store.Undo();

        var routeId = route.Id;
        Expect(UnitDeath.ForgetDrawings(store, null, 7) == 5, "expected both arrows, the circle, the note and the route changed");
        Expect(store.Shapes.Count == 3 && store.Shapes[0] is WaypointRoute { Count: 1 } left && left.Id == routeId &&
            left[0].Point.Equals(fixedPoint) && ReferenceEquals(store.Shapes[1], other) && ReferenceEquals(store.Shapes[2], line),
            "expected the route with its fixed waypoint alone, then the other unit's circle and the line");
        Expect(!store.CanRedo, "expected no redo left to bring the note back");
        var steps = 0;
        while (store.Undo())
        {
            steps++;
        }

        Expect(steps == 3, $"expected one undo step per drawing left, got {steps}");
        Expect(UnitDeath.ForgetDrawings(store, null, 0) == 0, "expected an unanchored point to take nothing");
    }

    /// <summary>The perf test swaps its own drawings in and must hand back the player's, undo and redo included.</summary>
    private static void RestoreBringsBackShapesAndHistory()
    {
        var store = new ShapeStore();
        var a = Line(0, 0, 100, 0);
        var b = Line(0, 100, 100, 100);
        store.Add(a);
        store.Add(b);
        store.Undo();
        var saved = store.Save();
        store.Reset();
        store.Add(Line(0, 200, 100, 200));
        store.Restore(saved);
        ExpectShapes(store, a);
        Expect(store.Redo(), "expected the redo step back");
        ExpectShapes(store, a, b);
        Expect(store.Undo() && store.Undo() && !store.CanUndo, "expected exactly the saved undo steps");
    }

    private static void HistoryKeepsLastSteps()
    {
        var store = new ShapeStore();
        for (var i = 0; i < ShapeStore.HistoryDepth + 50; i++)
        {
            store.Add(Line(0, i, 100, i));
        }

        var undone = 0;
        while (store.Undo())
        {
            undone++;
        }

        Expect(undone == ShapeStore.HistoryDepth, $"expected {ShapeStore.HistoryDepth} undo steps, got {undone}");
        Expect(store.Shapes.Count == 50, $"expected the 50 oldest shapes to stay, got {store.Shapes.Count}");
    }

    private static void BearingsAreThreeDigitsTrue()
    {
        ExpectText(NavFormat.Bearing(NavFormat.BearingDegrees(Vector2.Zero, new Vector2(0, 1000))), "000°");
        ExpectText(NavFormat.Bearing(NavFormat.BearingDegrees(Vector2.Zero, new Vector2(1000, 1000))), "045°");
        ExpectText(NavFormat.Bearing(NavFormat.BearingDegrees(Vector2.Zero, new Vector2(0, -1000))), "180°");
        ExpectText(NavFormat.Bearing(NavFormat.BearingDegrees(Vector2.Zero, new Vector2(-1000, 0))), "270°");
        ExpectText(NavFormat.Bearing(359.6f), "000°");
        ExpectText(NavFormat.Bearing(7.4f), "007°");
        ExpectText(NavFormat.Bearing(-90f), "270°");
        ExpectText(NavFormat.Bearing(float.NaN), "000°");
    }

    private static void DistancesRoundPerUnit()
    {
        ExpectText(NavFormat.Distance(NavFormat.MetersPerNauticalMile * 4.24f, DistanceUnit.NauticalMiles), "4.2nm");
        ExpectText(NavFormat.Distance(NavFormat.MetersPerNauticalMile * 9.96f, DistanceUnit.NauticalMiles), "10nm");
        ExpectText(NavFormat.Distance(12345f, DistanceUnit.Kilometres), "12km");
        ExpectText(NavFormat.Distance(850f, DistanceUnit.Kilometres), "850m");
        ExpectText(NavFormat.Distance(999.6f, DistanceUnit.Kilometres), "1.0km");
        ExpectText(NavFormat.Distance(NavFormat.MetersPerStatuteMile * 2.5f, DistanceUnit.StatuteMiles), "2.5mi");
        ExpectText(NavFormat.Distance(-5f, DistanceUnit.Kilometres), "0m");
        Expect(NavFormat.DistanceKey(NavFormat.MetersPerNauticalMile * 4.21f, DistanceUnit.NauticalMiles) ==
               NavFormat.DistanceKey(NavFormat.MetersPerNauticalMile * 4.24f, DistanceUnit.NauticalMiles),
            "expected distances that read the same to share a key");
        Expect(NavFormat.DistanceKey(NavFormat.MetersPerNauticalMile * 4.24f, DistanceUnit.NauticalMiles) !=
               NavFormat.DistanceKey(NavFormat.MetersPerNauticalMile * 4.26f, DistanceUnit.NauticalMiles),
            "expected 4.2nm and 4.3nm to differ");
    }

    private static void AltitudesRoundPerUnit()
    {
        const float Ft = NavFormat.MetersPerFoot;
        ExpectText(NavFormat.Altitude(4540 * Ft, DistanceUnit.NauticalMiles), "4.5k ft");
        ExpectText(NavFormat.Altitude(9940 * Ft, DistanceUnit.NauticalMiles), "9.9k ft");
        ExpectText(NavFormat.Altitude(9960 * Ft, DistanceUnit.NauticalMiles), "10k ft");
        ExpectText(NavFormat.Altitude(18400 * Ft, DistanceUnit.StatuteMiles), "18k ft");
        ExpectText(NavFormat.Altitude(5549f, DistanceUnit.Kilometres), "5500 m");
        ExpectText(NavFormat.Altitude(12350f, DistanceUnit.Kilometres), "12400 m");
        ExpectText(NavFormat.Altitude(-20f, DistanceUnit.Kilometres), "0 m");
        ExpectText(NavFormat.Altitude(-20f, DistanceUnit.NauticalMiles), "0.0k ft");
        Expect(NavFormat.AltitudeKey(5480f, DistanceUnit.Kilometres) == NavFormat.AltitudeKey(5520f, DistanceUnit.Kilometres),
            "expected altitudes that read the same to share a key");
        Expect(NavFormat.AltitudeKey(4540 * Ft, DistanceUnit.NauticalMiles) != NavFormat.AltitudeKey(4560 * Ft, DistanceUnit.NauticalMiles),
            "expected 4.5k ft and 4.6k ft to differ");
    }

    private static void GameUnitSystemPicksUnit()
    {
        Expect(NavFormat.Resolve(UnitsSetting.Game, gameIsMetric: true) == DistanceUnit.Kilometres, "expected metric to mean kilometres");
        Expect(NavFormat.Resolve(UnitsSetting.Game, gameIsMetric: false) == DistanceUnit.NauticalMiles, "expected imperial to mean nautical miles");
        Expect(NavFormat.Resolve(UnitsSetting.StatuteMiles, gameIsMetric: true) == DistanceUnit.StatuteMiles, "expected the override to win");
    }

    private static void HitTestMeasuresShapes()
    {
        var hitTest = new ShapeHitTest(new FakeContext());
        var line = new[] { Line(0, 0, 1000, 0) };
        Expect(hitTest.Find(line, new Vector2(500, 70), 80f) is not null, "expected a click 70 m off the line to hit");
        Expect(hitTest.Find(line, new Vector2(1100, 0), 80f) is null, "expected a click 100 m past the end to miss");

        var ring = new MapShape[] { new Ring(Vector2.Zero, 1000f) };
        Expect(hitTest.Find(ring, new Vector2(1050, 0), 80f) is not null, "expected a click on the ring to hit");
        Expect(hitTest.Find(ring, Vector2.Zero, 80f) is null, "expected a click in the middle of the ring to miss");

        // "ABCD" in 10-unit text at 10 m per unit, with a 1-unit rim: 130 m either side of the point and 60 m above and below.
        var note = new MapShape[] { new Note(new Vector2(5000, 0), "ABCD") };
        Expect(hitTest.Find(note, new Vector2(5100, 30), 0f) is not null, "expected a click on the text to hit");
        Expect(hitTest.Find(note, new Vector2(5250, 0), 80f) is null, "expected a click 130 m past the text to miss");
    }

    /// <summary>The map moved the label 40 icon units (400 m) north of its point, as it does onto a leader.</summary>
    private static void HitTestFindsPlacedLabel()
    {
        var note = new MapShape[] { new Note(new Vector2(5000, 0), "ABCD") };
        var hitTest = new ShapeHitTest(new FakeContext(), new OnePlacement(LabelBox.Around(new Vector2(500, 40), new Vector2(13, 6))));
        Expect(hitTest.Find(note, new Vector2(5100, 430), 0f) is not null, "expected a click on the placed label to hit");
        Expect(hitTest.Find(note, new Vector2(5000, 0), 80f) is null, "expected a click where the label would first go to miss");
    }

    /// <summary>
    /// At the widest line, 8 units, the head is 40 units (400 m) long and its barbs end 169 m either side of the shaft, at
    /// about (637, ±169). A click near a barb's end is 160 m from the shaft, twice the eraser's reach.
    /// </summary>
    private static void HitTestReachesArrowBarbs()
    {
        var arrow = new MapShape[] { new Arrow(Vector2.Zero, new Vector2(1000, 0)) };
        var hitTest = new ShapeHitTest(new FakeContext { LineWidth = 8f });
        Expect(hitTest.Find(arrow, new Vector2(650, 160), 80f) is not null, "expected a click on the upper barb to hit");
        Expect(hitTest.Find(arrow, new Vector2(650, -160), 80f) is not null, "expected a click on the lower barb to hit");
        Expect(new ShapeHitTest(new FakeContext()).Find(arrow, new Vector2(650, 160), 80f) is null,
            "expected the same click to miss the short head of a default line");
    }

    /// <summary>NOAutopilot is held back exactly when the tools take the click, so the two can't both act on it.</summary>
    private static void RightClickIsGamesUnlessMenuOpen()
    {
        Expect(RightClickRule.Decide(menuOpen: false, unitOrdered: false, inProgress: true, onToolMark: true, onDrawing: true) == RightClickAction.Game,
            "expected the menu closed to leave right-click alone");
        Expect(RightClickRule.Decide(menuOpen: true, unitOrdered: true, inProgress: true, onToolMark: true, onDrawing: true) == RightClickAction.Game,
            "expected a unit's move order to win over the tools");
        Expect(!RightClickRule.ToolsTake(menuOpen: false, unitOrdered: false) && !RightClickRule.ToolsTake(menuOpen: true, unitOrdered: true),
            "expected NOAutopilot to keep the click whenever the game or nobody has it");
        Expect(RightClickRule.ToolsTake(menuOpen: true, unitOrdered: false), "expected the tools to take it from NOAutopilot with the menu open");
    }

    private static void RightClickCancelsElseDeletes()
    {
        Expect(RightClickRule.Decide(menuOpen: true, unitOrdered: false, inProgress: true, onToolMark: true, onDrawing: true) == RightClickAction.Cancel,
            "expected a half-drawn shape to be cancelled rather than a drawing under it deleted");
        Expect(RightClickRule.Decide(menuOpen: true, unitOrdered: false, inProgress: false, onToolMark: true, onDrawing: true) == RightClickAction.RemoveMark,
            "expected the tool's own mark to be removed rather than a drawing under it deleted");
        Expect(RightClickRule.Decide(menuOpen: true, unitOrdered: false, inProgress: false, onToolMark: true, onDrawing: false) == RightClickAction.RemoveMark,
            "expected the tool's own mark to be removed");
        Expect(RightClickRule.Decide(menuOpen: true, unitOrdered: false, inProgress: false, onToolMark: false, onDrawing: true) == RightClickAction.Delete,
            "expected a drawing to be deleted");
        Expect(RightClickRule.Decide(menuOpen: true, unitOrdered: false, inProgress: false, onToolMark: false, onDrawing: false) == RightClickAction.Nothing,
            "expected empty map to do nothing");
    }

    private static void TopmostShapeIsHit()
    {
        var lower = Line(0, 0, 1000, 0);
        var upper = Line(0, 0, 1000, 0);
        var found = new ShapeHitTest(new FakeContext()).Find(new[] { lower, upper }, new Vector2(500, 10), 80f);
        Expect(ReferenceEquals(found, upper), "expected the shape drawn last to win a tie");
    }

    private static void EraserTakesNearestInReach()
    {
        var context = new FakeContext();
        var near = Line(0, 0, 1000, 0);
        var far = Line(0, 100, 1000, 100);
        context.Shapes.Add(near);
        context.Shapes.Add(far);
        new EraserTool(context).OnClick(new MapPointer(new Vector2(500, 40), null));
        ExpectShapes(context.Shapes, far);
    }

    private static void EraserMissesBeyondReach()
    {
        var context = new FakeContext();
        var line = Line(0, 0, 1000, 0);
        context.Shapes.Add(line);
        new EraserTool(context).OnClick(new MapPointer(new Vector2(500, 300), null));
        ExpectShapes(context.Shapes, line);
        Expect(!context.Shapes.CanRedo && context.Shapes.Version == 1, "expected a miss to add no undo step");
    }

    private static void ErasedShapeComesBackWithUndo()
    {
        var context = new FakeContext();
        var line = Line(0, 0, 1000, 0);
        context.Shapes.Add(line);
        new EraserTool(context).OnClick(new MapPointer(new Vector2(500, 0), null));
        ExpectShapes(context.Shapes);
        context.Shapes.Undo();
        ExpectShapes(context.Shapes, line);
    }

    private static void EraserHighlightRedrawsOnlyForDifferentShape()
    {
        var context = new FakeContext();
        context.Shapes.Add(Line(0, 0, 1000, 0));
        var eraser = new EraserTool(context);
        Hover(eraser, 100, 10);
        Expect(TakeOverlayInvalid(eraser), "expected hovering a shape to redraw the highlight");
        Hover(eraser, 600, 20);
        Expect(!TakeOverlayInvalid(eraser), "expected moving along the same shape to redraw nothing");
        Hover(eraser, 600, 500);
        Expect(TakeOverlayInvalid(eraser), "expected leaving the shape to clear the highlight");
    }

    private static void RecolorIsOneUndoStepOnItsChannel()
    {
        var context = new FakeContext();
        context.Shapes.DrawingChannel = "a";
        var stroke = new PenStroke(new[] { new Vector2(0, 0), new Vector2(1000, 0) }, White);
        context.Shapes.Add(stroke);
        context.Shapes.DrawingChannel = "b";
        context.Color = Red;
        new RecolorTool(context).OnClick(new MapPointer(new Vector2(500, 40), null));
        Expect(context.Shapes.Shapes[0] is PenStroke pen && pen.Color == Red && pen.Id == stroke.Id && pen.Channel == "a" &&
            ReferenceEquals(pen.Points, stroke.Points), "expected the same stroke in red, on its own channel");
        Expect(context.Shapes.Undo(), "expected an undo step");
        ExpectShapes(context.Shapes, stroke);
    }

    private static void RecolorSkipsSameColor()
    {
        var context = new FakeContext();
        var line = Line(0, 0, 1000, 0);
        context.Shapes.Add(line);
        new RecolorTool(context).OnClick(new MapPointer(new Vector2(500, 40), null));
        ExpectShapes(context.Shapes, line);
        Expect(context.Shapes.Version == 1, "expected no undo step");
    }

    private static void EveryShapeRecolorsWithItsGeometry()
    {
        var unit = new MapPoint(new Vector2(100, 200), 7);
        var fixedPoint = new MapPoint(new Vector2(900, 0));

        var pen = (PenStroke)new PenStroke(new[] { new Vector2(0, 0), new Vector2(10, 10) }, White).WithColor(Red);
        Expect(pen.Color == Red && pen.PointCount == 2 && pen.Points[1] == new Vector2(10, 10), "expected the pen stroke's points");

        var circle = (CircleShape)new CircleShape(unit, 500f, 30f, White).WithColor(Red);
        Expect(circle.Color == Red && circle.Center.UnitId == 7 && circle.Center.Position == unit.Position && circle.Radius == 500f &&
            circle.CenterElevation == 30f, "expected the circle's centre, radius, and elevation");

        var note = (TextNote)new TextNote(unit, 30f, "SAM", White).WithColor(Red);
        Expect(note.Color == Red && note.At.UnitId == 7 && note.Elevation == 30f && note.Text == "SAM", "expected the note's place and text");

        var bearing = (BearingRangeShape)new BearingRangeShape(unit, fixedPoint, 10f, 20f, White).WithColor(Red);
        Expect(bearing.Color == Red && bearing.From.UnitId == 7 && bearing.To.Position == fixedPoint.Position &&
            bearing.FromElevation == 10f && bearing.ToElevation == 20f, "expected the measurement's ends and elevations");

        var route = (WaypointRoute)new WaypointRoute(White, new RouteWaypoint(unit, 0f)).With(new RouteWaypoint(fixedPoint, 15f)).WithColor(Red);
        Expect(route.Color == Red && route.Count == 2 && route[0].Point.UnitId == 7 && route[1].Point.Position == fixedPoint.Position &&
            route[1].Elevation == 15f, "expected the route's waypoints");
    }

    private static void RecolorPreviewFollowsTheColor()
    {
        var context = new FakeContext();
        context.Shapes.Add(Line(0, 0, 1000, 0));
        var recolor = new RecolorTool(context);
        Hover(recolor, 100, 10);
        Expect(TakeOverlayInvalid(recolor), "expected hovering a shape to draw the preview");
        Hover(recolor, 600, 20);
        Expect(!TakeOverlayInvalid(recolor), "expected moving along the same shape to redraw nothing");
        context.Color = Red;
        Hover(recolor, 600, 20);
        Expect(TakeOverlayInvalid(recolor), "expected a new colour to redraw the preview on the same shape");
    }

    /// <summary>The cursor moves, then the frame runs. The eraser and the recolour tool show no 3D labels.</summary>
    private static void Hover(MapTool tool, float x, float y)
    {
        tool.OnPointerMove(new MapPointer(new Vector2(x, y), null));
        tool.OnFrame(null!);
    }

    private static LineShape Line(float x1, float y1, float x2, float y2, int points = 0) =>
        new(new Vector2(x1, y1), new Vector2(x2, y2), points);

    private static void ExpectShapes(ShapeStore store, params MapShape[] expected)
    {
        var same = store.Shapes.Count == expected.Length;
        for (var i = 0; same && i < expected.Length; i++)
        {
            same = ReferenceEquals(store.Shapes[i], expected[i]);
        }

        Expect(same, $"expected {expected.Length} shapes in order, got {store.Shapes.Count}");
    }

    private sealed class LineShape : MapShape
    {
        private readonly Vector2 _from;
        private readonly Vector2 _to;
        private readonly int _points;

        public LineShape(Vector2 from, Vector2 to, int points)
            : base(White)
        {
            _from = from;
            _to = to;
            _points = points;
        }

        public override int PointCount => _points;

        public override void Draw(IMapCanvas canvas) => canvas.Line(_from, _to, Color);

        public override MapShape WithColor(ShapeColor color) => throw new NotSupportedException();
    }

    private sealed class Ring : MapShape
    {
        private readonly Vector2 _center;
        private readonly float _radius;

        public Ring(Vector2 center, float radius)
            : base(White)
        {
            _center = center;
            _radius = radius;
        }

        public override void Draw(IMapCanvas canvas) => canvas.Circle(_center, _radius, Color);

        public override MapShape WithColor(ShapeColor color) => throw new NotSupportedException();
    }

    private sealed class Arrow : MapShape
    {
        private readonly Vector2 _from;
        private readonly Vector2 _to;

        public Arrow(Vector2 from, Vector2 to)
            : base(White)
        {
            _from = from;
            _to = to;
        }

        public override void Draw(IMapCanvas canvas) => canvas.Arrow(_from, _to, Color);

        public override MapShape WithColor(ShapeColor color) => throw new NotSupportedException();
    }

    private sealed class Note : MapShape
    {
        private readonly Vector2 _position;
        private readonly string _text;

        public Note(Vector2 position, string text)
            : base(White)
        {
            _position = position;
            _text = text;
        }

        public override void Draw(IMapCanvas canvas) => canvas.Label(LabelAnchor.Note(_position), _text, Color);

        public override MapShape WithColor(ShapeColor color) => throw new NotSupportedException();
    }

    /// <summary>Every shape's first label placed in one box.</summary>
    private sealed class OnePlacement : ILabelPlacements
    {
        private readonly LabelBox _box;

        public OnePlacement(LabelBox box) => _box = box;

        public bool TryGetBox(MapShape shape, int index, out LabelBox box)
        {
            box = _box;
            return index == 0;
        }

        public bool Shows(MapShape shape) => true;
    }

    private sealed class FakeContext : IMapToolContext
    {
        public ShapeStore Shapes { get; } = new();
        public ShapeColor Color { get; set; } = White;
        public float LineWidth { get; set; } = 1.5f;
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
