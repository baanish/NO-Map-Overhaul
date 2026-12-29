using System.Collections.Generic;
using System.Linq;

namespace NoMapOverhaul.MapTools;

internal enum ChannelAction { Receive, Broadcast, Leave }
internal enum ChannelAvailability { Ready, Full, Edited, Unavailable }

internal sealed class ChannelSubscriptions
{
    private double _deadline;
    private double _settled;

    public IReadOnlyList<string> AdvertisedBroadcast { get; private set; } = System.Array.Empty<string>();
    public IReadOnlyList<string> AdvertisedReceive { get; private set; } = System.Array.Empty<string>();
    public bool Pending => _deadline != 0;

    public void Advertise(IReadOnlyList<string> broadcast, IReadOnlyList<string> receive)
    {
        AdvertisedBroadcast = broadcast;
        AdvertisedReceive = receive;
        _deadline = _settled = 0;
    }

    public bool PairingDue(IReadOnlyList<string> broadcast, IReadOnlyList<string> receive, double now)
    {
        if (ReferenceEquals(AdvertisedBroadcast, broadcast) && ReferenceEquals(AdvertisedReceive, receive)) return false;
        if (!Pending) return true;
        if (now < _deadline && now < _settled) return false;
        if (!AdvertisedBroadcast.SequenceEqual(broadcast) || !AdvertisedReceive.SequenceEqual(receive)) return true;
        Advertise(broadcast, receive);
        return false;
    }

    public bool CanSend(MapShape shape, IReadOnlyList<string> broadcast, IReadOnlyList<string> remoteBroadcast,
        IReadOnlyList<string> remoteReceive) =>
        ChannelRouting.CanSend(shape, broadcast, remoteBroadcast, remoteReceive) &&
        (!Pending || ChannelRouting.CanSend(shape, AdvertisedBroadcast, remoteBroadcast, remoteReceive));

    public static ChannelAvailability Check(string channel, ChannelAction action, IReadOnlyList<string> broadcast,
        IReadOnlyList<string> receive, IReadOnlyList<string> draftBroadcast, IReadOnlyList<string> draftReceive)
    {
        if (!DrawingChannels.IsCanonicalName(channel)) return ChannelAvailability.Unavailable;
        var sends = broadcast.Contains(channel);
        var listens = receive.Contains(channel);
        if (draftBroadcast.Contains(channel) != sends || draftReceive.Contains(channel) != listens)
            return ChannelAvailability.Edited;
        if (action == ChannelAction.Leave)
            return sends || listens ? ChannelAvailability.Ready : ChannelAvailability.Unavailable;
        if (sends || (action == ChannelAction.Receive && listens)) return ChannelAvailability.Unavailable;
        var full = action == ChannelAction.Broadcast
            ? broadcast.Count >= DrawingChannels.MaxChannels || draftBroadcast.Count >= DrawingChannels.MaxChannels
            : receive.Count >= DrawingChannels.MaxChannels || draftReceive.Count >= DrawingChannels.MaxChannels;
        return full ? ChannelAvailability.Full : ChannelAvailability.Ready;
    }

    public bool TryChange(string channel, ChannelAction action, DrawingChannels broadcast, DrawingChannels receive,
        List<string> draftBroadcast, List<string> draftReceive, double now)
    {
        if (Check(channel, action, broadcast.Names, receive.Names, draftBroadcast, draftReceive) != ChannelAvailability.Ready)
            return false;
        var nextBroadcast = new List<string>(broadcast.Names);
        var nextReceive = new List<string>(receive.Names);
        Change(nextBroadcast, nextReceive);
        if (!DrawingChannels.TryConfigurePair(broadcast, receive, string.Join(",", nextBroadcast), string.Join(",", nextReceive), out _))
            return false;
        Change(draftBroadcast, draftReceive);
        if (!Pending) _deadline = now + 5;
        _settled = now + 1.25;
        return true;

        void Change(List<string> sends, List<string> listens)
        {
            sends.Remove(channel);
            listens.Remove(channel);
            if (action == ChannelAction.Broadcast) sends.Add(channel);
            if (action == ChannelAction.Receive) listens.Add(channel);
        }
    }
}
