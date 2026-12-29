using System.Collections.Generic;
using NoMapOverhaul.MapTools.Runway;
using NoMapOverhaul.MapTools.Track;

namespace NoMapOverhaul.MapTools;

/// <summary>Broadcast channels allow collaboration; Receive channels show drawings without sharing your own.</summary>
public static class ChannelRouting
{
    public static bool CanSend(string channel, IReadOnlyList<string> localBroadcast,
        IReadOnlyList<string> remoteBroadcast, IReadOnlyList<string> remoteReceiveOnly) =>
        Contains(localBroadcast, channel) && CanReceive(channel, remoteBroadcast, remoteReceiveOnly);

    public static bool CanSend(MapShape shape, IReadOnlyList<string> senderBroadcast,
        IReadOnlyList<string> recipientBroadcast, IReadOnlyList<string> recipientReceiveOnly) =>
        !shape.IsPrivate && (Independent(shape) ||
        CanSend(shape.Channel, senderBroadcast, recipientBroadcast, recipientReceiveOnly));

    private static bool Independent(MapShape shape) => shape is EmergencyStatus or RunwayPick or RunwayInUse;

    public static bool CanReceive(MapShape shape, IReadOnlyList<string> broadcast, IReadOnlyList<string> receiveOnly) =>
        Independent(shape) || CanReceive(shape.Channel, broadcast, receiveOnly);

    public static bool CanReceive(string channel, IReadOnlyList<string> broadcast,
        IReadOnlyList<string> receiveOnly) => Contains(broadcast, channel) || Contains(receiveOnly, channel);

    public static bool CanCollaborate(string channel, IReadOnlyList<string> localBroadcast,
        IReadOnlyList<string> remoteBroadcast) =>
        Contains(localBroadcast, channel) && Contains(remoteBroadcast, channel);

    private static bool Contains(IReadOnlyList<string> names, string name)
    {
        for (var i = 0; i < names.Count; i++) if (names[i] == name) return true;
        return false;
    }
}
