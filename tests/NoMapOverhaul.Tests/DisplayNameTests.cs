using NoMapOverhaul.MapTools;
using NoMapOverhaul.Sharing;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>Teammates' self-chosen names: what a name may hold, how it travels, and which ones other text may show.</summary>
internal static class DisplayNameTests
{
    private const string Larp = "Baanish | Reaper 5-1";
    private static readonly string Forty = "Forty characters is (just) [this] #1/2.x";

    public static readonly (string Name, Action Test)[] All =
    {
        ("a display name is up to 40 plain characters with nothing that formats text", Characters),
        ("a display name travels in its own packet, whose length and text are checked", Wire),
        ("a display name goes only to a paired build that asks for names", OnlyToNewBuilds),
        ("a display name is refreshed, replaced, withdrawn at once and expires on its own", Lifetime),
        ("a display name from another session, mission or replay is refused", Refusals),
        ("a typed display name counts after two seconds, and clearing it counts at once", Typing),
        ("a display name that matches another player's Steam name, alias or display name gives way to the Steam name", Taken),
        ("a player the user gave an alias keeps it over the name they chose", Aliased),
        ("shared display names change once per announcement and only when they differ", Announcements),
        ("the chat filter runs again only when the name or the setting changes", Filtering),
    };

    private static readonly SharedMissionEpoch Epoch = new(42, 100.25, 7);
    private static DrawingPeer Peer() => new(Epoch, Array.Empty<string>());

    private static void Connect(DrawingPeer first, DrawingPeer second)
    {
        Expect(second.Receive(first.CreateHello(), out var reply, out _), "hello");
        Expect(first.Receive(reply!, out var confirm, out _), "acknowledged");
        Expect(second.Receive(confirm!, out var last, out _), "confirmed");
        if (last != null) first.Receive(last, out _, out _);
        Expect(first.IsReady && second.IsReady, "paired");
    }

    private static void Characters()
    {
        Expect(Forty.Length == 40, "the longest name");
        foreach (var good in new[] { "", "A", Larp, Forty, "O'Neil_7", "[VMF-1] (Lead)" }) Expect(PeerDisplayName.IsValid(good), good);
        foreach (var bad in new[] { " A", "A ", " ", Forty + "x", "<b>A", "A>", "a\nb", "a\tb", "a\u0001b", "a\"b", "a\\b", "a*b", "\u00e9", "\u202Eab" })
            Expect(!PeerDisplayName.IsValid(bad), "refused: " + bad);
    }

    private static void Wire()
    {
        DrawingPacket Packet(string name, uint sequence = 1) => new(DrawingPacketKind.DisplayName, Epoch, Guid.NewGuid(), Guid.NewGuid(),
            sequence, Array.Empty<string>(), Array.Empty<MapShape>(), displayName: name);
        foreach (var name in new[] { "", "A", Larp, Forty })
        {
            Expect(DrawingProtocol.TryEncode(Packet(name), out var bytes), "encode");
            Expect(bytes[4] == 11 && bytes[5] == 5 && bytes.Length == DrawingProtocol.HeaderBytes + 2 + name.Length, "layout");
            Expect(DrawingProtocol.TryDecode(bytes, out var decoded) && decoded!.DisplayName == name, "round trip");
            Expect(!DrawingProtocol.TryDecode(bytes[..^1], out _) && !DrawingProtocol.TryDecode(bytes.Append((byte)0).ToArray(), out _),
                "exact length");
            if (name.Length == 0) continue;
            bytes[^1] = (byte)'<';
            Expect(!DrawingProtocol.TryDecode(bytes, out _), "a tag character is malformed");
        }

        Expect(!DrawingProtocol.TryEncode(Packet(Forty + "x"), out _) && !DrawingProtocol.TryEncode(Packet("A", 0), out _),
            "too long, and no sequence");
    }

