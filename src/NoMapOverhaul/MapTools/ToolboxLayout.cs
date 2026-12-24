using System;
using System.Collections.Generic;
using System.Linq;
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

    public static ChannelLine Listing(ChannelRow row, float top, IReadOnlyList<string> broadcast, IReadOnlyList<string> receive,
        IReadOnlyList<string> draftBroadcast, IReadOnlyList<string> draftReceive, MeasureText measure)
    {
        const float receiveWidth = 68f;
        const float broadcastWidth = 84f;
        const float nameWidth = Inner - receiveWidth - broadcastWidth - 12f;
        var lines = WrapName(row.Channel, NameSize, nameWidth, DrawingChannels.MaxNameLength, measure);
        var height = Math.Max(24f, 16f * lines.Count);
        var action = broadcast.Contains(row.Channel) || receive.Contains(row.Channel) ? ChannelAction.Leave : ChannelAction.Receive;
        var detail = row.Count + (row.Count == 1 ? " teammate: " : " teammates: ") + row.Names;
        var y = top + (height - 23f) / 2f;
        return new ChannelLine(row, string.Join("\n", lines), detail, new PixelBox(9f, top, nameWidth, height),
            (action, Check(action), new PixelBox(15f + nameWidth, y, receiveWidth, 23f)),
            (ChannelAction.Broadcast, Check(ChannelAction.Broadcast), new PixelBox(Width - 9f - broadcastWidth, y, broadcastWidth, 23f)));

        ChannelAvailability Check(ChannelAction change) =>
            ChannelSubscriptions.Check(row.Channel, change, broadcast, receive, draftBroadcast, draftReceive);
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

        var heading = (receiving ? "RECEIVE  " : "BROADCAST  ") + names.Count;
        return new ChannelGroup(heading, top, fieldY, rows, y + 6f);
    }

    public static List<RosterLine> Players(IReadOnlyList<RosterRow> roster, int page, float y, MeasureText measure)
    {
        var rows = new List<RosterLine>();
        var perPage = PlayerRoster.RowsPerPage(roster);
        for (var i = page * perPage; i < Math.Min(roster.Count, (page + 1) * perPage); i++)
        {
            rows.Add(PlayerLine(roster[i], 9f, y, Inner, measure));
            y += PlayerRowHeight(roster[i].SteamName != null);
        }

        return rows;
    }
}

internal readonly struct ChannelLine
{
    public readonly ChannelRow Row;
    public readonly string Name;
    public readonly string Detail;
    public readonly PixelBox Label;
    public readonly (ChannelAction Action, ChannelAvailability State, PixelBox Box) First, Second;
    public float Bottom => Label.Bottom + 23f;

    public ChannelLine(ChannelRow row, string name, string detail, PixelBox label,
        (ChannelAction, ChannelAvailability, PixelBox) first, (ChannelAction, ChannelAvailability, PixelBox) second) =>
        (Row, Name, Detail, Label, First, Second) = (row, name, detail, label, first, second);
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
