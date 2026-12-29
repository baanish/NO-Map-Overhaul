using NoMapOverhaul.MapTools;
using NoMapOverhaul.MapTools.Runway;
using NoMapOverhaul.MapTools.Text;
using NoMapOverhaul.Sharing;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class ChannelDirectoryTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("the directory counts paired broadcasters, never listeners or blocked players", Broadcasters),
        ("directory rows expire on a side change, departure or restart", LiveSide),
        ("directory names stay on one line and preserve whole characters", Names),
        ("Receive, Broadcast and Leave update only their own channel in both active and draft lists", Actions),
        ("directory buttons respect both lists' limits and pending edits", Limits),
        ("a pending change only sends on channels in both the active and advertised lists", DuringChanges),
        ("five quick clicks send the final subscriptions in one pairing", QuickChanges),
        ("a known teammate retries past the two-session window", FullWindow),
        ("undoing a subscription before it settles needs no new pairing", NoChange),
    };

    private static readonly SharedMissionEpoch Epoch = new(1, 2, 3);
    private static readonly string[] Empty = Array.Empty<string>();

    private static DrawingPacket Reply(DrawingPeer peer, DrawingPacket packet)
    {
        Expect(DrawingProtocol.TryEncode(packet, out var bytes), "encode handshake");
        Expect(DrawingProtocol.TryDecode(bytes, out var copy), "decode handshake");
        Expect(peer.Receive(copy!, out var reply, out _) && reply != null, "expected a handshake reply");
        return reply!;
    }

    private static void Pair(DrawingPeer local, DrawingPeer remote)
    {
        var ack = Reply(remote, local.CreateHello());
        var confirmation = Reply(local, ack);
        Expect(remote.Receive(confirmation, out _, out _) && local.IsReady && remote.IsReady, "pairing completed");
    }

    private static DrawingPeerState Paired(params string[] broadcasts)
    {
        var state = new DrawingPeerState(Epoch, Empty, new[] { "local" });
        Pair(state.Protocol, new DrawingPeer(Epoch, new[] { "listener" }, broadcasts));
        return state;
    }

    private static void Broadcasters()
    {
        var received = new ReceivedDrawings();
        var directory = new ChannelDirectory(_ => true, received, id => id == 1 ? "Zulu" : "Alpha");
        var peers = new Dictionary<ulong, DrawingPeerState>
        {
            [1] = Paired("flight", "guard"), [2] = Paired("flight"), [3] = Paired(),
            [4] = new(Epoch, Empty, new[] { "unpaired" })
        };
        var rows = directory.Read(peers);
        ExpectText(string.Join(",", rows.Select(row => row.Channel)), "flight,guard");
        Expect(rows[0].Count == 2 && rows[1].Count == 1, "count players on each channel");
        ExpectText(rows[0].Names, "Alpha, Zulu");
        Expect(ReferenceEquals(rows, directory.Read(peers)), "unchanged input reuses rows");
        received.SetBlocked(new ulong[] { 1 });
        var flight = directory.Read(peers).Single();
        Expect(flight.Channel == "flight" && flight.Count == 1 && flight.Names == "Alpha", "blocked-only channel hidden");
        received.SetBlocked(Array.Empty<ulong>());
        Expect(directory.Read(peers).Count == 2, "unblock restores the paired broadcaster");

        var legacy = new DrawingPeerState(Epoch, Empty, Empty);
        Pair(legacy.Protocol, new DrawingPeer(Epoch, new[] { "flight" }, new[] { "flight" }));
        rows = directory.Read(new Dictionary<ulong, DrawingPeerState> { [3] = legacy });
        ExpectText(rows.Single().Channel, "flight");
        ExpectText(legacy.Protocol.RemoteChannels.Single(), "flight");
    }

    private static void LiveSide()
    {
        var sameSide = true;
        var peers = new Dictionary<ulong, DrawingPeerState> { [1] = Paired("first") };
        var directory = new ChannelDirectory(_ => sameSide, new ReceivedDrawings(),
            _ => sameSide ? "Pilot" : throw new Exception("looked up an enemy name"));
        var clicked = directory.Read(peers).Single();
        sameSide = false;
        Expect(!directory.Read(peers).Contains(clicked), "cannot act on a row after switching sides");
        sameSide = true;
        Expect(!directory.Read(peers).Contains(clicked), "a new eligible player cannot inherit the old click");
        peers[1].Restart();
        Expect(directory.Read(peers).Count == 0, "no stale broadcasts while pairing");
        Pair(peers[1].Protocol, new DrawingPeer(Epoch, Empty, new[] { "second" }));
        var second = directory.Read(peers).Single();
        ExpectText(second.Channel, "second");
        directory.Clear();
        Expect(!directory.Read(peers).Contains(second), "a reset invalidates the old session's rows");
        peers.Clear();
        Expect(directory.Read(peers).Count == 0, "last broadcaster left");
    }

    private static void Names()
    {
        var name = "  \r\n\u202e";
        var directory = new ChannelDirectory(_ => true, new ReceivedDrawings(), _ => name);
        var peers = new Dictionary<ulong, DrawingPeerState> { [1] = Paired("flight") };
        ExpectText(directory.Read(peers).Single().Names, DrawingAuthor.UnknownName);
        name = "\rA\u2028B\u202eC";
        ExpectText(directory.Read(peers).Single().Names, "ABC");
        name = new string('a', 31) + "\U0001F600extra";
        ExpectText(directory.Read(peers).Single().Names, new string('a', 31));
    }

    private sealed class Editor
    {
        public readonly DrawingChannels Broadcast = new();
        public readonly DrawingChannels Receive = new();
        public readonly List<string> DraftBroadcast = new();
        public readonly List<string> DraftReceive = new();
        public readonly ChannelSubscriptions Changes = new();

        public Editor(string broadcast = "", string receive = "")
        {
            Expect(DrawingChannels.TryConfigurePair(Broadcast, Receive, broadcast, receive, out var error), error);
            DraftBroadcast.AddRange(Broadcast.Names);
            DraftReceive.AddRange(Receive.Names);
            Advertise();
        }

        public void Advertise() => Changes.Advertise(Broadcast.Names, Receive.Names);
        public bool Due(double now) => Changes.PairingDue(Broadcast.Names, Receive.Names, now);
        public ChannelAvailability Check(string channel, ChannelAction action) =>
            ChannelSubscriptions.Check(channel, action, Broadcast.Names, Receive.Names, DraftBroadcast, DraftReceive);
        public bool Click(string channel, ChannelAction action, double now = 0) =>
            Changes.TryChange(channel, action, Broadcast, Receive, DraftBroadcast, DraftReceive, now);
    }

    private static void Actions()
    {
        var editor = new Editor("one,two", "watch");
        Expect(editor.Broadcast.TrySelect(1), "select second channel");
        editor.DraftBroadcast.Remove("one");
        editor.DraftReceive.Add("draft");
        Expect(editor.Click("guard", ChannelAction.Receive), "receive");
        ExpectText(string.Join(",", editor.Receive.Names), "watch,guard");
        ExpectText(string.Join(",", editor.DraftReceive), "watch,draft,guard");
        Expect(editor.Click("guard", ChannelAction.Broadcast), "switch to broadcast");
        ExpectText(string.Join(",", editor.Broadcast.Names), "one,two,guard");
        ExpectText(string.Join(",", editor.DraftBroadcast), "two,guard");
        ExpectText(string.Join(",", editor.Receive.Names), "watch");
        ExpectText(editor.Broadcast.Selected, "two");
        Expect(editor.Click("guard", ChannelAction.Leave) && editor.Click("watch", ChannelAction.Leave), "leave either list");
        ExpectText(string.Join(",", editor.DraftReceive), "draft");
        ExpectText(string.Join(",", editor.Broadcast.Names), "one,two");
        ExpectText(string.Join(",", editor.DraftBroadcast), "two");
        var both = new Editor("guard", "guard");
        Expect(both.Click("guard", ChannelAction.Leave) && both.Receive.Names.Count + both.Broadcast.Names.Count == 0,
            "leaving an old duplicate removes it in both directions");
    }

    private static void Limits()
    {
        var ten = string.Join(",", Enumerable.Range(1, 10));
        var editor = new Editor(ten, ten);
        editor.DraftBroadcast.Remove("1");
        Expect(editor.Check("eleven", ChannelAction.Broadcast) == ChannelAvailability.Full &&
            editor.Check("eleven", ChannelAction.Receive) == ChannelAvailability.Full, "live capacity matters even after a draft removal");
        Expect(!editor.Click("eleven", ChannelAction.Broadcast) && !editor.Click("eleven", ChannelAction.Receive), "no overflow");
        Expect(editor.Check("1", ChannelAction.Leave) == ChannelAvailability.Edited && !editor.Click("1", ChannelAction.Leave),
            "leave cannot discard a pending change");
        Expect(editor.Receive.Names.Count == 10 && editor.Broadcast.Names.Count == 10 && !editor.Changes.Pending, "rejection is atomic");
        editor = new Editor();
        editor.DraftReceive.AddRange(ten.Split(','));
        Expect(editor.Check("guard", ChannelAction.Receive) == ChannelAvailability.Full, "no overflow in the draft");
        Expect(!editor.Click("<i>", ChannelAction.Broadcast) && editor.Click("guard", ChannelAction.Broadcast), "only canonical channels");
    }

    private static void DuringChanges()
    {
        var editor = new Editor("keep,leave");
        var peers = new[] { "keep", "leave", "add" };
        Expect(editor.Click("leave", ChannelAction.Leave) && editor.Click("add", ChannelAction.Broadcast), "change broadcast");
        bool Send(MapShape shape) => editor.Changes.CanSend(shape, editor.Broadcast.Names, peers, Empty);
        bool Show(MapShape shape) => ChannelRouting.CanReceive(shape, editor.Broadcast.Names, editor.Receive.Names);
        TextNote Note(string channel) => new(default, 0, "test", default) { Channel = channel };
        Expect(!Show(Note("leave")) && !Send(Note("leave")), "leaving takes effect immediately");
        Expect(Send(Note("keep")) && Show(Note("keep")), "unaffected drawings stay visible");
        Expect(!Send(Note("add")), "new channel waits for the handshake");
        var runway = new RunwayInUse("Field", 0, true, default);
        Expect(Send(runway) && Show(runway), "runways do not depend on drawing channels");
        editor.Advertise();
        Expect(Send(Note("add")), "new drawing joins after pairing");
    }

    private static void QuickChanges()
    {
        var editor = new Editor();
        var remote = new DrawingPeerState(Epoch, Empty, new[] { "one", "two", "three" });
        var original = new DrawingPeer(Epoch, Empty, Empty);
        Expect(remote.AllowHelloSession(original.LocalSession, 0), "initial session");
        Pair(original, remote.Protocol);
        var actions = new[] { ("one", ChannelAction.Receive), ("two", ChannelAction.Broadcast), ("one", ChannelAction.Broadcast),
            ("three", ChannelAction.Receive), ("two", ChannelAction.Leave) };
        for (var i = 0; i < actions.Length; i++)
        {
            var now = 1 + i * 0.75;
            Expect(editor.Click(actions[i].Item1, actions[i].Item2, now), "click accepted");
            Expect(!editor.Due(now + 0.74), "no intermediate session");
        }
        Expect(!editor.Due(5.24) && editor.Due(5.25), "one pairing after 1.25 seconds of quiet");
        editor.Advertise();
        var final = new DrawingPeer(Epoch, editor.Changes.AdvertisedReceive, editor.Changes.AdvertisedBroadcast);
        Expect(remote.AllowHelloSession(final.LocalSession, 5.25), "one slot still available");
        Pair(final, remote.Protocol);
        ExpectText(string.Join(",", remote.Protocol.RemoteBroadcastChannels), "one");
        ExpectText(string.Join(",", remote.Protocol.RemoteChannels), "three");
        Expect(!editor.Due(10) && remote.HelloSessionChanges == 2, "only initial and final pairing");
    }

    private static void FullWindow()
    {
        var remote = new DrawingPeerState(Epoch, Empty, Empty);
        Expect(remote.AllowHelloSession(Guid.NewGuid(), 0) && remote.AllowHelloSession(Guid.NewGuid(), 0.1), "old sessions");
        var discovery = new DrawingDiscovery();
        discovery.Begin(Epoch);
        discovery.Confirm(5);
        var local = new DrawingPeerState(Epoch, new[] { "guard" }, new[] { "flight" }, confirmed: discovery.IsConfirmed(5));
        for (var i = 0; i < 6; i++)
        {
            var now = 1 + 5 * i;
            Expect(local.TryHello(now) && !remote.AllowHelloSession(local.Protocol.LocalSession, now), "retry while window is full");
        }
        Expect(local.TryHello(31) && remote.AllowHelloSession(local.Protocol.LocalSession, 31), "retry when window opens");
        Pair(local.Protocol, remote.Protocol);
        ExpectText(remote.Protocol.RemoteChannels.Single(), "guard");
        ExpectText(remote.Protocol.RemoteBroadcastChannels.Single(), "flight");
    }

    private static void NoChange()
    {
        var editor = new Editor();
        Expect(editor.Click("flight", ChannelAction.Broadcast) && editor.Click("flight", ChannelAction.Leave, 1), "undo");
        Expect(!editor.Due(2.25) && !editor.Changes.Pending, "no session change");
        for (var i = 0; i < 5; i++) Expect(editor.Click($"c{i}", ChannelAction.Broadcast, 10 + i), "another click");
        Expect(editor.Due(15), "a continuous stream is published after five seconds");
    }
}
