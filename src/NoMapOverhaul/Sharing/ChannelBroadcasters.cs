using System;
using System.Collections.Generic;
using NoMapOverhaul.MapTools;

namespace NoMapOverhaul.Sharing;

/// <summary>
/// The teammates broadcasting on one channel right now, for the Tools menu's list behind
/// <c>ModSettings.ShowChannelBroadcasters</c>. A teammate counts while its sharing session is paired and the Broadcast
/// list it advertised in the handshake holds the channel: one still pairing, or that only receives the channel, doesn't.
/// It reads what sharing already knows, so nothing new goes over the wire.
/// </summary>
internal static class ChannelBroadcasters
{
    /// <summary>
    /// Their names as the game shows them, or <see cref="DrawingAuthor.UnknownName"/> for one the roster can't name yet,
    /// sorted so the list holds still as teammates come and go. Empty for no channel.
    /// </summary>
    /// <param name="nameOf">A teammate's name on the game's roster, or null when the roster doesn't have one.</param>
    public static List<string> On(string channel, IEnumerable<(ulong Id, bool Live, IReadOnlyList<string> Broadcast)> peers,
        Func<ulong, string?> nameOf)
    {
        var names = new List<string>();
        if (channel.Length == 0)
        {
            return names;
        }

        foreach (var (id, live, broadcast) in peers)
        {
            if (live && Contains(broadcast, channel))
            {
                names.Add(nameOf(id) is { Length: > 0 } name ? name : DrawingAuthor.UnknownName);
            }
        }

        names.Sort(StringComparer.OrdinalIgnoreCase);
        return names;
    }

    private static bool Contains(IReadOnlyList<string> channels, string channel)
    {
        for (var i = 0; i < channels.Count; i++)
        {
            if (channels[i] == channel)
            {
                return true;
            }
        }

        return false;
    }
}
