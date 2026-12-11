using System.Collections.Generic;
using NoMapOverhaul.MapTools.Runway;
using NoMapOverhaul.MapTools.Track;

namespace NoMapOverhaul.MapTools;

/// <summary>Broadcast channels allow collaboration; receive-only channels only subscribe to drawings.</summary>
public static class ChannelRouting
{
    public static bool CanSend(string channel, IReadOnlyList<string> localBroadcast,
        IReadOnlyList<string> remoteBroadcast, IReadOnlyList<string> remoteReceiveOnly) =>
        Contains(DrawingChannels.ExplicitBroadcast(localBroadcast), channel) && CanReceive(channel, remoteBroadcast, remoteReceiveOnly);

    /// <summary>
    /// Whether a sender's drawing reaches a recipient. A runway pick is for ATC, so it reaches a recipient on its channel
    /// whatever the pilot broadcasts: pilots stay off the ATC channel, where their drawings would clutter it. A runway in
    /// use is for pilots, so it reaches every teammate from a controller broadcasting its channel, whatever the
    /// teammate lists. An emergency status reaches every teammate, since anyone may have a track on the pilot.
    /// </summary>
    public static bool CanSend(MapShape shape, IReadOnlyList<string> senderBroadcast,
        IReadOnlyList<string> recipientBroadcast, IReadOnlyList<string> recipientReceiveOnly) =>
        shape switch
        {
            EmergencyStatus => true,
            RunwayPick => CanReceive(shape.Channel, recipientBroadcast, recipientReceiveOnly),
            RunwayInUse => Contains(senderBroadcast, shape.Channel),
            _ => CanSend(shape.Channel, senderBroadcast, recipientBroadcast, recipientReceiveOnly),
        };

    public static bool CanReceive(string channel, IReadOnlyList<string> broadcast,
        IReadOnlyList<string> receiveOnly) => Contains(broadcast, channel) || Contains(receiveOnly, channel);

    public static bool CanDisplay(MapShape shape, IReadOnlyList<string> broadcast, IReadOnlyList<string> receiveOnly) =>
        shape is EmergencyStatus or RunwayPick or RunwayInUse ||
        CanReceive(shape.Channel, DrawingChannels.ExplicitBroadcast(broadcast), receiveOnly);

    public static bool CanCollaborate(string channel, IReadOnlyList<string> localBroadcast,
        IReadOnlyList<string> remoteBroadcast) =>
        Contains(DrawingChannels.ExplicitBroadcast(localBroadcast), channel) && Contains(remoteBroadcast, channel);

    private static bool Contains(IReadOnlyList<string> names, string name)
    {
        for (var i = 0; i < names.Count; i++) if (names[i] == name) return true;
        return false;
    }
}
