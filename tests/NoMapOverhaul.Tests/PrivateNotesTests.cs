using System.Numerics;
using System.Text;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.MapTools.Runway;
using NoMapOverhaul.MapTools.Text;
using NoMapOverhaul.Sharing;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class PrivateNotesTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("the tenth shortcut selects private notes only when no tenth channel occupies it", Slot),
        ("a shared channel matching the player name never includes private notes", SameName),
        ("private drawings stay out of every packet through history, team changes and sharing restarts", Packets),
        ("recolour and history rewrites preserve a private drawing's destination", Replacement),
    };

    private const string Player = "localpilot";
    private const string Secret = "private-note-12345";
    private static readonly ShapeColor Green = new(40, 200, 60);
    private static readonly ShapeColor Amber = new(243, 176, 50);
    private static TextNote Note(string text) => new(new MapPoint(Vector2.Zero), 0, text, Green);

    private static void Slot()
    {
        var channels = new DrawingChannels();
        var key = MapKey.Channels[9];
        Expect(key.Id == 5662 && key.OldSetting == "ChannelKey10" && key.DefaultKey == '0' && key.Shift, "saved binding");
        Expect(channels.TrySelectSlot(9) && channels.PrivateSelected && channels.Destination == "", "no broadcast needed");
        var ten = Enumerable.Range(1, 10).Select(i => "channel" + i).ToArray();
        Expect(channels.TryConfigure(string.Join(",", ten), out var error), error);
        Expect(!channels.PrivateSlotAvailable && channels.PrivateSelected, "filling the list cannot silently start sending");
        Expect(channels.TrySelectSlot(9) && channels.Destination == "channel10" && !channels.PrivateSelected, "explicit tenth slot");
        Expect(channels.Names.SequenceEqual(ten), "all existing channels stay put");
        Expect(channels.TryConfigure(string.Join(",", ten.Take(9)), out error), error);
        Expect(channels.PrivateSlotAvailable && channels.TrySelectSlot(9) && channels.PrivateSelected, "freeing a slot brings back notes");
        Expect(channels.TryStep(-1) && channels.Destination == "channel9", "step back to a shared channel");
    }

    private static void Select(ShapeStore store, DrawingChannels channels, int slot)
    {
        Expect(channels.TrySelectSlot(slot), "shortcut selected");
        store.DrawingChannel = channels.Destination;
        store.DrawingPrivate = channels.PrivateSelected;
    }

    private static void SameName()
    {
        var channels = new DrawingChannels();
        Expect(channels.TryConfigure(Player, out var error), error);
        var store = new ShapeStore();
        Select(store, channels, 9);
        var note = Note(Secret);
        Expect(store.Add(note), "write private note");
        Select(store, channels, 0);
        var shared = Note("ordinary");
        Expect(store.Add(shared) && store.Outgoing.Single() == shared, "the typed channel is separate");
        ExpectText(shared.Channel, Player);
        Expect(note.IsPrivate && note.Channel == "" && !SharedShapeVisibility.CanShare(note), "no channel name on private drawings");
        Expect(!ChannelRouting.CanSend(note, channels.Names, channels.Names, Array.Empty<string>()), "the same name grants no access");
        var copy = VerifyPackets(channels, store, new SharedMissionEpoch(1, 1, 7), checkName: false);
        ExpectText(((TextNote)copy.Shapes.Single()).Text, "ordinary");
    }

    private static void Packets()
    {
        var channels = new DrawingChannels();
        Expect(channels.TryConfigure("public", out var error), error);
        var store = new ShapeStore();
        Select(store, channels, 0);
        Expect(store.Add(Note("public-note")), "ordinary drawing");
        var before = store.Outgoing;
        Select(store, channels, 9);
        var note = Note(Secret);
        var strip = new ForwardRunway(Vector2.Zero, new Vector2(500, 500), Amber, ForwardRunway.NewId(store));
        Expect(store.Add(note) && store.Add(strip), "private drawings");
        Expect(ReferenceEquals(store.Outgoing, before) && strip.IsPrivate && strip.Channel.Length == 0,
            "no snapshot change or shareable runway key");
        var epoch = new SharedMissionEpoch(1, 1, 7);
        Expect(VerifyPackets(channels, store, epoch).Shapes.Length == 1, "ordinary drawing only");
        Expect(store.Undo(), "undo runway");
        VerifyPackets(channels, store, epoch);
        Expect(store.Redo(), "redo runway");
        VerifyPackets(channels, store, epoch);
        var saved = store.Save();
        store.Reset();
        store.Restore(saved);
        VerifyPackets(channels, store, epoch);
        Expect(store.Undo(), "leave the runway in redo");
        store.KeepLocal();
        var other = new SharedMissionEpoch(1, 1, 8);
        Expect(VerifyPackets(channels, store, other).Shapes.Length == 0, "no old team drawings");
        Expect(store.Redo() && store.Shapes.Last().IsPrivate, "private drawing from old side stays private");
        VerifyPackets(channels, store, other);
    }

    private static DrawingPacket VerifyPackets(DrawingChannels channels, ShapeStore store, SharedMissionEpoch epoch, bool checkName = true)
    {
        var subscriptions = new ChannelSubscriptions();
        subscriptions.Advertise(Array.Empty<string>(), Array.Empty<string>());
        subscriptions.Advertise(channels.Names, new[] { "listen" });
        var local = new DrawingPeer(epoch, subscriptions.AdvertisedReceive, subscriptions.AdvertisedBroadcast);
        var remote = new DrawingPeer(epoch, Array.Empty<string>(), channels.Names);
        DrawingPacket RoundTrip(DrawingPacket packet)
        {
            Expect(DrawingProtocol.TryEncode(packet, out var bytes), $"encode {packet.Kind}");
            Expect(bytes.AsSpan().IndexOf(Encoding.UTF8.GetBytes(Secret)) < 0, $"note in {packet.Kind}");
            if (checkName) Expect(bytes.AsSpan().IndexOf(Encoding.UTF8.GetBytes(Player)) < 0, $"name in {packet.Kind}");
            Expect(DrawingProtocol.TryDecode(bytes, out var decoded), $"decode {packet.Kind}");
            return decoded!;
        }
        var hello = RoundTrip(local.CreateHello());
        Expect(remote.Receive(hello, out var response, out _) && response != null, "remote accepts hello");
        Expect(local.Receive(response!, out var ack, out _) && ack != null, "local accepts response");
        Expect(remote.Receive(RoundTrip(ack!), out _, out _) && remote.IsReady, "remote receives acknowledgement");
        Expect(remote.RemoteBroadcastChannels.SequenceEqual(channels.Names) && remote.RemoteChannels.Single() == "listen",
            "advertised lists have exactly their configured slots");
        var send = store.Outgoing.Where(shape => SharedShapeVisibility.CanShare(shape) &&
            subscriptions.CanSend(shape, channels.Names, local.RemoteBroadcastChannels, local.RemoteChannels)).ToArray();
        DrawingPacket Snapshot(MapShape[] shapes) => new(DrawingPacketKind.Snapshot, epoch, local.LocalSession, remote.LocalSession,
            1, Array.Empty<string>(), shapes);
        var snapshot = RoundTrip(Snapshot(send));
        Expect(snapshot.Shapes.All(shape => shape is TextNote note && note.Text != Secret), "no private drawing or strip");
        var erase = new DrawingPacket(DrawingPacketKind.DeleteRequest, epoch, local.LocalSession, remote.LocalSession,
            1, Array.Empty<string>(), Array.Empty<MapShape>(), targetShapeId: 500, targetChannel: channels.Names[0]);
        ExpectText(RoundTrip(erase).TargetChannel, channels.Names[0]);
        foreach (var item in store.Shapes.Where(shape => shape.IsPrivate))
        {
            Expect(!DrawingProtocol.TryEncode(Snapshot(new[] { item }), out _), "invalid private snapshot rejected");
            var request = new DrawingPacket(DrawingPacketKind.DeleteRequest, epoch, local.LocalSession, remote.LocalSession,
                2, Array.Empty<string>(), Array.Empty<MapShape>(), targetShapeId: item.Id, targetChannel: item.Channel);
            Expect(!DrawingProtocol.TryEncode(request, out _), "private erase cannot be encoded");
        }
        return snapshot;
    }

    private static void Replacement()
    {
        var store = new ShapeStore { DrawingPrivate = true };
        var note = Note(Secret);
        Expect(store.Add(note), "private note");
        store.DrawingPrivate = false;
        store.DrawingChannel = "public";
        Expect(store.Replace(note, note.WithColor(Amber)), "explicit recolour");
        Expect(store.Shapes.Single().IsPrivate && store.Shapes.Single().Color == Amber && store.Outgoing.Count == 0,
            "replacement keeps its privacy");
        Expect(store.Undo() && store.Shapes.Single().IsPrivate && store.Shapes.Single().Color == Green, "private undo");
        Expect(store.Redo() && store.Outgoing.Count == 0, "private redo");
        store.RewriteAll(shape => shape.WithColor(Green));
        Expect(store.Shapes.Single().IsPrivate && store.Outgoing.Count == 0, "history rewrite preserves privacy");
    }
}
