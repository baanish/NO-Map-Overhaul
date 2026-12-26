using System;
using System.Collections.Generic;
using NoMapOverhaul.Sharing;
using static NoMapOverhaul.MapTools.MenuPlan;

namespace NoMapOverhaul.MapTools;

internal static class ToolboxLayout
{
    public const float Width = 264f;
    public const float Left = XR - Width;
    public const float Inner = Width - 18f;
    public const int MaxHintLines = 8;

    public static ToolHeader Header(int tools, string hint, MeasureText measure)
    {
        var plan = new ToolHeader();
        for (var i = 0; i < tools; i++)
        {
            plan.Tools.Add(new PixelBox(9f + 126f * (i % 2), 10f + 34f * (i / 2), 120f, 31f));
        }

        plan.Divider = 16f + 34f * ((tools + 1) / 2);
        plan.HintLines = Wrap(hint, NameSize, Inner, MaxHintLines, measure);
        return plan;
    }

    public static float VisibleHeight(float height, float available, float scale) =>
        Math.Min(height, available / scale - BandHeight - 8f);

    public static PixelBox Swatch(int row, int index) => new(28f * index, 28f * row, 28f, 28f);

    public static (PixelBox Sharing, PixelBox Channels, PixelBox Atc) Switches(float y)
    {
        var width = (float)Math.Floor(Inner * 0.26f);
        return (new PixelBox(9f, y, width, 27f), new PixelBox(15f + width, y, Inner - 2f * width - 12f, 27f),
            new PixelBox(Width - 9f - width, y, width, 27f));
    }

    public static ChannelGroup Group(IReadOnlyList<string> names, float top, bool receiving, bool editing, bool palette, MeasureText measure)
    {
        var y = top + 32f;
        var fieldY = y;
        if (editing) y += palette ? 69f : 38f;
        var rows = new List<(string Name, PixelBox Remove)>();
        foreach (var name in names)
        {
            var lines = WrapName(name, NameSize, Inner - 90f, DrawingChannels.MaxNameLength, measure);
            var height = Math.Max(24f, 16f * lines.Count);
            rows.Add((string.Join("\n", lines), new PixelBox(Width - 74f, y + (height - 23f) / 2f, 65f, 23f)));
            y += height + 6f;
        }

        var heading = (receiving ? "RECEIVE ONLY  " : "BROADCAST  ") + names.Count;
        return new ChannelGroup(heading, top, fieldY, rows, y + 6f);
    }

    public static List<RosterLine> Players(IReadOnlyList<RosterRow> roster, int page, float y, MeasureText measure)
    {
        var rows = new List<RosterLine>();
        var first = page * PlayerRoster.PageSize;
        for (var i = first; i < Math.Min(roster.Count, first + PlayerRoster.PageSize); i++)
        {
            rows.Add(PlayerLine(roster[i], 9f, y, Inner, measure));
            y += RosterRowHeight;
        }

        return rows;
    }
}

internal sealed class ToolHeader
{
    public readonly List<PixelBox> Tools = new();
    public float Divider;
    public List<string> HintLines = null!;
}

internal sealed class ChannelGroup
{
    public ChannelGroup(string heading, float top, float fieldY, List<(string Name, PixelBox Remove)> rows, float bottom)
    {
        Heading = heading;
        Top = top;
        FieldY = fieldY;
        Rows = rows;
        Bottom = bottom;
    }

    public string Heading { get; }
    public float Top { get; }
    public float FieldY { get; }
    public List<(string Name, PixelBox Remove)> Rows { get; }
    public float Bottom { get; }
}
