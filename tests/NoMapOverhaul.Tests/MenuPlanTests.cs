using NoMapOverhaul.MapTools;
using NoMapOverhaul.Sharing;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>
/// The map tools menu's layout: its wrapping, where it sits, its panel outline, its cells, the band's name and the open
/// body's downward flow. Text is measured at 0.6 of the size per character, so every number is exact.
/// </summary>
internal static class MenuPlanTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("a short text is one line", WrapShort),
        ("a long text wraps at the right words", WrapLong),
        ("past the line limit the last line ends in two dots", WrapTruncates),
        ("a word wider than the width breaks where it fits", WrapBreaksWord),
        ("empty text gives no lines", WrapEmpty),
        ("a hyphenated name breaks after a hyphen", WrapNameAtHyphen),
        ("a short name is one line", WrapNameShort),
        ("a name with no break characters breaks anywhere", WrapNameAnywhere),
        ("the menu sits outside the map at 1440p", PlaceOutside1440),
        ("at 5:4 the menu sits inside the map", PlaceInside5x4),
        ("on a narrow screen the menu sits inside the map", PlaceInsideNarrow),
        ("the menu scale stays between 0.75 and 1.5", ClampScaleKeepsTheRange),
        ("at each menu scale the menu sits beside or inside the map by the screen's shape", PlaceAtEachScale),
        ("up to 1.25 the tallest column stays on a 16:9 screen", TallestColumnFitsUpTo125),
        ("the panel outline follows its shape", Outlines),
        ("the tool, action and swatch cells sit on their grid", Cells),
        ("the tool grid takes the rows its tools need, one to four", ToolRows),
        ("hidden tools leave no gaps and the first tool stays when all are hidden", ShownTools),
        ("the Tools button opens on the last tool while it is shown", OpeningTool),
        ("a hidden or click-only tool's key picks nothing", KeyedTool),
        ("the band's name takes the room before the sharing label", BandShort),
        ("the band's name wraps to two lines past the step buttons", BandTwoLines),
        ("with no hint or buttons the body starts at 282", MainMinimal),
        ("the version warning and connection state fit with Broadcast set", VersionWarning),
        ("the buttons wrap to a third row below a three-line hint", MainButtons),
        ("four or more channel names fold into a count", MainManyChannels),
        ("the players roster sits between the status and the broadcast list", MainRoster),
        ("past six players the roster pages and shows one page", MainRosterPages),
        ("chosen names never make the roster taller than six rows without them", MainRosterChosenNames),
        ("sharing shows the connection with empty channel lists", ShareStates),
        ("the draw-to indicator names a shared channel only", DrawToIndicator),
    };

    /// <summary>A fixed-width measure, 0.6 of the size per character.</summary>
    private static readonly MeasureText Measure = (text, size) => text.Length * size * 0.6f;

    private static void WrapShort()
    {
        var lines = MenuPlan.Wrap("Draw to", MenuPlan.NameSize, MenuPlan.InnerWidth, 5, Measure);
        Expect(lines.Count == 1, $"expected one line, got {lines.Count}");
        Expect(lines[0] == "Draw to", $"got {lines[0]}");
    }

    /// <summary>Each 12-character word is wider than 25 characters, so each takes a line.</summary>
    private static void WrapLong()
    {
        var lines = MenuPlan.Wrap("aaaaaaaaaaaa bbbbbbbbbbbb cccccccccccc", MenuPlan.NameSize, MenuPlan.InnerWidth, 5, Measure);
        Expect(lines.Count == 3, $"expected three lines, got {lines.Count}");
        Expect(lines[0] == "aaaaaaaaaaaa", $"first line {lines[0]}");
        Expect(lines[1] == "bbbbbbbbbbbb", $"second line {lines[1]}");
        Expect(lines[2] == "cccccccccccc", $"third line {lines[2]}");
    }

    private static void WrapTruncates()
    {
        var lines = MenuPlan.Wrap("aaaaaaaaaaaa bbbbbbbbbbbb cccccccccccc", MenuPlan.NameSize, MenuPlan.InnerWidth, 2, Measure);
        Expect(lines.Count == 2, $"expected two lines, got {lines.Count}");
        Expect(lines[1] == "bbbbbbbbbbbb..", $"got {lines[1]}");
    }

    /// <summary>12 characters fit in 100 dp at size 13, so the 20-character word splits 12 and 8.</summary>
    private static void WrapBreaksWord()
    {
        var lines = MenuPlan.Wrap("abcdefghijklmnopqrst", MenuPlan.NameSize, 100f, 5, Measure);
        Expect(lines.Count == 2, $"expected two lines, got {lines.Count}");
        Expect(lines[0] == "abcdefghijkl", $"first line {lines[0]}");
        Expect(lines[1] == "mnopqrst", $"second line {lines[1]}");
    }

    private static void WrapEmpty()
    {
        Expect(MenuPlan.Wrap(string.Empty, MenuPlan.NameSize, MenuPlan.InnerWidth, 5, Measure).Count == 0, "expected no lines");
        Expect(MenuPlan.Wrap("   ", MenuPlan.NameSize, MenuPlan.InnerWidth, 5, Measure).Count == 0, "expected no lines");
    }

    /// <summary>24 characters fit in 192 dp at size 13, and the last hyphen inside them closes the first line.</summary>
    private static void WrapNameAtHyphen()
    {
        const string Name = "squadron-alpha-strike-package-01";
        var lines = MenuPlan.WrapName(Name, MenuPlan.NameSize, MenuPlan.InnerWidth, 5, Measure);
        Expect(lines.Count == 2, $"expected two lines, got {lines.Count}");
        Expect(lines[0] == "squadron-alpha-strike-", $"first line {lines[0]}");
        Expect(lines[1] == "package-01", $"second line {lines[1]}");
        Expect(lines[0] + lines[1] == Name, "the lines should join back to the name");
    }

    private static void WrapNameShort()
    {
        var lines = MenuPlan.WrapName("viper", MenuPlan.NameSize, MenuPlan.InnerWidth, 2, Measure);
        Expect(lines.Count == 1, $"expected one line, got {lines.Count}");
        Expect(lines[0] == "viper", $"got {lines[0]}");
    }

    private static void WrapNameAnywhere()
    {
        var lines = MenuPlan.WrapName("abcdefghijklmnopqrstuvwxyzabcd", MenuPlan.NameSize, MenuPlan.InnerWidth, 5, Measure);
        Expect(lines.Count == 2, $"expected two lines, got {lines.Count}");
        Expect(lines[0] == "abcdefghijklmnopqrstuvwx", $"first line {lines[0]}");
        Expect(lines[1] == "yzabcd", $"second line {lines[1]}");
    }

    private static void PlaceOutside1440()
    {
        var place = MenuPlan.Place(new PixelBox(680f, 120f, 1200f, 1200f), 1440f / 1080f, 1f);
        Expect(place.Outside, "expected the menu outside");
        ExpectNear(place.X, 0f, "x");
        ExpectNear(place.Y, 0f, "y");
    }

    private static void PlaceInside5x4()
    {
        var place = MenuPlan.Place(CentredMap(1280f, 1024f), 1024f / 1080f, 1f);
        Expect(!place.Outside, "expected the menu inside");
        ExpectNear(place.X, MenuPlan.InsideLeft - MenuPlan.X0, "x");
        ExpectNear(place.Y, MenuPlan.InsideY, "y");
    }

    private static void PlaceInsideNarrow()
    {
        var place = MenuPlan.Place(CentredMap(1100f, 1024f), 1024f / 1080f, 1f);
        Expect(!place.Outside, "expected the menu inside");
        ExpectNear(place.X, MenuPlan.InsideLeft - MenuPlan.X0, "x");
        ExpectNear(place.Y, MenuPlan.InsideY, "y");
    }

    private static void ClampScaleKeepsTheRange()
    {
        ExpectNear(MenuPlan.MinScale, 0.75f, "smallest scale");
        ExpectNear(MenuPlan.MaxScale, 1.5f, "largest scale");
        ExpectNear(MenuPlan.ClampScale(0.5f), 0.75f, "below the range");
        ExpectNear(MenuPlan.ClampScale(1f), 1f, "default");
        ExpectNear(MenuPlan.ClampScale(1.1f), 1.1f, "inside the range");
        ExpectNear(MenuPlan.ClampScale(2f), 1.5f, "above the range");
    }

    /// <summary>
    /// 16:9 keeps the menu beside the map at every scale, and 16:10 up to about 1.39. At 4:3 and 5:4 only the smallest
    /// scale fits beside it, and inside the map the panel's left edge stays the same distance in from the map's at any scale.
    /// </summary>
    private static void PlaceAtEachScale()
    {
        var cases = new (string Screen, float Width, float Height, float Scale, bool Outside)[]
        {
            ("16:9", 1920f, 1080f, MenuPlan.MinScale, true), ("16:9", 1920f, 1080f, 1f, true), ("16:9", 1920f, 1080f, MenuPlan.MaxScale, true),
            ("16:10", 1920f, 1200f, MenuPlan.MinScale, true), ("16:10", 1920f, 1200f, 1f, true), ("16:10", 1920f, 1200f, MenuPlan.MaxScale, false),
            ("4:3", 1600f, 1200f, MenuPlan.MinScale, true), ("4:3", 1600f, 1200f, 1f, false), ("4:3", 1600f, 1200f, MenuPlan.MaxScale, false),
            ("5:4", 1280f, 1024f, MenuPlan.MinScale, true), ("5:4", 1280f, 1024f, 1f, false), ("5:4", 1280f, 1024f, MenuPlan.MaxScale, false),
        };

        foreach (var (screen, width, height, scale, outside) in cases)
        {
            var map = CentredMap(width, height);
            var pixelsPerDesign = height / 1080f;
            var place = MenuPlan.Place(map, pixelsPerDesign, scale);
            var what = $"{screen} at {scale}";
            Expect(place.Outside == outside, $"{what}: expected the menu {(outside ? "outside" : "inside")}");
            if (outside)
            {
                Expect(map.X + (MenuPlan.X0 * scale - MenuPlan.ScreenGap) * pixelsPerDesign >= 0f, $"{what}: panel off the screen");
            }
            else
            {
                ExpectNear(place.X + MenuPlan.X0 * scale, MenuPlan.InsideLeft, $"{what} left edge");
                ExpectNear(place.Y, MenuPlan.InsideY, $"{what} y");
            }
        }
    }

    /// <summary>
    /// Five hint lines, two rows of options, a two-line status and both channel lists full, at 1.25, ends above the
    /// bottom of a 16:9 screen beside the map.
    /// </summary>
    private static void TallestColumnFitsUpTo125()
    {
        var hint = string.Join(" ", Enumerable.Repeat("Click the map to add points.", 6));
        var status = "Broadcast: flight. Waiting for a Steam team session.";
        var names = Channels("a-very-long-channel-name-number-one", "a-very-long-channel-name-number-two",
            "a-very-long-channel-name-number-three");
        var plan = MenuPlan.Body(3, hint, new[] { "Slot 1", "Slot 2", "Slot 3" }, status, names, names, Measure);
        Expect(plan.Hint.Count == 5, $"expected five hint lines, got {plan.Hint.Count}");
        Expect(plan.Options[^1].Y > plan.Options[0].Y, "expected two rows of options");
        Expect(plan.Status.Count == 2, $"expected two status lines, got {plan.Status.Count}");
        Expect(plan.Broadcast.Count == MenuPlan.MaxChannelLines, $"expected a full broadcast list, got {plan.Broadcast.Count}");
        Expect(plan.Receive.Count == MenuPlan.MaxChannelLines, $"expected a full receive list, got {plan.Receive.Count}");

        var map = CentredMap(1920f, 1080f);
        var place = MenuPlan.Place(map, 1f, 1.25f);
        Expect(place.Outside, "expected the menu beside the map");
        var bottom = map.Y + place.Y + plan.Bottom * 1.25f;
        Expect(bottom <= 1080f, $"the column ends at {bottom}, below the screen's 1080");
    }

    private static void Outlines()
    {
        var head = MenuPlan.Outline(MenuShape.Head, 700f);
        Expect(head.Length == 5, $"head: expected five points, got {head.Length}");
        ExpectPoint(head[0], -56f, 0f, "head top left");
        ExpectPoint(head[1], -14f, 0f, "head top right");
        ExpectPoint(head[2], -8f, 6f, "head chamfer");
        ExpectPoint(head[3], -8f, 48f, "head right bottom");
        ExpectPoint(head[4], -56f, 48f, "head left bottom");

        var band = MenuPlan.Outline(MenuShape.Band, 700f);
        Expect(band.Length == 5, $"band: expected five points, got {band.Length}");
        ExpectPoint(band[0], -290f, 0f, "band top left");
        ExpectPoint(band[1], -14f, 0f, "band top right");
        ExpectPoint(band[2], -8f, 6f, "band chamfer");
        ExpectPoint(band[3], -8f, 48f, "band right bottom");
        ExpectPoint(band[4], -290f, 48f, "band left bottom");

        var open = MenuPlan.Outline(MenuShape.Open, 454f);
        Expect(open.Length == 7, $"open: expected seven points, got {open.Length}");
        ExpectPoint(open[0], -290f, 0f, "open top left");
        ExpectPoint(open[1], -14f, 0f, "open top right");
        ExpectPoint(open[2], -8f, 6f, "open chamfer");
        ExpectPoint(open[3], -8f, 48f, "open body top");
        ExpectPoint(open[4], -82f, 48f, "open body top right");
        ExpectPoint(open[5], -82f, 454f, "open right bottom");
        ExpectPoint(open[6], -290f, 454f, "open left bottom");
    }

    private static void Cells()
    {
        ExpectBox(MenuPlan.ToolCell(0), -282f, 54f, 64f, 34f, "first tool");
        ExpectBox(MenuPlan.ToolCell(4), -218f, 88f, 64f, 34f, "fifth tool");
        ExpectBox(MenuPlan.ToolCell(8), -154f, 122f, 64f, 34f, "ninth tool");
        ExpectBox(MenuPlan.ActionCell(2, 3), -154f, 164f, 64f, 32f, "clear");
        ExpectBox(MenuPlan.SwatchCell(1, 6, 3), -150f, 228f, 22f, 22f, "last custom swatch");
    }

    private static void ToolRows()
    {
        foreach (var (tools, rows) in new[] { (0, 1), (1, 1), (3, 1), (4, 2), (7, 3), (9, 3), (10, 4), (12, 4) })
        {
            Expect(MenuPlan.ToolRows(tools) == rows, $"expected {rows} rows for {tools} tools, got {MenuPlan.ToolRows(tools)}");
        }

        ExpectBox(MenuPlan.ToolCell(11), -154f, 156f, 64f, 34f, "twelfth tool");
        ExpectBox(MenuPlan.ActionCell(0, 4), -282f, 198f, 64f, 32f, "undo under four rows");
        ExpectBox(MenuPlan.SwatchCell(0, 0, 2), -282f, 172f, 22f, 22f, "first swatch under two rows");
        ExpectNear(MenuPlan.ToolNameY(4), 296f, "tool name under four rows");
        var four = MenuPlan.Body(4, string.Empty, Array.Empty<string>(), string.Empty, Array.Empty<string>(), Array.Empty<string>(), Measure);
        ExpectNear(four.SharingTop, 316f, "sharing top under four rows");
        var two = MenuPlan.Body(2, string.Empty, Array.Empty<string>(), string.Empty, Array.Empty<string>(), Array.Empty<string>(), Measure);
        ExpectNear(two.SharingTop, 248f, "sharing top under two rows");
    }

    private static void ShownTools()
    {
        ExpectInts(MenuPlan.ShownTools(new[] { true, false, true, false, true }), new[] { 0, 2, 4 }, "two hidden");
        ExpectInts(MenuPlan.ShownTools(new[] { false, false, false }), new[] { 0 }, "all hidden");
        ExpectInts(MenuPlan.ShownTools(Enumerable.Repeat(true, 14).ToArray()), Enumerable.Range(0, MenuPlan.ToolSlots).ToArray(), "more than the grid holds");
    }

    private static void OpeningTool()
    {
        Expect(MenuPlan.OpeningTool(new[] { 0, 2, 4 }, 2) == 2, "a shown last tool opens");
        Expect(MenuPlan.OpeningTool(new[] { 0, 2, 4 }, 1) == 0, "a hidden last tool opens the first shown");
        Expect(MenuPlan.OpeningTool(new[] { 3, 5 }, 0) == 3, "a hidden first tool opens the first shown");
    }

    /// <summary>Tool 1 is hidden and shares tool 2's key; tool 3 is click-only, so its key is never down.</summary>
    private static void KeyedTool()
    {
        var shown = new[] { 0, 2, 3 };
        Expect(MenuPlan.KeyedTool(shown, tool => tool == 1) == -1, "a hidden tool's key picks nothing");
        Expect(MenuPlan.KeyedTool(shown, tool => tool == 1 || tool == 2) == 2, "a key shared with a hidden tool picks the shown one");
        Expect(MenuPlan.KeyedTool(shown, _ => false) == -1, "no key down picks nothing");
        Expect(MenuPlan.KeyedTool(shown, tool => tool == 0) == 0, "a shown tool's key picks it");
    }

    private static void ExpectInts(IReadOnlyList<int> actual, IReadOnlyList<int> expected, string what) =>
        Expect(actual.SequenceEqual(expected), $"{what}: expected {string.Join(",", expected)}, got {string.Join(",", actual)}");

    private static void BandShort()
    {
        var band = MenuPlan.Band(false, false, "Alpha", Measure);
        ExpectNear(band.TextX, -282f, "text x");
        ExpectNear(band.NameWidth, 216f, "name width");
        Expect(band.Name.Count == 1, $"expected one line, got {band.Name.Count}");
        ExpectLine(band.Name[0], "Alpha", -282f, 23f, 13f, false, "name");
    }

    private static void BandTwoLines()
    {
        var band = MenuPlan.Band(true, true, "squadron-alpha-strike-package-01", Measure);
        ExpectNear(band.TextX, -246f, "text x");
        ExpectNear(band.NameWidth, 132f, "name width");
        Expect(band.Name.Count == 2, $"expected two lines, got {band.Name.Count}");
        ExpectLine(band.Name[0], "squadron-alpha-", -246f, 19f, 13f, false, "first");
        ExpectLine(band.Name[1], "strike-package..", -246f, 32f, 13f, false, "second");
    }

    private static void VersionWarning()
    {
        foreach (var (connection, shown) in new[]
        {
            ("Waiting for teammates with sharing enabled.", "Waiting for teammates"),
            ("Sharing with 1 teammate(s).", "Sharing with 1 teammate(s).")
        })
        {
            var status = MenuPlan.WithVersionWarning("Broadcast: viper. " + connection, 1);
            var plan = MenuPlan.Body(3, "Click the map to measure from.", Array.Empty<string>(), status,
                Channels("viper"), Channels("guard"), Measure, new[] { Row(1, "Goose") });
            var visible = string.Join(" ", plan.Status.Select(line => line.Text));
            Expect(visible.StartsWith("1 teammate(s) on another mod version. Broadcast: viper. " + shown, StringComparison.Ordinal), visible);
            Expect(plan.Status[^1].Y + 14f <= plan.RosterLabelY, "status overlaps Players");
        }
    }

    private static void MainMinimal()
    {
        var plan = MenuPlan.Body(3, string.Empty, Array.Empty<string>(), "Sharing with 3 teammates.", Channels("viper", "flight", "squadron"),
            Channels("guard"), Measure);
        Expect(plan.Hint.Count == 0, $"expected no hint lines, got {plan.Hint.Count}");
        Expect(plan.Options.Count == 0, "expected no options");
        ExpectNear(plan.SharingTop, 282f, "sharing top");
        Expect(plan.Status.Count == 1, $"expected one status line, got {plan.Status.Count}");
        ExpectLine(plan.Status[0], "Sharing with 3 teammates.", -282f, 332f, 11f, false, "status");
        ExpectNear(plan.BroadcastLabelY, 352f, "broadcast label");
        Expect(plan.Broadcast.Count == 3, $"expected three broadcast lines, got {plan.Broadcast.Count}");
        ExpectLine(plan.Broadcast[0], "viper", -282f, 365f, 13f, false, "first broadcast");
        ExpectLine(plan.Broadcast[1], "flight", -282f, 380f, 13f, false, "second broadcast");
        ExpectLine(plan.Broadcast[2], "squadron", -282f, 395f, 13f, false, "third broadcast");
        ExpectNear(plan.ReceiveLabelY, 416f, "receive label");
        Expect(plan.Receive.Count == 1, $"expected one receive line, got {plan.Receive.Count}");
        ExpectLine(plan.Receive[0], "guard", -282f, 429f, 13f, false, "receive");
        ExpectNear(plan.AtcTop, 450f, "ATC mode row");
        ExpectNear(plan.Bottom, 498f, "bottom");
    }

    /// <summary>
    /// The three-line hint ends at 339; Flip, Slot 1 and Slot 2 fit on the first row ending at -97.2, Slot 3 and Slot 4
    /// on a second row at 371, and Clear target alone on a third at 403.
    /// </summary>
    private static void MainButtons()
    {
        var options = new[] { "Flip", "Slot 1", "Slot 2", "Slot 3", "Slot 4", "Clear target" };
        var plan = MenuPlan.Body(3, "Click the map to add points, then press Finish to close.", options, string.Empty,
            Array.Empty<string>(), Array.Empty<string>(), Measure);
        Expect(plan.Hint.Count == 3, $"expected three hint lines, got {plan.Hint.Count}");
        ExpectLine(plan.Hint[0], "Click the map to add", -282f, 282f, 13f, false, "first hint");
        ExpectLine(plan.Hint[1], "points, then press", -282f, 299f, 13f, false, "second hint");
        ExpectLine(plan.Hint[2], "Finish to close.", -282f, 316f, 13f, false, "third hint");
        Expect(plan.Options.Count == 6, $"expected six buttons, got {plan.Options.Count}");
        ExpectBox(plan.Options[0], -282f, 339f, 47.2f, 28f, "Flip");
        ExpectBox(plan.Options[1], -228.8f, 339f, 62.8f, 28f, "Slot 1");
        ExpectBox(plan.Options[2], -160f, 339f, 62.8f, 28f, "Slot 2");
        ExpectBox(plan.Options[3], -282f, 371f, 62.8f, 28f, "Slot 3");
        ExpectBox(plan.Options[4], -213.2f, 371f, 62.8f, 28f, "Slot 4");
        ExpectBox(plan.Options[5], -282f, 403f, 109.6f, 28f, "Clear target");
        ExpectNear(plan.SharingTop, 439f, "sharing top");
    }

    /// <summary>Ten broadcast names show their first two, then a count; an empty receive list says "none".</summary>
    private static void MainManyChannels()
    {
        var broadcast = Channels("viper", "flight", "squadron", "raven", "hawk", "osprey", "talon", "kestrel", "merlin", "harrier");
        var plan = MenuPlan.Body(3, string.Empty, Array.Empty<string>(), string.Empty, broadcast, Array.Empty<string>(), Measure);
        ExpectNear(plan.BroadcastLabelY, 338f, "broadcast label");
        Expect(plan.Broadcast.Count == 3, $"expected three broadcast lines, got {plan.Broadcast.Count}");
        ExpectLine(plan.Broadcast[0], "viper", -282f, 351f, 13f, false, "first name");
        ExpectLine(plan.Broadcast[1], "flight", -282f, 366f, 13f, false, "second name");
        ExpectLine(plan.Broadcast[2], "+8 more", -282f, 381f, 11f, true, "count");
        ExpectNear(plan.ReceiveLabelY, 402f, "receive label");
        Expect(plan.Receive.Count == 1, $"expected one receive line, got {plan.Receive.Count}");
        ExpectLine(plan.Receive[0], "none", -282f, 415f, 13f, false, "receive");
        ExpectNear(plan.AtcTop, 436f, "ATC mode row");
        ExpectNear(plan.Bottom, 484f, "bottom");
    }

    private static RosterRow Row(ulong id, string name, bool blocked = false) =>
        new(id, name, blocked ? PlayerRoster.BlockedDetail : "broadcasts alpha", blocked);

    private static void MainRoster()
    {
        var plan = MenuPlan.Body(3, string.Empty, Array.Empty<string>(), "Sharing with 3 teammates.", Channels("viper", "flight", "squadron"),
            Channels("guard"), Measure, new[] { Row(1, "Goose"), Row(2, "Hollywood-and-Goose-Forever", true) });
        ExpectNear(plan.RosterLabelY, 352f, "players label");
        ExpectText(plan.RosterPage, string.Empty);
        Expect(plan.Roster.Count == 2 && plan.RosterNone.Count == 0, $"expected two rows, got {plan.Roster.Count}");
        ExpectLine(plan.Roster[0].Name, "Goose", -282f, 366f, 13f, false, "first name");
        ExpectLine(plan.Roster[0].Detail, "broadcasts alpha", -282f, 382f, 10f, true, "first detail");
        ExpectNear(plan.Roster[0].Button.X, -90f - MenuPlan.RosterButtonWidth, "button x");
        ExpectNear(plan.Roster[0].Button.Y, 370f, "button y");
        Expect(plan.Roster[1].Blocked && plan.Roster[1].Name.Text.EndsWith("..") &&
            Measure(plan.Roster[1].Name.Text, 13f) <= MenuPlan.InnerWidth - MenuPlan.RosterButtonWidth, $"expected a cut name, got {plan.Roster[1].Name.Text}");
        ExpectNear(plan.Roster[1].Name.Y, 398f, "second name");
        ExpectNear(plan.BroadcastLabelY, 435f, "broadcast label");
        ExpectNear(plan.AtcTop, 533f, "ATC mode row");
        ExpectNear(plan.Bottom, 581f, "bottom");

        var nobody = MenuPlan.Body(3, string.Empty, Array.Empty<string>(), "Sharing with 3 teammates.", Channels("viper", "flight", "squadron"),
            Channels("guard"), Measure, Array.Empty<RosterRow>());
        Expect(nobody.Roster.Count == 0 && nobody.RosterNone.Count == 1, "expected only the none line");
        ExpectLine(nobody.RosterNone[0], "none", -282f, 365f, 13f, false, "nobody");
        ExpectNear(nobody.BroadcastLabelY, 386f, "broadcast label with nobody");

        var off = MenuPlan.Body(3, string.Empty, Array.Empty<string>(), "Sharing with 3 teammates.", Channels("viper", "flight", "squadron"),
            Channels("guard"), Measure);
        Expect(off.RosterLabelY < 0f && off.Roster.Count == 0 && off.RosterNone.Count == 0, "expected no roster with sharing off");
        ExpectNear(off.BroadcastLabelY, 352f, "broadcast label with the roster off");
    }

    /// <summary>A page of players with chosen names, four rows and its pager, is no taller than six rows without them.</summary>
    private static void MainRosterChosenNames()
    {
        const string longest = "Forty characters is (just) [this] #1/2.x";
        MainPlan Plan(int count, string name, string? steam, int page = 0) => MenuPlan.Body(3, string.Empty, Array.Empty<string>(), "Sharing with teammates.",
            Channels("viper"), Channels("guard"), Measure, Enumerable.Range(1, count).Select(i =>
                new RosterRow((ulong)i, name, "broadcasts alpha", false, steam)).ToArray(), page);
        var named = Plan(4, "Viper 1", "Maverick");
        ExpectLine(named.Roster[0].SteamName!.Value, "Steam: Maverick", -282f, 394f, 10f, false, "Steam name under the row");
        ExpectNear(named.Roster[1].Name.Y, 411f, "room for the line");
        var tallest = Plan(6, "Maverick", null).Bottom;
        for (var count = 1; count <= 6; count++)
            Expect(Plan(count, longest, longest).Bottom <= tallest, $"{count} players with chosen names reach {Plan(count, longest, longest).Bottom}, past {tallest}");
        Expect(Plan(12, longest, longest).Bottom <= Plan(12, "Maverick", null).Bottom && Plan(6, longest, longest).RosterPage == "1/2" &&
            Plan(6, longest, longest, 1).Roster.Count == 2, "four rows a page");
        var cut = Plan(1, longest, longest).Roster[0];
        Expect(Measure(cut.Name.Text, 13f) <= MenuPlan.InnerWidth && cut.Name.Text.StartsWith("Forty") &&
            Measure(cut.SteamName!.Value.Text, 10f) <= MenuPlan.InnerWidth - MenuPlan.RosterButtonWidth - 6f, $"both cut to fit, got {cut.Name.Text}");
        Expect(cut.Button.Y >= cut.Name.Y + 15f && cut.Button.Y + cut.Button.Height <= Plan(2, longest, longest).Roster[1].Name.Y, "the button is clear of both names");
        ExpectText(Plan(1, "Baanish | Reaper 5-1", "Maverick").Roster[0].Name.Text, "Baanish | Reaper 5-1");
    }

    private static void MainRosterPages()
    {
        var rows = Enumerable.Range(1, 7).Select(i => Row((ulong)i, "Player" + i)).ToArray();
        var first = MenuPlan.Body(3, string.Empty, Array.Empty<string>(), "Sharing with 7 teammates.", Channels("viper"), Channels("guard"),
            Measure, rows);
        ExpectText(first.RosterPage, "1/2");
        ExpectNear(first.PagerY, 352f, "pager");
        ExpectNear(first.RosterLabelY, 357f, "players label beside the pager");
        Expect(first.Roster.Count == 6, $"expected a full page, got {first.Roster.Count}");
        ExpectNear(first.Roster[0].Name.Y, 377f, "first name under the pager");

        var second = MenuPlan.Body(3, string.Empty, Array.Empty<string>(), "Sharing with 7 teammates.", Channels("viper"), Channels("guard"),
            Measure, rows, 1);
        ExpectText(second.RosterPage, "2/2");
        Expect(second.Roster.Count == 1, $"expected the last row alone, got {second.Roster.Count}");
        ExpectText(second.Roster[0].Name.Text, "Player7");
        ExpectNear(second.BroadcastLabelY, 414f, "broadcast label under one row");
    }

    private static void DrawToIndicator()
    {
        Expect(MenuPlan.DrawTo(true, true, "mon1") == "mon1", "a shared channel is named");
        Expect(MenuPlan.DrawTo(false, true, "mon1") == string.Empty, "the setting off hides it");
        Expect(MenuPlan.DrawTo(true, false, "mon1") == string.Empty, "sharing off hides it");
        Expect(MenuPlan.DrawTo(true, true, string.Empty) == string.Empty, "local drawings hide it");
    }

    private static void ShareStates()
    {
        Expect(MenuPlan.Share(false, true, true, true) == ShareState.Off, "disabled is off");
        Expect(MenuPlan.Share(true, false, true, true) == ShareState.ReceiveOnly, "receiving only is receive only");
        Expect(MenuPlan.Share(true, false, false, true) == ShareState.On, "connected with local drawings is on");
        Expect(MenuPlan.Share(true, false, false, false) == ShareState.Waiting, "local drawings without a connection wait");
        Expect(MenuPlan.Share(true, true, false, false) == ShareState.Waiting, "drawing without a connection waits");
        Expect(MenuPlan.Share(true, true, false, true) == ShareState.On, "drawing and connected is on");
    }

    /// <summary>The map's box on a screen where the game draws it 853.33 pixels square in the centre.</summary>
    private static PixelBox CentredMap(float width, float height)
    {
        var pixelsPerDesign = height / 1080f;
        var size = 900f * pixelsPerDesign;
        return new PixelBox((width - size) * 0.5f, (height - size) * 0.5f, size, size);
    }

    private static IReadOnlyList<string> Channels(params string[] names) => names;

    private static void ExpectPoint(System.Numerics.Vector2 point, float x, float y, string what)
    {
        ExpectNear(point.X, x, what + " x");
        ExpectNear(point.Y, y, what + " y");
    }

    private static void ExpectLine(PlanLine line, string text, float x, float y, float size, bool dim, string what)
    {
        Expect(line.Text == text, $"expected {what} \"{text}\", got \"{line.Text}\"");
        ExpectNear(line.X, x, what + " x");
        ExpectNear(line.Y, y, what + " y");
        ExpectNear(line.Size, size, what + " size");
        Expect(line.Dim == dim, $"expected {what} {(dim ? "dim" : "in the text colour")}");
    }

    private static void ExpectBox(PixelBox box, float x, float y, float width, float height, string what)
    {
        ExpectNear(box.X, x, what + " x");
        ExpectNear(box.Y, y, what + " y");
        ExpectNear(box.Width, width, what + " width");
        ExpectNear(box.Height, height, what + " height");
    }

    private static void ExpectNear(float actual, float expected, string what) =>
        Expect(MathF.Abs(actual - expected) < 0.01f, $"expected {what} {expected}, got {actual}");
}
