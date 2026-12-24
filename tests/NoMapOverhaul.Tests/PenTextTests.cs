using System.Numerics;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.MapTools.Eraser;
using NoMapOverhaul.MapTools.Pen;
using NoMapOverhaul.MapTools.Text;
using NoMapOverhaul.Tracking;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>
/// The pen and text tools. Positions are meters, X east and Y north. The fake map has 10 m per icon unit, so the pen
/// keeps points 30 m apart and simplifies within 7.5 m, and the ground is 120 m above sea level everywhere.
/// </summary>
internal static class PenTextTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("simplifying drops straight runs and keeps corners", SimplifyingKeepsCorners),
        ("simplifying keeps wiggles past the tolerance", SimplifyingKeepsWiggles),
        ("the pen drops points closer than the gap", PenDropsClosePoints),
        ("a pen click leaves a dot", PenClickLeavesDot),
        ("Shift drag keeps the start and the cursor even with a two point budget", ShiftDragKeepsEndpoints),
        ("Shift during a drag keeps the freehand prefix and release resumes freehand", ShiftDuringDrag),
        ("releasing Shift with the pointer still finishes the current segment", ShiftReleaseKeepsCorner),
        ("Shift click extends the same stroke and can be undone or erased", ShiftClickExtendsStroke),
        ("Shift click does not extend an erased stroke or one on another channel", ShiftClickNeedsCurrentStroke),
        ("map drift under a still pointer does not turn a Shift click into a drag", ShiftClickWithMapDrift),
        ("Shift click can extend a stroke at the drawing limit after cancelling a drag", ShiftClickAfterCancelAtCap),
        ("a drag can finish after Undo frees a shape slot", PenDragSurvivesRedoAtCap),
        ("a pen stroke stops at the point cap and says so", PenStopsAtPointCap),
        ("a straight stroke past the budget simplifies and keeps going", StraightStrokeKeepsGoing),
        ("a spent point budget refuses the next stroke", SpentBudgetRefusesStroke),
        ("a pen stroke undoes and erases", PenStrokeUndoesAndErases),
        ("switching tools drops a half-drawn stroke", SwitchingToolsDropsStroke),
        ("the pen redraws only for a kept point", PenRedrawsOnlyForKeptPoint),
        ("typed text is placed on enter", TypedTextPlacedOnEnter),
        ("escape drops the text", EscapeDropsText),
        ("backspace deletes and the length is capped", BackspaceAndLengthCap),
        ("text preserves whole Unicode pairs at the limit and through backspace", UnicodePairs),
        ("blank or invisible text places nothing", BlankTextPlacesNothing),
        ("notes reject Unicode line and paragraph separators", NoteSeparatorsRejected),
        ("notes reject bidirectional embeddings and overrides", NoteBidiEmbeddingsRejected),
        ("notes reject bidirectional isolates", NoteBidiIsolatesRejected),
        ("notes accept ordinary text and joined emoji", NoteVisibleTextAccepted),
        ("typed notes discard separators and bidi controls before preview", UnsafeNoteInputDiscarded),
        ("note glyph filtering preserves supported Unicode scalars", SupportedNoteGlyphsPreserved),
        ("note glyph filtering uses one fixed replacement per missing scalar", MissingNoteGlyphsReplaced),
        ("note glyph filtering replaces unpaired surrogates", UnpairedNoteSurrogatesReplaced),
        ("note glyph filtering requires the fixed replacement glyph", MissingNoteReplacementHidesText),
        ("clicking elsewhere places the note and starts the next", ClickElsewherePlacesNote),
        ("a note labels the 3D view at ground height", NoteLabelsThreeDView),
        ("a text note undoes and erases", TextNoteUndoesAndErases),
        ("a held stroke and typed text are in progress until dropped", StrokeAndTextAreInProgress),
        ("a click on a unit puts the note on it, and one on the map where it lands", NoteAnchorsToClickedUnit),
        ("a note on a unit follows it, says lost while stale, and resumes when spotted", NoteOnUnitFollowsIt),
        ("a note on a destroyed unit goes, and undo and redo can't bring it back", NoteGoesWithDestroyedUnit),
        ("clear then undo doesn't bring back a note on a destroyed unit", ClearAndUndoSkipDestroyedUnitNote),
        ("a note typed on a unit destroyed meanwhile saves nothing, and one on a unit gone stale is kept", NoteTypedOnDestroyedUnitSavesNothing),
        ("the eraser takes a note on a unit", EraserTakesUnitNote),
        ("the size buttons save the size, and notes draw and recolour at it", NoteSizes),
        ("note sizes scale the text size", NoteSizeScales),
    };

    /// <summary>A unit 3000 m up, over (1000, 2000).</summary>
    private static readonly Vector3 Bomber = new(1000, 3000, 2000);

    private static readonly ShapeColor Yellow = new(255, 221, 51);

    private static void SimplifyingKeepsCorners()
    {
        var points = new List<Vector2>();
        for (var x = 0; x <= 100; x += 10)
        {
            points.Add(new Vector2(x, 0));
        }

        for (var y = 10; y <= 100; y += 10)
        {
            points.Add(new Vector2(100, y));
        }

        StrokeSimplifier.Simplify(points, 1f);
        ExpectPoints(points, new Vector2(0, 0), new Vector2(100, 0), new Vector2(100, 100));
    }

    private static void SimplifyingKeepsWiggles()
    {
        var points = new List<Vector2> { new(0, 0), new(10, 5), new(20, 0), new(30, 0.5f), new(40, 0) };
        StrokeSimplifier.Simplify(points, 1f);
        ExpectPoints(points, new Vector2(0, 0), new Vector2(10, 5), new Vector2(20, 0), new Vector2(40, 0));
    }

    /// <summary>A straight drag in 10 m steps: every third point survives the drag, and only the ends the release.</summary>
    private static void PenDropsClosePoints()
    {
        var context = new FakeContext();
        var pen = new PenTool(context);
        pen.OnPointerDown(At(0, 0));
        for (var x = 10; x <= 180; x += 10)
        {
            pen.OnPointerDrag(At(x, 0));
        }

        var canvas = new RecordingCanvas();
        pen.DrawOverlay(canvas);
        Expect(canvas.PolylinePoints == 7, $"expected 7 points while drawing, got {canvas.PolylinePoints}");
        pen.OnPointerUp(At(180, 0));
        var stroke = OnlyStroke(context);
        ExpectPoints(stroke.Points, new Vector2(0, 0), new Vector2(180, 0));
        Expect(stroke.Color == Yellow, "expected the stroke in the picked colour");
    }

    private static void PenClickLeavesDot()
    {
        var context = new FakeContext();
        var pen = new PenTool(context);
        pen.OnPointerDown(At(500, 500));
        pen.OnPointerUp(At(500, 500));
        ExpectPoints(OnlyStroke(context).Points, new Vector2(500, 500));
    }

    private static void ShiftDragKeepsEndpoints()
    {
        var context = new FakeContext();
        context.Shapes.MaxPoints = 2;
        var pen = new PenTool(context, () => true);
        pen.OnPointerDown(At(0, 0));
        pen.OnPointerDrag(At(100, 100));
        pen.OnPointerDrag(At(200, -100));
        var canvas = new RecordingCanvas();
        pen.DrawOverlay(canvas);
        Expect(canvas.PolylinePoints == 2, "expected only the start and the live endpoint");
        pen.OnPointerUp(At(300, 0));
        ExpectPoints(OnlyStroke(context).Points, new Vector2(0, 0), new Vector2(300, 0));
        Expect(!pen.Warning, "expected the straight drag to fit");
    }

    private static void ShiftDuringDrag()
    {
        var context = new FakeContext();
        var shift = false;
        var pen = new PenTool(context, () => shift);
        pen.OnPointerDown(At(0, 0));
        pen.OnPointerDrag(At(0, 100));
        shift = true;
        pen.OnPointerDrag(At(50, 150));
        pen.OnPointerDrag(At(100, 100));
        shift = false;
        pen.OnPointerDrag(At(100, 200));
        pen.OnPointerUp(At(200, 200));
        ExpectPoints(OnlyStroke(context).Points, new Vector2(0, 0), new Vector2(0, 100),
            new Vector2(100, 100), new Vector2(100, 200), new Vector2(200, 200));
    }

    private static void ShiftClickExtendsStroke()
    {
        var context = new FakeContext();
        context.Shapes.DrawingChannel = "test";
        var shift = false;
        var pen = new PenTool(context, () => shift);
        pen.OnPointerDown(At(0, 0));
        pen.OnPointerUp(At(100, 100));
        var original = OnlyStroke(context);

        shift = true;
        pen.OnPointerDown(At(200, 100));
        pen.OnPointerUp(At(200, 100));
        var extended = OnlyStroke(context);
        ExpectPoints(extended.Points, new Vector2(0, 0), new Vector2(100, 100), new Vector2(200, 100));
        Expect(extended.Id == original.Id && extended.Channel == original.Channel && extended.Color == original.Color,
            "expected the extension to keep the original stroke's identity, channel, and colour");
        Expect(context.Shapes.Undo() && context.Shapes.Contains(original), "expected undo to remove only the extension");
        Expect(context.Shapes.Redo() && context.Shapes.Contains(extended), "expected redo to restore the extension");
        Expect(context.Shapes.Undo(), "expected to undo the first extension");
        pen.OnPointerDown(At(100, 200));
        pen.OnPointerUp(At(100, 200));
        var revised = OnlyStroke(context);
        Expect(revised.Id == original.Id, "expected to retarget the restored stroke rather than add a dot");
        ExpectPoints(revised.Points, new Vector2(0, 0), new Vector2(100, 100), new Vector2(100, 200));
        new EraserTool(context).OnClick(At(100, 150));
        Expect(context.Shapes.Shapes.Count == 0, "expected erasing the extension to take the whole stroke");
    }

    private static void ShiftReleaseKeepsCorner()
    {
        var context = new FakeContext();
        var shift = true;
        var pen = new PenTool(context, () => shift);
        pen.OnPointerDown(At(0, 0));
        pen.OnPointerDrag(At(100, 100));
        shift = false;
        pen.ObserveModifier();
        shift = true;
        pen.OnPointerDrag(At(200, 0));
        pen.OnPointerUp(At(200, 0));
        ExpectPoints(OnlyStroke(context).Points, new Vector2(0, 0), new Vector2(100, 100), new Vector2(200, 0));
    }

    private static void ShiftClickWithMapDrift()
    {
        var context = new FakeContext();
        var shift = false;
        var screen = Vector2.Zero;
        var pen = new PenTool(context, () => shift, () => screen);
        pen.OnPointerDown(At(0, 0));
        pen.OnPointerUp(At(100, 100));
        var original = OnlyStroke(context);
        shift = true;
        pen.OnPointerDown(At(200, 100));
        pen.OnPointerDrag(At(220, 100));
        pen.OnPointerUp(At(240, 100));
        var extended = OnlyStroke(context);
        Expect(extended.Id == original.Id, "expected stationary screen pointer to extend the original stroke");
        ExpectPoints(extended.Points, new Vector2(0, 0), new Vector2(100, 100), new Vector2(240, 100));

        pen.OnPointerDown(At(300, 100));
        screen.X += PenTool.MinPointGap - 1;
        pen.OnPointerUp(At(302, 100));
        ExpectPoints(OnlyStroke(context).Points, new Vector2(0, 0), new Vector2(100, 100),
            new Vector2(240, 100), new Vector2(302, 100));
    }

    private static void ShiftClickAfterCancelAtCap()
    {
        var context = new FakeContext();
        var shift = false;
        var pen = new PenTool(context, () => shift);
        pen.OnPointerDown(At(0, 0));
        pen.OnPointerUp(At(100, 100));
        pen.OnPointerDown(At(400, 400));
        pen.OnPointerDrag(At(500, 500));
        pen.OnDeactivate();
        context.Shapes.MaxShapes = 1;
        shift = true;
        pen.OnPointerDown(At(400, 400));
        pen.OnPointerDrag(At(500, 500));
        var canvas = new RecordingCanvas();
        pen.DrawOverlay(canvas);
        Expect(pen.InProgress && canvas.PolylinePoints == 0, "expected the capped drag to stay cancellable without a preview");
        pen.OnPointerUp(At(500, 500));
        pen.OnPointerDown(At(200, 100));
        pen.OnPointerUp(At(200, 100));
        ExpectPoints(OnlyStroke(context).Points, new Vector2(0, 0), new Vector2(100, 100), new Vector2(200, 100));
    }

    private static void PenDragSurvivesRedoAtCap()
    {
        var context = new FakeContext();
        context.Shapes.MaxShapes = 2;
        var pen = new PenTool(context);
        pen.OnPointerDown(At(0, 0));
        pen.OnPointerUp(At(100, 100));
        pen.OnPointerDown(At(400, 400));
        pen.OnPointerUp(At(500, 500));
        Expect(context.Shapes.Undo(), "expected an open shape slot");

        pen.OnPointerDown(At(200, 100));
        Expect(context.Shapes.Redo() && context.Shapes.IsFull, "expected Redo to fill the last shape slot");
        pen.OnPointerDrag(At(300, 200));
        Expect(context.Shapes.Undo(), "expected Undo to reopen the shape slot");
        pen.OnPointerUp(At(400, 100));
        Expect(context.Shapes.IsFull, "expected the completed stroke to fill the reopened slot");
        ExpectPoints(((PenStroke)context.Shapes.Shapes[1]).Points, new Vector2(200, 100),
            new Vector2(300, 200), new Vector2(400, 100));
    }

    private static void ShiftClickNeedsCurrentStroke()
    {
        var context = new FakeContext();
        var pen = new PenTool(context, () => true);
        context.Shapes.DrawingChannel = "first";
        pen.OnPointerDown(At(0, 0));
        pen.OnPointerUp(At(100, 100));
        var original = OnlyStroke(context);

        context.Shapes.DrawingChannel = "second";
        pen.OnPointerDown(At(200, 100));
        pen.OnPointerUp(At(200, 100));
        Expect(context.Shapes.Shapes.Count == 2 && context.Shapes.Contains(original),
            "expected a stroke on a different channel not to be extended");
        var dot = (PenStroke)context.Shapes.Shapes[1];
        ExpectPoints(dot.Points, new Vector2(200, 100));
        context.Shapes.Remove(dot);

        pen.OnPointerDown(At(400, 100));
        pen.OnPointerUp(At(400, 100));
        Expect(context.Shapes.Shapes.Count == 2, "expected a new dot after the previous stroke was erased");
        ExpectPoints(((PenStroke)context.Shapes.Shapes[1]).Points, new Vector2(400, 100));
    }

    private static void PenStopsAtPointCap()
    {
        var context = new FakeContext();
        context.Shapes.MaxPoints = 5;
        var pen = new PenTool(context);
        DrawZigzag(pen, 0);
        Expect(OnlyStroke(context).PointCount == 5, $"expected the stroke cut at 5 points, got {OnlyStroke(context).PointCount}");
        Expect(pen.Status.Contains("limit"), $"expected a limit message, got '{pen.Status}'");
        context.Shapes.Undo();
        Expect(!pen.Status.Contains("limit"), $"expected the limit message gone after an undo, got '{pen.Status}'");
    }

    private static void StraightStrokeKeepsGoing()
    {
        var context = new FakeContext();
        context.Shapes.MaxPoints = 16;
        var pen = new PenTool(context);
        pen.OnPointerDown(At(0, 0));
        for (var x = 30; x <= 3000; x += 30)
        {
            pen.OnPointerDrag(At(x, 0));
        }

        pen.OnPointerUp(At(3000, 0));
        ExpectPoints(OnlyStroke(context).Points, new Vector2(0, 0), new Vector2(3000, 0));
        Expect(!pen.Status.Contains("limit"), $"expected no limit message, got '{pen.Status}'");
    }

    private static void SpentBudgetRefusesStroke()
    {
        var context = new FakeContext();
        context.Shapes.MaxPoints = 11;
        var pen = new PenTool(context);
        DrawZigzag(pen, 0);
        Expect(OnlyStroke(context).PointCount == 11 && !pen.Status.Contains("limit"), "expected the first stroke to fit exactly");
        DrawZigzag(pen, 1000);
        Expect(context.Shapes.Shapes.Count == 1, $"expected the second stroke refused, got {context.Shapes.Shapes.Count} strokes");
        Expect(pen.Status.Contains("limit"), $"expected a limit message, got '{pen.Status}'");
        context.Shapes.Undo();
        DrawZigzag(pen, 1000);
        Expect(context.Shapes.Shapes.Count == 1 && !pen.Status.Contains("limit"), "expected room again after an undo");
    }

    private static void PenStrokeUndoesAndErases()
    {
        var context = new FakeContext();
        var pen = new PenTool(context);
        DrawZigzag(pen, 0);
        var stroke = OnlyStroke(context);
        Expect(context.Shapes.Undo() && context.Shapes.Shapes.Count == 0, "expected undo to take the stroke");
        Expect(context.Shapes.Redo() && context.Shapes.Contains(stroke), "expected redo to bring it back");
        new EraserTool(context).OnClick(At(30, 45));
        Expect(context.Shapes.Shapes.Count == 0, "expected the eraser to take the stroke");
    }

    private static void SwitchingToolsDropsStroke()
    {
        var context = new FakeContext();
        var pen = new PenTool(context);
        pen.OnPointerDown(At(0, 0));
        pen.OnPointerDrag(At(100, 0));
        var canvas = new RecordingCanvas();
        pen.DrawOverlay(canvas);
        Expect(canvas.PolylinePoints == 2, $"expected the half-drawn stroke in the overlay, got {canvas.PolylinePoints} points");
        pen.OnDeactivate();
        pen.OnPointerUp(At(200, 0));
        canvas = new RecordingCanvas();
        pen.DrawOverlay(canvas);
        Expect(context.Shapes.Shapes.Count == 0 && canvas.PolylinePoints == 0, "expected nothing kept or drawn");
    }

    private static void TypedTextPlacedOnEnter()
    {
        var context = new FakeContext();
        var text = NewTextTool(context);
        Expect(!text.CapturesKeyboard, "expected the keyboard free before a click");
        text.OnClick(At(500, 700));
        Expect(text.CapturesKeyboard, "expected the keyboard taken while typing");
        Type(text, "CAP 1\n");
        Expect(!text.CapturesKeyboard, "expected the keyboard back after Enter");
        var note = OnlyNote(context);
        ExpectText(note.Text, "CAP 1");
        Expect(note.At.Position == new Vector2(500, 700) && note.Color == Yellow, "expected the note at the click in the picked colour");
    }

    private static void EscapeDropsText()
    {
        var context = new FakeContext();
        var text = NewTextTool(context);
        text.OnClick(At(0, 0));
        Type(text, "SAM\u001b");
        Expect(!text.CapturesKeyboard && context.Shapes.Shapes.Count == 0, "expected nothing placed after Escape");
        var canvas = new RecordingCanvas();
        text.DrawOverlay(canvas);
        Expect(canvas.Label is null, "expected no preview after Escape");
    }

    private static void BackspaceAndLengthCap()
    {
        var context = new FakeContext();
        var text = NewTextTool(context);
        text.OnClick(At(0, 0));
        Type(text, "AB\bC\t");
        var canvas = new RecordingCanvas();
        text.DrawOverlay(canvas);
        ExpectText(canvas.Label ?? "none", "AC_");
        Type(text, new string('X', TextTool.MaxLength) + "\n");
        Expect(OnlyNote(context).Text.Length == TextTool.MaxLength, $"expected the note cut at {TextTool.MaxLength} characters");
    }

    private static void UnicodePairs()
    {
        var cases = new (string Input, string Expected)[]
        {
            (new string('a', 62) + "\ud83d\ude80x", new string('a', 62) + "\ud83d\ude80"),
            (new string('a', 63) + "\ud83d\ude80x", new string('a', 63) + "x"),
            ("A\ud83d\ude80\bB", "AB"),
            ("A\ud83d\ude80\b\bC", "C"),
            ("A\ud83d", "A"),
            ("A\ude80B", "AB"),
            ("A\ud83dB", "AB"),
            ("A\ud83d\ud83d\ude80", "A\ud83d\ude80"),
            ("A\ud83d\bB", "AB"),
        };
        foreach (var (input, expected) in cases)
        {
            var context = new FakeContext();
            var tool = NewTextTool(context);
            tool.OnClick(At(0, 0));
            Type(tool, input + "\n");
            var actual = OnlyNote(context).Text;
            ExpectText(actual, expected);
            Expect(actual.Length <= 64, "note exceeds the UTF-16 limit");
            _ = new System.Text.UTF8Encoding(false, true).GetBytes(actual);
        }

        var clicked = new FakeContext();
        var text = NewTextTool(clicked);
        text.OnClick(At(0, 0));
        Type(text, "A\ud83d");
        text.OnClick(At(100, 100));
        ExpectText(OnlyNote(clicked).Text, "A");
        Type(text, "\ude80B\n");
        ExpectText(((TextNote)clicked.Shapes.Shapes[1]).Text, "B");
    }

    private static void BlankTextPlacesNothing()
    {
        var context = new FakeContext();
        var text = NewTextTool(context);
        text.OnClick(At(0, 0));
        Type(text, "   \n");
        Expect(context.Shapes.Shapes.Count == 0 && !context.Shapes.CanUndo, "expected no note and no undo step");
        text.OnClick(At(0, 0));
        Type(text, "­ ​\n"); // a soft hyphen and a zero-width space: nothing visible, and unshareable
        Expect(context.Shapes.Shapes.Count == 0, "expected no note of invisible characters");
    }

    private static void NoteSeparatorsRejected()
    {
        foreach (var separator in new[] { '\u2028', '\u2029' })
        {
            Expect(!TextTool.IsPlaceable(new string(separator, 63) + "X"), "separators must not displace a note from its anchor");
        }
    }

    private static void NoteBidiEmbeddingsRejected() => NoteBidiRejected('\u202a', '\u202e');

    private static void NoteBidiIsolatesRejected() => NoteBidiRejected('\u2066', '\u2069');

    private static void NoteBidiRejected(char first, char last)
    {
        for (var control = first; control <= last; control++)
        {
            Expect(!TextTool.IsPlaceable("A" + control + "B"), $"U+{(int)control:X4} must not reorder note text");
        }
    }

    private static void NoteVisibleTextAccepted()
    {
        Expect(TextTool.IsPlaceable("Hold at runway 09"), "ordinary text must remain placeable");
        Expect(TextTool.IsPlaceable("\U0001f469\u200d\U0001f680"), "joined emoji must remain placeable");
        Expect(TextTool.IsPlaceable("A\u200c\u200d\u00adB"), "other format characters must remain accepted with visible text");
    }

    private static void UnsafeNoteInputDiscarded()
    {
        var context = new FakeContext();
        var tool = NewTextTool(context);
        tool.OnClick(At(0, 0));
        Type(tool, "A\u2028\u2029\u202a\u202b\u202c\u202d\u202e\u2066\u2067\u2068\u2069B");
        var preview = new RecordingCanvas();
        tool.DrawOverlay(preview);
        ExpectText(preview.Label!, "AB_");
        Type(tool, "\n");
        ExpectText(OnlyNote(context).Text, "AB");
    }

    private static void SupportedNoteGlyphsPreserved()
    {
        const string note = "A\U0001f469\u200d\U0001f680\n lost";
        var seen = new HashSet<uint>();
        var result = TextTool.ReplaceUnsupportedCharacters(note, character => { seen.Add(character); return true; });
        Expect(ReferenceEquals(note, result), "supported text should be returned unchanged");
        Expect(seen.Contains(0x1f469) && seen.Contains(0x1f680) && seen.Contains(0x200d), "membership must receive full Unicode scalars");
        Expect(!seen.Any(character => character >= 0xd800 && character <= 0xdfff), "membership must never receive a surrogate half");
    }

    private static void MissingNoteGlyphsReplaced()
    {
        var result = TextTool.ReplaceUnsupportedCharacters("A\u4e00\U0001f680\U0001f680B", character => character < 128);
        ExpectText(result, "A???B");
        ExpectText(TextTool.ReplaceUnsupportedCharacters(new string('\u4e00', 64), character => character < 128), new string('?', 64));
    }

    private static void UnpairedNoteSurrogatesReplaced() =>
        ExpectText(TextTool.ReplaceUnsupportedCharacters("A\ud800B\udc00", _ => true), "A?B?");

    private static void MissingNoteReplacementHidesText() =>
        ExpectText(TextTool.ReplaceUnsupportedCharacters("A\u4e00B", character => character == 'A' || character == 'B'), string.Empty);

    private static void ClickElsewherePlacesNote()
    {
        var context = new FakeContext();
        var text = NewTextTool(context);
        text.OnClick(At(0, 0));
        Type(text, "BULLSEYE");
        text.OnClick(At(5000, 0));
        ExpectText(OnlyNote(context).Text, "BULLSEYE");
        Expect(text.CapturesKeyboard, "expected typing to go on at the new point");
        Type(text, "\n");
        Expect(context.Shapes.Shapes.Count == 1, "expected nothing typed at the new point to place nothing");
    }

    private static void NoteLabelsThreeDView()
    {
        var context = new FakeContext();
        var text = NewTextTool(context);
        text.OnClick(At(500, 700));
        Type(text, "FARP\n");
        var labels = new RecordingLabels();
        text.OnFrame(labels);
        Expect(labels.Count == 1 && labels.Text == "FARP" && labels.Position == new Vector3(500, 120, 700),
            $"expected one 'FARP' label at the ground, got {labels.Count} at {labels.Position}");
        context.Shapes.Undo();
        labels = new RecordingLabels();
        text.OnFrame(labels);
        Expect(labels.Count == 0, "expected no label once the note is undone");
    }

    private static void TextNoteUndoesAndErases()
    {
        var context = new FakeContext();
        var text = NewTextTool(context);
        text.OnClick(At(5000, 0));
        Type(text, "ABCD\n");
        var note = OnlyNote(context);
        Expect(context.Shapes.Undo() && context.Shapes.Shapes.Count == 0, "expected undo to take the note");
        Expect(context.Shapes.Redo() && context.Shapes.Contains(note), "expected redo to bring it back");
        new EraserTool(context).OnClick(At(5100, 30));
        Expect(context.Shapes.Shapes.Count == 0, "expected the eraser to take the note");
    }

    private static void PenRedrawsOnlyForKeptPoint()
    {
        var pen = new PenTool(new FakeContext());
        pen.OnPointerDown(At(0, 0));
        Expect(TakeOverlayInvalid(pen), "expected a new stroke to redraw");
        pen.OnPointerDrag(At(10, 0));
        Expect(!TakeOverlayInvalid(pen), "expected a dropped point to redraw nothing");
        pen.OnPointerDrag(At(40, 0));
        Expect(TakeOverlayInvalid(pen), "expected a kept point to redraw");
        pen.OnPointerUp(At(40, 0));
        Expect(TakeOverlayInvalid(pen), "expected the finished stroke's preview to clear");
    }

    /// <summary>Up and down 50 m every 30 m for 300 m: 11 points that all survive thinning and simplifying.</summary>
    /// <summary>What a right-click cancels: the host drops it through OnDeactivate.</summary>
    private static void StrokeAndTextAreInProgress()
    {
        var context = new FakeContext();
        var pen = new PenTool(context);
        pen.OnPointerDown(At(0, 0));
        Expect(pen.InProgress, "expected a held stroke to be in progress");
        pen.OnDeactivate();
        Expect(!pen.InProgress, "expected a dropped stroke to be gone");

        var text = NewTextTool(context);
        text.OnClick(At(0, 0));
        Expect(text.InProgress, "expected typing to be in progress");
        text.OnDeactivate();
        Expect(!text.InProgress && !text.CapturesKeyboard, "expected dropped text to give the keyboard back");
    }

    private static void NoteAnchorsToClickedUnit()
    {
        var context = new FakeContext();
        context.Positions[7] = Bomber;
        var text = NewTextTool(context);
        text.OnClick(OnUnit(context, 7));
        var preview = new RecordingCanvas(context);
        text.DrawOverlay(preview);
        Expect(preview.Anchor is { Kind: LabelKind.UnitNote }, "expected the preview beside the unit");
        Type(text, "BOMBERS\n");
        Expect(OnlyNote(context).At.UnitId == 7, "expected the note on unit 7");

        text.OnClick(At(500, 700));
        Type(text, "IP\n");
        var note = (TextNote)context.Shapes.Shapes[1];
        Expect(!note.At.IsAnchored && note.At.Position == new Vector2(500, 700) && note.Elevation == 120f, "expected a fixed note on the ground at the click");
        var canvas = new RecordingCanvas(context);
        note.Draw(canvas);
        Expect(canvas.Anchor is { Kind: LabelKind.Note } anchor && anchor.Point == new Vector2(500, 700), "expected the fixed note centred on its point");
    }

    private static void NoteOnUnitFollowsIt()
    {
        var context = new FakeContext();
        context.Positions[7] = Bomber;
        var text = NewTextTool(context);
        text.OnClick(OnUnit(context, 7));
        Type(text, "BOMBERS\n");
        ExpectNoteAt(context, text, new Vector2(1000, 2000), Bomber, "BOMBERS");

        context.Positions[7] = new Vector3(1500, 3200, 2000);
        ExpectNoteAt(context, text, new Vector2(1500, 2000), new Vector3(1500, 3200, 2000), "BOMBERS");

        context.States[7] = TrackState.Stale;
        ExpectNoteAt(context, text, new Vector2(1500, 2000), new Vector3(1500, 3200, 2000), "BOMBERS\nlost");

        context.States.Remove(7);
        context.Positions[7] = new Vector3(4000, 5000, 0);
        ExpectNoteAt(context, text, new Vector2(4000, 0), new Vector3(4000, 5000, 0), "BOMBERS");
    }

    /// <summary>The destroyed unit's note goes as if it had never been placed, and the step that added it with it.</summary>
    private static void NoteGoesWithDestroyedUnit()
    {
        var context = TwoNotes(out var text);
        UnitDeath.ForgetDrawings(context.Shapes, null, 7);
        var labels = new RecordingLabels();
        text.OnFrame(labels);
        Expect(labels.Count == 1 && labels.Text == "IP", $"expected only the fixed note's 3D label, got {labels.Count}");
        ExpectText(OnlyNote(context).Text, "IP");
        Expect(context.Shapes.Undo() && context.Shapes.Shapes.Count == 0 && !context.Shapes.CanUndo, "expected one undo to take the fixed note, and no more");
        Expect(context.Shapes.Redo() && !context.Shapes.CanRedo, "expected one redo to bring back the fixed note, and no more");
        ExpectText(OnlyNote(context).Text, "IP");
    }

    /// <summary>The unit goes before the Clear, then after it, while its note is only in the undo history.</summary>
    private static void ClearAndUndoSkipDestroyedUnitNote()
    {
        var context = TwoNotes(out _);
        UnitDeath.ForgetDrawings(context.Shapes, null, 7);
        context.Shapes.Clear();
        Expect(context.Shapes.Undo(), "expected Clear to undo");
        ExpectText(OnlyNote(context).Text, "IP");

        context = TwoNotes(out _);
        context.Shapes.Clear();
        UnitDeath.ForgetDrawings(context.Shapes, null, 7);
        Expect(context.Shapes.Undo(), "expected Clear to undo");
        ExpectText(OnlyNote(context).Text, "IP");
        Expect(context.Shapes.Redo() && context.Shapes.Shapes.Count == 0, "expected redo to clear again");
    }

    /// <summary>The kill leaves the keyboard with the note, so the rest of the text doesn't fly the plane.</summary>
    private static void NoteTypedOnDestroyedUnitSavesNothing()
    {
        var context = new FakeContext();
        context.Positions[7] = Bomber;
        var killed = new HashSet<uint>();
        var text = NewTextTool(context, killed.Contains);
        text.OnClick(OnUnit(context, 7));
        Type(text, "BOM");
        context.States[7] = TrackState.Stale;
        Type(text, "BERS\n");
        ExpectText(OnlyNote(context).Text, "BOMBERS");
        context.Shapes.Reset();

        text.OnClick(OnUnit(context, 7));
        Type(text, "BOM");
        killed.Add(7);
        Type(text, "BERS");
        Expect(text.CapturesKeyboard, "expected the kill to leave the note open");
        Type(text, "\n");
        Expect(!text.CapturesKeyboard && context.Shapes.Shapes.Count == 0 && !context.Shapes.CanUndo, "expected Enter to save nothing");
    }

    private static void EraserTakesUnitNote()
    {
        var context = new FakeContext();
        context.Positions[7] = Bomber;
        var text = NewTextTool(context);
        text.OnClick(OnUnit(context, 7));
        Type(text, "BOMBERS\n");
        new EraserTool(context).OnClick(At(1300, 2000));
        Expect(context.Shapes.Shapes.Count == 0, "expected the eraser to take the note beside the unit");
    }

    /// <summary>A fixed note "IP", then "BOMBERS" on unit 7.</summary>
    private static FakeContext TwoNotes(out TextTool text)
    {
        var context = new FakeContext();
        context.Positions[7] = Bomber;
        text = NewTextTool(context);
        text.OnClick(At(0, 0));
        Type(text, "IP\n");
        text.OnClick(OnUnit(context, 7));
        Type(text, "BOMBERS\n");
        return context;
    }

    /// <summary>The only note's map label beside the unit at <paramref name="unit"/>, and its 3D label at <paramref name="world"/>.</summary>
    private static void ExpectNoteAt(FakeContext context, TextTool text, Vector2 unit, Vector3 world, string expected)
    {
        var canvas = new RecordingCanvas(context);
        OnlyNote(context).Draw(canvas);
        Expect(canvas.Anchor is { Kind: LabelKind.UnitNote } anchor && anchor.Point == unit, $"expected the label beside the unit at {unit}, got {canvas.Anchor?.Point}");
        ExpectText(canvas.Label ?? "none", expected);
        var labels = new RecordingLabels();
        text.OnFrame(labels);
        Expect(labels.Count == 1 && labels.Position == world, $"expected the 3D label at {world}, got {labels.Position}");
        ExpectText(labels.Text ?? "none", expected);
    }

    private static void DrawZigzag(PenTool pen, float y)
    {
        pen.OnPointerDown(At(0, y));
        for (var x = 30; x <= 300; x += 30)
        {
            pen.OnPointerDrag(At(x, y + (x % 60 == 30 ? 50 : 0)));
        }

        pen.OnPointerUp(At(300, y));
    }

    private static void Type(TextTool tool, string keys)
    {
        foreach (var key in keys)
        {
            tool.OnTextInput(key);
        }
    }

    private static MapPointer At(float x, float y) => new(new Vector2(x, y), null);

    private static MapPointer OnUnit(FakeContext context, uint id)
    {
        var at = new Vector2(context.Positions[id].X, context.Positions[id].Z);
        return new MapPointer(at, new MapPoint(at, id));
    }

    private static PenStroke OnlyStroke(FakeContext context)
    {
        Expect(context.Shapes.Shapes.Count == 1 && context.Shapes.Shapes[0] is PenStroke, $"expected one stroke, got {context.Shapes.Shapes.Count} shapes");
        return (PenStroke)context.Shapes.Shapes[0];
    }

    private static TextTool NewTextTool(IMapToolContext context, Func<uint, bool>? isKilledUnit = null) =>
        new(context, () => NoteSize.M, _ => { }, isKilledUnit ?? (_ => false));

    private static void NoteSizes()
    {
        var context = new FakeContext();
        var saved = NoteSize.M;
        var text = new TextTool(context, () => saved, size => saved = size, _ => false);
        Expect(text.Options.SequenceEqual(new[] { "S", "M", "L", "XL" }) && text.PickedOption == 1, "expected S to XL with M picked");

        text.OnClick(At(100, 100));
        text.OnOption(3);
        Expect(saved == NoteSize.XL && text.PickedOption == 3, "expected XL saved and picked");
        var preview = new RecordingCanvas(context);
        text.DrawOverlay(preview);
        Expect(preview.TextScale == 2f, $"expected the preview at XL, got {preview.TextScale}");
        Type(text, "SAM\n");
        var note = OnlyNote(context);
        var canvas = new RecordingCanvas(context);
        note.WithColor(new ShapeColor(255, 64, 64)).Draw(canvas);
        Expect(note.Size == NoteSize.XL && canvas.TextScale == 2f, "expected the note and its recoloured copy at XL");
    }

    private static void NoteSizeScales()
    {
        var scales = new[] { NoteSize.S, NoteSize.M, NoteSize.L, NoteSize.XL }.Select(TextNote.TextScale);
        Expect(scales.SequenceEqual(new[] { 0.8f, 1f, 1.4f, 2f }), $"expected 0.8, 1, 1.4 and 2, got {string.Join(", ", scales)}");
    }

    private static TextNote OnlyNote(FakeContext context)
    {
        Expect(context.Shapes.Shapes.Count == 1 && context.Shapes.Shapes[0] is TextNote, $"expected one note, got {context.Shapes.Shapes.Count} shapes");
        return (TextNote)context.Shapes.Shapes[0];
    }

    private static void ExpectPoints(IReadOnlyList<Vector2> actual, params Vector2[] expected) =>
        Expect(actual.SequenceEqual(expected), $"expected [{string.Join(", ", expected)}], got [{string.Join(", ", actual)}]");

    /// <summary>
    /// Units sit at the global positions their side reports (X east, Y altitude, Z north), live unless
    /// <see cref="States"/> says otherwise. Resolved through <see cref="KnownPositions"/>,
    /// as the game side does.
    /// </summary>
    private sealed class FakeContext : IMapToolContext
    {
        private readonly KnownPositions _known = new();

        public Dictionary<uint, Vector3> Positions { get; } = new();
        public Dictionary<uint, TrackState> States { get; } = new();
        public ShapeStore Shapes { get; } = new();
        public ShapeColor Color => Yellow;
        public float LineWidth => 1.5f;
        public DistanceUnit Units => DistanceUnit.NauticalMiles;
        public float MetersPerIconUnit => 10f;
        public float TextSize => 10f;
        public MapPoint? OwnAircraft => null;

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

    /// <summary>Keeps the last label's anchor and text and counts polyline points; the tools here draw nothing else.</summary>
    private sealed class RecordingCanvas : IMapCanvas
    {
        private readonly IMapView? _view;

        /// <param name="view">Resolves points on units; without it every point is where it was placed.</param>
        public RecordingCanvas(IMapView? view = null) => _view = view;

        public int PolylinePoints { get; private set; }
        public string? Label { get; private set; }
        public LabelAnchor? Anchor { get; private set; }
        public float TextScale { get; private set; }

        public DistanceUnit Units => DistanceUnit.NauticalMiles;
        public float MetersPerIconUnit => 10f;
        public float TextSize => 10f;
        public MapPoint? OwnAircraft => null;

        public bool TryResolve(MapPoint point, out Vector2 position)
        {
            if (_view != null)
            {
                return _view.TryResolve(point, out position);
            }

            position = point.Position;
            return true;
        }

        public bool TryResolveWorld(MapPoint point, out Vector3 position)
        {
            if (_view != null)
            {
                return _view.TryResolveWorld(point, out position);
            }

            position = new Vector3(point.Position.X, 0f, point.Position.Y);
            return true;
        }

        public void Line(Vector2 from, Vector2 to, ShapeColor color)
        {
        }

        public void Arrow(Vector2 from, Vector2 to, ShapeColor color)
        {
        }

        public void Polyline(IReadOnlyList<Vector2> points, ShapeColor color) => PolylinePoints += points.Count;

        public void Circle(Vector2 center, float radius, ShapeColor color)
        {
        }

        public void Marker(Vector2 position, ShapeColor color)
        {
        }

        void IMapCanvas.Label(LabelAnchor anchor, string text, ShapeColor color, NoMapOverhaul.Runways.GlideScale? glide, LineAccent? accent, float textScale)
        {
            Anchor = anchor;
            Label = text;
            TextScale = textScale;
        }
    }

    private sealed class RecordingLabels : IWorldLabels
    {
        public int Count { get; private set; }
        public string? Text { get; private set; }
        public Vector3 Position { get; private set; }

        public void Add(Vector3 position, string text, ShapeColor color)
        {
            Count++;
            Text = text;
            Position = position;
        }

        public void AddBelow(Vector3 position, string text, ShapeColor color, LineAccent? accent = null) => Add(position, text, color);

        public bool TryRing(Vector3 center, float radius, ShapeColor color, object owner) => false;
    }
}