    private static void OnlyToNewBuilds()
    {
        var peer = Peer();
        Expect(peer.NameUpdate(Larp, 0) == null, "nothing before pairing");
        var released = Guid.NewGuid();
        DrawingPacket From(DrawingPacketKind kind, Guid recipient) => new(kind, Epoch, released, recipient, 0,
            Array.Empty<string>(), Array.Empty<MapShape>());
        Expect(peer.Receive(From(DrawingPacketKind.Hello, Guid.Empty), out _, out _) &&
            peer.Receive(From(DrawingPacketKind.Acknowledgement, peer.LocalSession), out _, out _) && peer.IsReady, "pairs with an older release");
        for (var now = 0; now < 60; now++) Expect(peer.NameUpdate(Larp, now) == null, "and never sends it a name");
        var other = Peer();
        Expect(peer.Receive(other.CreateHello(), out _, out _), "the teammate restarts on a new build");
        Expect(other.Receive(peer.CreateHello(), out var ack, out _) && peer.Receive(ack!, out _, out _) && peer.IsReady &&
            peer.NameUpdate(Larp, 60)?.DisplayName == Larp, "which gets the name");
    }

    private static void Lifetime()
    {
        var sender = Peer();
        var receiver = Peer();
        Connect(sender, receiver);
        bool Send(string name, double now)
        {
            if (sender.NameUpdate(name, now) is not { } update) return false;
            sender.Names.Published(name, now);
            Expect(receiver.ReceiveName(update, now), "accepted");
            return true;
        }

        Expect(!Send("", 0), "nothing to withdraw");
        Expect(Send(Larp, 0) && receiver.Names.Current(0) == Larp, "sent");
        Expect(!Send(Larp, 4.9) && Send(Larp, 5), "refreshed every five seconds");
        Expect(receiver.Names.Current(19.9) == Larp && receiver.Names.Current(20) == null, "expires 15 seconds after the last");
        Expect(Send("Viper 1", 21) && receiver.Names.Current(21) == "Viper 1", "replaced");
        Expect(Send("", 21.2) && receiver.Names.Current(21.2) == null && !Send("", 30), "withdrawn once, at once");
    }

    private static void Refusals()
    {
        var sender = Peer();
        var receiver = Peer();
        Connect(sender, receiver);
        var update = sender.NameUpdate("A", 0)!;
        DrawingPacket With(SharedMissionEpoch? epoch = null, Guid? from = null, Guid? to = null) => new(update.Kind, epoch ?? update.Epoch,
            from ?? update.SenderSession, to ?? update.RecipientSession, update.Sequence, Array.Empty<string>(), Array.Empty<MapShape>(),
            displayName: update.DisplayName);
        Expect(!receiver.ReceiveName(With(epoch: new SharedMissionEpoch(42, 100.25, 8)), 0) && !receiver.ReceiveName(With(from: Guid.NewGuid()), 0) &&
            !receiver.ReceiveName(With(to: Guid.NewGuid()), 0), "another team, sender or session");
        Expect(receiver.ReceiveName(update, 0) && !receiver.ReceiveName(update, 1), "a replay");
        Expect(receiver.Receive(Peer().CreateHello(), out _, out _) && receiver.Names.Current(1) == null, "a new session starts without a name");
    }

    private static void Typing()
    {
        var typed = new TypedDisplayName();
        ExpectText(typed.Settled("Vip", 0), "");
        ExpectText(typed.Settled("Viper 1", 1), "");
        ExpectText(typed.Settled(" Viper 1 ", 2.9), "");
        ExpectText(typed.Settled("Viper 1", 3), "Viper 1");
        ExpectText(typed.Settled("Viper 12", 4), "Viper 1");
        ExpectText(typed.Settled("Viper 12", 6), "Viper 12");
        ExpectText(typed.Settled("Viper <2", 7), "");
        ExpectText(typed.Settled("Viper 12", 8), "");
        ExpectText(typed.Settled("Viper 12", 10), "Viper 12");
        ExpectText(typed.Settled("", 10.2), "");
        ExpectText(typed.Settled("Viper 1", 11), "");
        ExpectText(typed.Settled("Viper 1", 13), "Viper 1");
        typed.Clear();
        ExpectText(typed.Settled("Goose 2", 30), "");
        ExpectText(typed.Settled("Goose 2", 32), "Goose 2");
    }

