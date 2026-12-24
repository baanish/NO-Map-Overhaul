using System.Numerics;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.MapTools.Runway;
using NoMapOverhaul.Runways;
using NoMapOverhaul.Sharing;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class LandingQueueTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("landing queue: alone, the slot is the one the player picks", Alone),
        ("landing queue: pilots take the first free slot and keep it when one ahead leaves", FirstFree),
        ("landing queue: a click on Slot steps over taken slots and works at any time", SlotClicks),
        ("landing queue: pilots who join at once end on the same order, the earlier ticket first", JoinAtOnce),
        ("landing queue: a pilot who joined without hearing the others gives way to them", BlindJoin),
        ("landing queue: a pilot joins when sharing starts, behind those already in line, and a lost connection keeps the slot", SharingStarts),
        ("landing queue: pilots past the fourth wait on slots of their own and move up in order", Waiting),
        ("landing queue: a waiting pilot takes a slot only once it has looked free for 20 seconds", WaitingThroughRestart),
        ("landing queue: a new runway end or aircraft joins afresh", NewLine),
        ("landing queue: a pilot outside the queue is avoided but never moves anyone", OutsideQueue),
        ("landing queue: the order names each pilot by slot and cuts long names", OrderText),
        ("landing queue: a pick carries its ticket and a blocked pilot still holds a slot", TicketOnPick),
        ("landing queue: each later slot breaks 900 m later, and outside the queue none does", LaterBreaks),
    };

    /// <summary>One pilot's game: their queue, what the Runway tool shows, and the picks that have reached it.</summary>
    private sealed class Pilot
    {
        public Pilot(uint aircraft) => Aircraft = aircraft;

        public uint Aircraft { get; }
        public LandingQueue Queue { get; } = new();
        public int Requested { get; set; } = 1;
        public string Airbase { get; set; } = "Sandrift";
        public bool Sharing { get; set; } = true;
        public Dictionary<uint, (string Airbase, LandingQueue.Entry Entry)> Heard { get; } = new();
        public int Slot => Queue.Slot;

        public void Refresh(int now)
        {
            Queue.Update(Sharing, (Aircraft, Airbase, 0, false), Requested, Heard.Values.Where(h => h.Airbase == Airbase).Select(h => h.Entry).ToList(), now);
            if (Queue.Slot > 0) Requested = Queue.Slot;
        }

        public void Leave()
        {
            Queue.Leave();
            Requested = 1;
        }
    }

    private static void Exchange(params Pilot[] pilots)
    {
        foreach (var to in pilots)
        {
            to.Heard.Clear();
            foreach (var from in pilots)
            {
                if (from != to && from.Slot > 0)
                {
                    to.Heard[from.Aircraft] = (from.Airbase, new LandingQueue.Entry(from.Aircraft, from.Slot, from.Queue.Ticket));
                }
            }
        }
    }

    private static void Settle(ref int now, params Pilot[] pilots)
    {
        for (var i = 0; i < 56; i++)
        {
            Exchange(pilots);
            now += 5;
            foreach (var pilot in pilots)
            {
                if (pilot.Slot > 0) pilot.Refresh(now);
            }
        }
    }

    private static string Slots(params Pilot[] pilots) => string.Join(" ", pilots.Select(p => p.Slot));

    private static void Alone()
    {
        var pilot = new Pilot(1);
        pilot.Refresh(1);
        Expect(pilot.Slot == 1, "expected slot 1 for a new target");
        foreach (var next in new[] { 2, 3, 4, 1, 2 })
        {
            pilot.Requested = pilot.Slot % ApproachPattern.SlotCount + 1;
            pilot.Refresh(1);
            Expect(pilot.Slot == next, $"expected every click to step, to {next}, got {pilot.Slot}");
        }

        pilot.Refresh(99);
        Expect(pilot.Slot == 2 && pilot.Queue.Ticket == 1, "expected nothing to move without a click");
    }

    private static void FirstFree()
    {
        var now = 0;
        var pilots = new[] { new Pilot(4), new Pilot(3), new Pilot(2), new Pilot(1) };
        foreach (var pilot in pilots)
        {
            Exchange(pilots);
            pilot.Refresh(++now);
        }

        Settle(ref now, pilots);
        Expect(Slots(pilots) == "1 2 3 4", $"expected join order, whatever the aircraft IDs, got {Slots(pilots)}");
        pilots[1].Leave();
        Settle(ref now, pilots);
        Expect(Slots(pilots) == "1 0 3 4", $"expected no pattern to move when a pilot leaves, got {Slots(pilots)}");
        pilots[1].Refresh(++now);
        Settle(ref now, pilots);
        Expect(Slots(pilots) == "1 2 3 4", $"expected the next pilot to take the gap, got {Slots(pilots)}");
    }

    private static void SlotClicks()
    {
        var now = 1;
        var (a, b, c) = (new Pilot(1), new Pilot(2), new Pilot(3));
        foreach (var pilot in new[] { a, b, c })
        {
            Exchange(a, b, c);
            pilot.Refresh(++now);
        }

        Settle(ref now, a, b, c);
        a.Requested = 2;
        a.Refresh(++now);
        Expect(a.Slot == 4, $"expected the click to step over slots 2 and 3, got {a.Slot}");
        Settle(ref now, a, b, c);
        b.Leave();
        c.Leave();
        Settle(ref now, a, b, c);
        a.Requested = 1;
        a.Refresh(++now);
        Expect(a.Slot == 1, "expected a click back to slot 1 to count once the others left");

        var d = new Pilot(4);
        b.Refresh(++now);
        Exchange(a, b, c, d);
        c.Refresh(++now);
        Exchange(a, b, c, d);
        d.Refresh(++now);
        Settle(ref now, a, b, c, d);
        var ticket = b.Queue.Ticket;
        b.Requested = b.Slot % ApproachPattern.SlotCount + 1;
        var before = b.Slot;
        b.Refresh(++now);
        Expect(b.Slot == before && b.Queue.Ticket == ticket, "expected a click with every slot taken to keep the slot and its ticket");
    }

    private static void JoinAtOnce()
    {
        var now = 10;
        var pilots = new[] { new Pilot(9), new Pilot(7), new Pilot(8), new Pilot(5) };
        pilots[0].Refresh(3);
        pilots[1].Refresh(4);
        pilots[2].Refresh(4);
        pilots[3].Refresh(5);
        Expect(Slots(pilots) == "1 1 1 1", "expected everyone on slot 1 before hearing from each other");
        Settle(ref now, pilots);
        Expect(pilots[0].Slot == 1, "expected the earliest ticket to keep the slot");
        Expect(pilots.Select(p => p.Slot).OrderBy(s => s).SequenceEqual(new[] { 1, 2, 3, 4 }), $"expected four slots, got {Slots(pilots)}");

        var (a, b) = (new Pilot(2), new Pilot(1));
        a.Refresh(6);
        b.Refresh(6);
        Settle(ref now, a, b);
        Expect(Slots(a, b) == "2 1", "expected the lower aircraft ID to settle equal tickets");
    }

    private static void BlindJoin()
    {
        var now = 100;
        var (first, late) = (new Pilot(50), new Pilot(1));
        first.Refresh(100);
        late.Refresh(400);
        Settle(ref now, first, late);
        Expect(Slots(first, late) == "1 2", "expected the pilot already there to keep the slot over a lower aircraft ID");

        late.Heard.Clear();
        first.Heard.Clear();
        late.Refresh(500);
        first.Refresh(500);
        Expect(Slots(first, late) == "1 2", "expected both to keep their slots through a dropped connection");
    }

    private static void SharingStarts()
    {
        var (a, b) = (new Pilot(1) { Sharing = false }, new Pilot(2));
        a.Refresh(100);
        Expect(a.Slot == 0 && a.Requested == 1, "expected no place in line with sharing off");
        b.Refresh(400);
        a.Sharing = true;
        a.Refresh(800);
        Expect(a.Queue.Ticket == 800, $"expected the time sharing started, got {a.Queue.Ticket}");
        var now = 800;
        Settle(ref now, a, b);
        Expect(Slots(a, b) == "2 1", $"expected the pilot already in line to keep slot 1, got {Slots(a, b)}");

        b.Heard.Clear();
        a.Heard.Clear();
        a.Requested = 1;
        a.Refresh(++now);
        b.Refresh(now);
        Expect(Slots(a, b) == "1 1", "expected the slot of a pilot out of reach to look free");
        Settle(ref now, a, b);
        Expect(Slots(a, b) == "2 1", $"expected the pilot who lost the connection to keep the slot, got {Slots(a, b)}");
    }

    private static void Waiting()
    {
        var now = 0;
        var pilots = Enumerable.Range(1, 7).Select(i => new Pilot((uint)i)).ToArray();
        foreach (var pilot in pilots)
        {
            Exchange(pilots);
            pilot.Refresh(++now);
        }

        Settle(ref now, pilots);
        Expect(Slots(pilots) == "1 2 3 4 5 6 7", $"expected later pilots to wait past slot 4, got {Slots(pilots)}");
        pilots[2].Leave();
        Exchange(pilots);
        var eighth = new Pilot(8);
        foreach (var pilot in pilots)
        {
            if (pilot.Slot > 0) eighth.Heard[pilot.Aircraft] = (pilot.Airbase, new LandingQueue.Entry(pilot.Aircraft, pilot.Slot, pilot.Queue.Ticket));
        }

        eighth.Refresh(++now);
        Expect(eighth.Slot == 8, $"expected a new pilot behind everyone waiting, not in the gap, got {eighth.Slot}");
        var all = pilots.Append(eighth).ToArray();
        Settle(ref now, all);
        Expect(Slots(all) == "1 2 0 4 3 5 6 7", $"expected the first in line to take the gap and the rest to close up, got {Slots(all)}");
        pilots[5].Leave();
        Settle(ref now, all);
        Expect(Slots(all) == "1 2 0 4 3 0 5 6", $"expected the line to close up behind a pilot who gives up, got {Slots(all)}");
        Expect(ApproachPattern.Stagger(5, ApproachPattern.SlotStepMeters) > ApproachPattern.Stagger(4, ApproachPattern.SlotStepMeters),
            "expected a waiting pilot's base turn beyond slot 4's, on nobody else's circuit");
    }

    private static void WaitingThroughRestart()
    {
        var now = 0;
        var pilots = Enumerable.Range(1, 5).Select(i => new Pilot((uint)i)).ToArray();
        foreach (var pilot in pilots)
        {
            Exchange(pilots);
            pilot.Refresh(++now);
        }

        Exchange(pilots);
        var waiting = pilots[4];
        waiting.Heard[1] = ("Sandrift", new LandingQueue.Entry(1, 1, 0));
        var heard = waiting.Heard.ToArray();
        void Pass(int tickets)
        {
            for (var end = now + tickets; now < end;)
            {
                waiting.Refresh(++now);
            }
        }

        for (var restart = 0; restart < 3; restart++)
        {
            waiting.Heard.Clear();
            Pass(170);
            Expect(waiting.Slot == 5, $"expected the place in line kept while sharing restarts, got {waiting.Slot}");
            foreach (var pick in heard) waiting.Heard.Add(pick.Key, pick.Value);
            Pass(20);
            Expect(waiting.Slot == 5, $"expected no slot taken from a pilot outside the queue, got {waiting.Slot}");
        }

        waiting.Heard.Remove(3);
        Pass(LandingQueue.FreeTickets);
        Expect(waiting.Slot == 5, "expected the wait to start afresh for a slot freed after a restart");
        Pass(1);
        Expect(waiting.Slot == 3 && waiting.Queue.Ticket == now, $"expected the slot of a pilot who left for good, got {waiting.Slot}");
    }

    private static void NewLine()
    {
        var now = 0;
        var (a, b) = (new Pilot(1), new Pilot(2));
        a.Refresh(++now);
        Exchange(a, b);
        b.Refresh(++now);
        Settle(ref now, a, b);
        a.Airbase = "Feldspar";
        a.Requested = 1;
        a.Refresh(++now);
        Expect(a.Slot == 1 && a.Queue.Ticket == now, "expected a new end to give a new slot and ticket");
        Settle(ref now, a, b);
        Expect(Slots(a, b) == "1 2", "expected pilots to different ends not to mind each other");
        a.Airbase = "Sandrift";
        a.Requested = 1;
        a.Refresh(++now);
        Settle(ref now, a, b);
        Expect(Slots(a, b) == "1 2", "expected the pilot who stayed to keep slot 2");
        a.Airbase = "Feldspar";
        a.Refresh(++now);
        b.Requested = 1;
        Settle(ref now, a, b);
        Expect(b.Slot == 1, "expected slot 1 free once the other switched");
        a.Airbase = "Sandrift";
        a.Requested = 1;
        a.Refresh(++now);
        Settle(ref now, a, b);
        Expect(Slots(a, b) == "2 1", "expected the pilot who switched back to join behind");
    }

    private static void OutsideQueue()
    {
        var pilot = new Pilot(5);
        pilot.Heard[1] = ("Sandrift", new LandingQueue.Entry(1, 1, 0));
        pilot.Refresh(10);
        Expect(pilot.Slot == 2, "expected the first slot no one has, a pilot outside the queue included");
        pilot.Heard[1] = ("Sandrift", new LandingQueue.Entry(1, 2, 0));
        pilot.Refresh(11);
        Expect(pilot.Slot == 2, "expected a pilot outside the queue not to move one who has the slot");
        pilot.Heard[1] = ("Sandrift", new LandingQueue.Entry(1, 2, 9));
        pilot.Refresh(12);
        Expect(pilot.Slot == 1, "expected an earlier ticket on the slot to move the later pilot");
    }

    private static void OrderText()
    {
        string? Minimap(params (int, string)[] pilots) => LandingQueue.Order(pilots.ToList(), LandingQueue.MinimapName);
        Expect(Minimap((1, "You")) == null, "expected no order with one pilot");
        var order = Minimap((6, "Goose"), (2, "You"), (5, "Viper"), (1, "Baanish | Reaper 5-1"));
        Expect(order == "1 Baanish | Rea...\n2 You\nWaiting: Viper\nWaiting: Goose", $"got {order}");
        Expect(Minimap((1, "ABCDEFGHIJKL\ud83d\ude80 long"), (1, "You")) == "1 ABCDEFGHIJKL...\n1 You",
            "expected a cut not to leave half a character, and pilots on one slot both listed");
        Expect(Minimap((1, "SixteenLetters16"), (2, "You")) == "1 SixteenLetters16\n2 You", "expected 16 characters whole");
        const string longest = "Commander Alexandria | Nightingale 12-34";
        Expect(longest.Length == 40 && LandingQueue.Order(new() { (1, longest), (2, "Baanish | Reaper 5-1") }, LandingQueue.FullMapName) ==
            $"1 {longest}\n2 Baanish | Reaper 5-1", "expected the full map to show a 40 character name whole");
    }

    /// <summary>Landing north on a 2500 m runway, upwind 0.5 nm (926 m) past the far end. Final lengthens by 1800 m a slot with or without the queue.</summary>
    private static void LaterBreaks()
    {
        var corners = new Vector2[ApproachPattern.CornerCount];
        foreach (var (slot, queued, turn, final) in new[]
            { (1, true, 3426f, 4630f), (2, true, 4326f, 6430f), (3, true, 5226f, 8230f), (4, true, 6126f, 10030f), (5, true, 7026f, 11830f), (4, false, 3426f, 10030f) })
        {
            ApproachPattern.Corners(Vector2.Zero, new Vector2(0f, 2500f), true, 4630f, 926f + ApproachPattern.LaterBreak(slot, ApproachPattern.SlotStepMeters, queued),
                463f, ApproachPattern.Stagger(slot, ApproachPattern.SlotStepMeters), corners);
            Expect(corners[1] == new Vector2(463f, turn) && corners[2] == new Vector2(-4630f, turn), $"expected slot {slot} to break at {turn}, got {corners[1]}");
            Expect(corners[4] == new Vector2(0f, -final), $"expected slot {slot}'s final from {final}, got {corners[4]}");
        }

        Expect(Math.Abs(ApproachPattern.LaterBreak(2, ApproachPattern.VtolSlotStepMeters, true) - 308.67f) < 0.01f, "expected a 5 s step at 120 kt on the hover circuit");
    }

    private static void TicketOnPick()
    {
        var color = new ShapeColor(0, 255, 0);
        RunwayPick Pick(int ticket) => new(new MapPoint(Vector2.Zero, 55), "Sandrift", 0, false, 5, true, false, false, color, ticket) { Channel = "atc" };
        var ticket = RunwayPick.TicketAt(1234.56f);
        Expect(ticket == 12346 && RunwayPick.TicketAt(-3f) == 1 && RunwayPick.TicketAt(0f) == 1, $"expected tenths of a second from 1, got {ticket}");
        Expect(Pick(0).Id == RunwayPick.ShapeId, "expected a pick outside the queue to be sent as before");

        foreach (var sent in new[] { 0, 1, ticket, RunwayPick.TicketAt(float.MaxValue) })
        {
            var packet = new DrawingPacket(DrawingPacketKind.Snapshot, new SharedMissionEpoch(7, 100.25, 8), Guid.NewGuid(), Guid.NewGuid(), 1,
                Array.Empty<string>(), new MapShape[] { Pick(sent), new RunwayInUse("Sandrift", 0, false, color) { Id = RunwayInUse.FirstShapeId, Channel = "atc" } });
            Expect(DrawingProtocol.TryEncode(packet, out var bytes) && bytes[4] == 11, "expected the pick on protocol 11");
            Expect(DrawingProtocol.TryDecode(bytes, out var decoded) && decoded!.Shapes[0] is RunwayPick { Slot: 5 } read && read.Ticket == sent,
                $"expected ticket {sent} back");
            var received = new ReceivedDrawings();
            var picks = new List<(ulong Sender, RunwayPick Pick)>();
            Expect(received.TryReplace(3, decoded!.Shapes), "expected the snapshot kept");
            received.SetBlocked(new ulong[] { 3 });
            received.CollectPicks(picks);
            Expect(received.Shapes.Count == 0 && picks.Count == 1 && picks[0].Sender == 3 && picks[0].Pick.Ticket == sent,
                "expected a blocked pilot's drawings hidden and the slot still held");
        }
    }
}
