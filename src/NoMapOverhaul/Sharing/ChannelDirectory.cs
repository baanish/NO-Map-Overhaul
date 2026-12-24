using System;
using System.Collections.Generic;
using System.Globalization;
using NoMapOverhaul.MapTools;

namespace NoMapOverhaul.Sharing;

internal sealed class ChannelRow
{
    public ChannelRow(string channel, List<string> names)
    {
        Channel = channel;
        names.Sort(StringComparer.OrdinalIgnoreCase);
        Count = names.Count;
        Names = string.Join(", ", names);
    }

    public string Channel { get; }
    public int Count { get; }
    public string Names { get; }
}

internal sealed class ChannelDirectory
{
    private readonly Func<ulong, bool> _authorized;
    private readonly ReceivedDrawings _received;
    private readonly Func<ulong, string?> _nameOf;
    private readonly List<(ulong Id, IReadOnlyList<string> Broadcast, string? Name)> _players = new();
    private IReadOnlyList<ChannelRow> _rows = Array.Empty<ChannelRow>();

    public ChannelDirectory(Func<ulong, bool> authorized, ReceivedDrawings received, Func<ulong, string?> nameOf)
    {
        _authorized = authorized;
        _received = received;
        _nameOf = nameOf;
    }

    public void Clear()
    {
        _players.Clear();
        _rows = Array.Empty<ChannelRow>();
    }

    public IReadOnlyList<ChannelRow> Read(Dictionary<ulong, DrawingPeerState> peers)
    {
        var count = 0;
        var changed = false;
        foreach (var entry in peers)
        {
            var peer = entry.Value.Protocol;
            if (!peer.IsReady || peer.RemoteBroadcastChannels.Count == 0 || _received.IsBlocked(entry.Key) ||
                !_authorized(entry.Key)) continue;
            var player = (entry.Key, peer.RemoteBroadcastChannels, _nameOf(entry.Key));
            if (count == _players.Count)
            {
                _players.Add(player);
                changed = true;
            }
            else if (!_players[count].Equals(player))
            {
                _players[count] = player;
                changed = true;
            }
            count++;
        }
        if (!changed && count == _players.Count) return _rows;
        _players.RemoveRange(count, _players.Count - count);

        var channels = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var player in _players)
        {
            // a chosen name is clean already, and can pass the 32 characters a Steam name has
            var name = player.Name is { Length: > 0 } known && PeerDisplayName.IsValid(known) ? known : PlayerName(player.Name);
            foreach (var channel in player.Broadcast)
            {
                if (!channels.TryGetValue(channel, out var names)) channels.Add(channel, names = new List<string>());
                names.Add(name);
            }
        }
        var rows = new List<ChannelRow>(channels.Count);
        foreach (var channel in channels) rows.Add(new ChannelRow(channel.Key, channel.Value));
        return _rows = rows;
    }

    internal static string PlayerName(string? name, string fallback = DrawingAuthor.UnknownName)
    {
        if (string.IsNullOrWhiteSpace(name)) return fallback;
        var text = new System.Text.StringBuilder(32);
        for (var i = 0; i < name!.Length && text.Length < 32; i++)
        {
            var c = name[i];
            if (char.IsSurrogatePair(name, i))
            {
                if (text.Length == 31) break;
                text.Append(c).Append(name[++i]);
            }
            else if (char.GetUnicodeCategory(c) is not (UnicodeCategory.Control or UnicodeCategory.Format or
                UnicodeCategory.Surrogate or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator))
                text.Append(c);
        }
        var shown = text.ToString().Trim();
        return shown.Length == 0 ? fallback : shown;
    }
}