    private static DisplayNameRules Rules((ulong Id, string? Account, string? Game)[] players, params (ulong Id, string Name)[] chosen)
    {
        var rules = new DisplayNameRules();
        foreach (var (id, name) in chosen) rules.Choose(id, name, name.Replace("bad", "***").Replace("sad", "***"));
        foreach (var (id, account, game) in players) rules.AddPlayer(id, account, game);
        rules.Settle();
        return rules;
    }

    private static void Taken()
    {
        var players = new (ulong, string?, string?)[] { (1, " Maverick ", " Maverick "), (2, "Goose", "Goose"), (3, "Iceman", "My friend") };
        ExpectText(Rules(players, (2, Larp)).NameFor(2)!, Larp);
        Expect(Rules(players, (2, Larp)).NameFor(1) == null, "nobody else gets it");
        Expect(Rules(players, (2, "maverick")).NameFor(2) == null, "another's Steam name, whatever its case");
        Expect(Rules(players, (2, "Iceman")).NameFor(2) == null && Rules(players, (2, "My friend")).NameFor(2) == null,
            "an aliased player's Steam name and their alias");
        ExpectText(Rules(players, (2, "GOOSE")).NameFor(2)!, "GOOSE");
        var same = Rules(players, (1, "Viper 1"), (2, "VIPER 1"));
        Expect(same.NameFor(1) == null && same.NameFor(2) == null, "two players with one name both fall back");
        var masked = Rules(players, (1, "bad 1"), (2, "sad 1"));
        Expect(masked.NameFor(1) == null && masked.NameFor(2) == null, "and so do two the chat filter masks alike");
        ExpectText(Rules(players, (1, "bad 1"), (2, Larp)).NameFor(1)!, "*** 1");
        var rules = Rules(players, (1, "Viper 1"));
        rules.Clear();
        Expect(!rules.AnyChosen && rules.NameFor(1) == null, "cleared for the next tick");
    }

    private static void Aliased()
    {
        var players = new (ulong, string?, string?)[] { (1, "Maverick", "My wingman"), (2, "Goose", "Goose"), (3, null, null) };
        var rules = Rules(players, (1, "Viper 1"), (2, "Viper 1"), (3, "Viper 3"));
        Expect(rules.NameFor(1) == null, "the alias stays");
        ExpectText(rules.NameFor(2)!, "Viper 1");
        Expect(rules.NameFor(3) == null, "no Steam name yet");
    }

    private static void Announcements()
    {
        SharedDisplayNames.Clear();
        SharedDisplayNames.Announce(_ => { });
        var raised = 0;
        var failures = 0;
        void Broken() => throw new InvalidOperationException();
        void Listen()
        {
            raised++;
            Expect(raised != 1 || SharedDisplayNames.Get(1) == "A" && SharedDisplayNames.Get(2) == "B", "raised after every change");
        }

        SharedDisplayNames.Changed += Broken;
        SharedDisplayNames.Changed += Listen;
        try
        {
            void Announce() => SharedDisplayNames.Announce(_ => failures++);
            Announce();
            SharedDisplayNames.Set(1, "A");
            SharedDisplayNames.Set(2, "B");
            Announce();
            var version = SharedDisplayNames.Version;
            SharedDisplayNames.Set(1, "A");
            SharedDisplayNames.Set(3, null);
            Announce();
            Expect(raised == 1 && failures == 1 && version == SharedDisplayNames.Version, "one batch, a broken listener passed over, no change for the same name");
            SharedDisplayNames.Clear();
            Announce();
            SharedDisplayNames.Clear();
            Announce();
            Expect(raised == 2 && SharedDisplayNames.Get(1) == null && !SharedDisplayNames.Any, "the end of a session");
        }
        finally
        {
            SharedDisplayNames.Changed -= Broken;
            SharedDisplayNames.Changed -= Listen;
        }
    }

    private static void Filtering()
    {
        var runs = 0;
        string Filter(string name) { runs++; return name.Replace("bad", "***"); }
        var name = new DrawingPeerState.FilteredName();
        ExpectText(name.Of("bad 1", true, Filter), "*** 1");
        name.Of("bad 1", true, Filter);
        Expect(runs == 1, "once for one name");
        name.Of("bad 1", false, Filter);
        name.Of("bad 2", false, Filter);
        Expect(runs == 3, "again for the setting and for a new name");
    }
}
