using NoMapOverhaul.MapTools;
using NoMapOverhaul.Sharing;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class ToolboxLayoutTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("Toolbox keeps each named tool visible and wraps hints across the column", Toolbox),
        ("Text, Waypoint and all six Runway options wrap inside the toolbox", Options),
        ("the toolbox keeps the hit areas and outline inside a small map at maximum scale", SmallMap),
        ("twenty long channels keep every character and Remove button in the scrolling body", Channels),
        ("the player list pages through blocked and unblocked teammates", Players),
        ("the colour and sharing controls fit inside the toolbox", Controls),
    };

    private static float Measure(string text, float size) => text.Length * size * 0.6f;

    private static void Toolbox()
    {
        var plan = ToolboxLayout.Header(10, "Drag on the map to draw.", Measure);
        Expect(plan.Tools.Count == 10 && plan.Tools[9].Y == plan.Tools[8].Y, "five rows of two");
        Expect(plan.Tools[^1].Bottom < plan.Divider, "grid above hint");
        Expect(plan.HintLines.Single() == "Drag on the map to draw.", "short hint fits across the column");
        const string hint = "Drag from one threshold to the other. Grade is in the direction of the arrow.";
        var longHint = ToolboxLayout.Header(7, hint, Measure);
        Expect(longHint.HintLines.Count == 3 && string.Join(" ", longHint.HintLines) == hint, "long hint wraps without loss");
        Inside(plan.Tools);
    }

    private static void Options()
    {
        foreach (var labels in new[] { new[] { "S", "M", "L", "XL" }, new[] { "Skip", "Restart" },
                     new[] { "Flip", "Orbit", "Slot 3", "Clear", "Place", "Move" } })
        {
            var y = 112f;
            var boxes = MenuPlan.OptionBoxes(labels, Measure, 9f, ToolboxLayout.Width - 9f, ref y);
            Expect(boxes.Count == labels.Length && boxes[^1].Bottom < y, "all options before sharing");
            if (labels.Length == 6) Expect(boxes[^1].Y > boxes[0].Y, "Runway wraps");
            Inside(boxes);
        }
    }

    private static void SmallMap()
    {
        const float scale = MenuPlan.MaxScale;
        var map = new PixelBox(40f, 20f, 720f, 680f);
        var place = MenuPlan.Place(map, 1f, scale, ToolboxLayout.Left);
        var visible = ToolboxLayout.VisibleHeight(1100f, map.Height - place.Y, scale);
        var outline = MenuPlan.Outline(MenuShape.Open, visible + MenuPlan.BandHeight, ToolboxLayout.Left);
        Expect(!place.Outside && visible > 300f && visible < 1100f, "scroll inside the map");
        Expect(outline.All(p => place.X + scale * p.X >= 0f && place.X + scale * p.X <= map.Width &&
            place.Y + scale * p.Y < map.Height), "visible bounds");
        Expect(MenuPlan.Place(new PixelBox(600f, 0f, 1080f, 1080f), 1f, scale, ToolboxLayout.Left).Outside, "wide screen");
    }

    private static void Channels()
    {
        var names = Enumerable.Range(0, 10).Select(i => new string('w', 31) + i).ToArray();
        names[1] = "flight  seven  north  approach";
        var first = ToolboxLayout.Group(names, 62f, false, true, true, Measure);
        var second = ToolboxLayout.Group(names, first.Bottom + 11f, true, false, false, Measure);
        Expect(first.Heading == "BROADCAST  10" && second.Heading == "RECEIVE ONLY  10", "both groups named in words");
        Expect(first.Rows.Count == 10 && second.Rows.Count == 10, "full lists");
        Expect(first.Rows[0].Remove.Y > first.FieldY + 60f, "after the picker");
        Expect(first.Rows[^1].Remove.Bottom < second.Top, "between groups");
        Expect(second.Bottom > ToolboxLayout.VisibleHeight(second.Bottom, 900f, 1.5f), "scroll past the fold");
        foreach (var group in new[] { first, second })
        {
            Inside(group.Rows.Select(row => row.Remove));
            for (var i = 0; i < names.Length; i++)
            {
                var (name, remove) = group.Rows[i];
                Expect(name.Replace("\n", "") == names[i], "name not truncated");
                Expect(name.Split('\n').All(line => Measure(line, 13f) + 27f < remove.X), "name clear of Remove");
            }
        }
    }

    private static void Players()
    {
        var players = Enumerable.Range(1, 7).Select(i => new RosterRow((ulong)i, "Pilot " + i, "alpha", i == 7)).ToArray();
        var first = ToolboxLayout.Players(players, 0, 150f, Measure);
        var last = ToolboxLayout.Players(players, 1, 150f, Measure);
        Expect(first.Count == 6 && !first[5].Blocked, "six on page one");
        Expect(last.Count == 1 && last[0].Name.Text == "Pilot 7" && last[0].Blocked, "Unblock on page two");
        Inside(first.Select(row => row.Button));
    }

    private static void Controls()
    {
        var (sharing, channels, atc) = ToolboxLayout.Switches(94f);
        Inside(new[] { sharing, channels, atc });
        Expect(channels.Width > Measure("Channels", 13f), "Channels fits");
        Expect(ToolboxLayout.Swatch(0, 6).Right <= ToolboxLayout.Inner, "plus after six swatches");
        Expect(!ToolboxLayout.Swatch(0, 5).Overlaps(ToolboxLayout.Swatch(1, 5)), "last custom swatch");
    }

    private static void Inside(IEnumerable<PixelBox> controls)
    {
        var seen = new List<PixelBox>();
        foreach (var box in controls)
        {
            Expect(box.X >= 9f && box.Right <= ToolboxLayout.Width - 9f && box.Height > 0f, $"outside panel: {box}");
            Expect(!seen.Any(box.Overlaps), $"overlap: {box}");
            seen.Add(box);
        }
    }
}
