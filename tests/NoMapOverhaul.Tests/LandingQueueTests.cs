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
        ("landing queue: each later slot breaks 900 m later on the same final, 10 s more to fly, and outside the queue final lengthens instead", LaterBreaks),
        ("landing queue: a waiting pilot gets a hold clear of the circuits and finals, and a way onto it", HoldClearOfTraffic),
        ("landing queue: slots 2 to 4 are led to the start of upwind from every side, and a waiting pilot to the hold, never across a leg", LedRoundCircuit),
        ("landing queue: the dashes never go back or lead through the hold for a pilot who turns wide or steers a little off", FlownWithTurns),
        ("landing queue: no way in on upwind or round the break, and slot 1 and pilots outside the queue keep theirs", NoWayInOnUpwind),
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
        Expect(ApproachPattern.Drawn(true, false, 5, ApproachPattern.SlotStepMeters, true) == (PatternPicture.Hold, 0f) &&
            ApproachPattern.Drawn(true, false, 4, ApproachPattern.SlotStepMeters, true) == (PatternPicture.Circuit, 0f),
            "expected the hold and no circuit for a waiting pilot alone");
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

    /// <summary>Landing north on a 2500 m runway, upwind 0.5 nm (926 m) past the far end. In the queue only the break moves; outside it only the base turn.</summary>
    private static void LaterBreaks()
    {
        var corners = new Vector2[ApproachPattern.CornerCount];
        foreach (var (slot, queued, turn, final) in new[]
            { (1, true, 3426f, 4630f), (2, true, 4326f, 4630f), (3, true, 5226f, 4630f), (4, true, 6126f, 4630f), (2, false, 3426f, 6430f), (4, false, 3426f, 10030f) })
        {
            ApproachPattern.Corners(Vector2.Zero, new Vector2(0f, 2500f), true, 4630f, 926f + ApproachPattern.LaterBreak(slot, ApproachPattern.SlotStepMeters, queued),
                463f, ApproachPattern.Stagger(slot, ApproachPattern.SlotStepMeters, queued), corners);
            Expect(corners[1] == new Vector2(463f, turn) && corners[2] == new Vector2(-4630f, turn), $"expected slot {slot} to break at {turn}, got {corners[1]}");
            Expect(corners[4] == new Vector2(0f, -final), $"expected slot {slot}'s final from {final}, got {corners[4]}");
        }

        Expect(Math.Abs(ApproachPattern.LaterBreak(2, ApproachPattern.VtolSlotStepMeters, true) - 308.67f) < 0.01f, "expected a 309 m later break on the hover circuit");
        foreach (var (circuit, spacing, knots) in new[] { (Land, 1800f, 350f), (Hover, 617.33f, 120f) })
        {
            for (var slot = 2; slot <= ApproachPattern.SlotCount; slot++)
            {
                var more = Flown(circuit, slot) - Flown(circuit, slot - 1);
                Expect(Math.Abs(more - spacing) < 1f, $"expected slot {slot} to fly {spacing} m more than the one ahead, got {more}");
                Expect(Math.Abs(more / (knots * 1852f / 3600f) - 10f) < 0.01f, $"expected slot {slot} 10 s behind at {knots} kt");
            }
        }
    }

    /// <summary>A runway landing north from the origin and the circuit to it.</summary>
    private readonly record struct Circuit(float Length, bool Left, float Offset, float Turn, float Beside, float Step, float Setting)
    {
        public Vector2 FarEnd => new(0f, Length);
        public float Side => Left ? -1f : 1f;
        public float Upwind(int slot) => 926f + ApproachPattern.LaterBreak(slot, Step, true);

        public Vector2[] Corners(int slot)
        {
            var corners = new Vector2[ApproachPattern.CornerCount];
            ApproachPattern.Corners(Vector2.Zero, FarEnd, Left, Offset, Upwind(slot), Beside, 0f, corners);
            return corners;
        }

        public CarrierOrbit Hold => CarrierOrbit.Hold(Vector2.Zero, FarEnd, Left, Setting);

        public JoinRoute WayIn(Vector2 aircraft, int slot) =>
            ApproachGuidance.RoundCircuit(aircraft, Vector2.Zero, FarEnd, Left, Offset, Upwind(slot), Beside, Hold, slot > ApproachPattern.SlotCount);
    }

    private static Circuit Sized(float length, bool left, bool onShip, bool vtol, float offsetNm)
    {
        var (offset, turn, beside, step) = ApproachPattern.Size(onShip, vtol, offsetNm * 1852f);
        return new Circuit(length, left, offset, turn, beside, step, offsetNm * 1852f);
    }

    private static readonly Circuit Land = Sized(2500f, true, false, false, 2.5f);
    private static readonly Circuit Hover = Sized(200f, false, true, true, 2.5f);

    private static readonly Circuit[] Circuits =
    {
        Land, Hover, Sized(2500f, false, false, false, 2.5f), Sized(200f, true, true, false, 2.5f), Sized(2500f, true, false, false, 0.5f), Sized(2500f, true, false, false, 5f),
    };

    private static Vector2[] Turned(Vector2[] points, float radius)
    {
        var path = new Vector2[points.Length * TurnPath.MaxPoints(180f)];
        return path[..TurnPath.Round(points, points.Length, radius, new float[points.Length], path)];
    }

    private static float Flown(Circuit circuit, int slot)
    {
        var path = Turned(circuit.Corners(slot), circuit.Turn);
        return path.Zip(path.Skip(1), Vector2.Distance).Sum();
    }

    private static bool Crosses(Vector2 a, Vector2 b, Vector2[] legs)
    {
        static float Cross(Vector2 u, Vector2 v) => u.X * v.Y - u.Y * v.X;
        for (var i = 1; i < legs.Length; i++)
        {
            var (c, d) = (legs[i - 1], legs[i]);
            if (Cross(b - a, c - a) * Cross(b - a, d - a) < 0f && Cross(d - c, a - c) * Cross(d - c, b - c) < 0f)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A parallel runway's circuit is on its far side, so its finals and legs start at the other side of this runway.</summary>
    private static void HoldClearOfTraffic()
    {
        var hold = CarrierOrbit.Hold(Vector2.Zero, Land.FarEnd, true, Land.Offset);
        Expect(Vector2.Distance(hold.Ship, new Vector2(-10649f, 0f)) < 1f && hold.Radius == 2778f, $"expected the hold 0.5 nm outside the lane past it, got {hold.Ship}");
        Expect(Vector2.Distance(hold.Heading(new Vector2(-7871f, 0f)), -Vector2.UnitY) < 0.01f, "expected the side nearest downwind to run its way");
        foreach (var circuit in Circuits)
        {
            hold = CarrierOrbit.Hold(Vector2.Zero, circuit.FarEnd, circuit.Left, Math.Max(circuit.Offset, Land.Offset));
            var corners = circuit.Corners(ApproachPattern.SlotCount);
            Expect(corners.All(corner => (hold.Ship.X - corner.X) * circuit.Side - hold.Radius >= circuit.Offset * 0.5f - 1f), "expected the hold half an offset outside every leg");
            var downwind = new Vector2(circuit.Offset * circuit.Side, circuit.Length * 0.5f);
            var entry = Vector2.Normalize(new Vector2(circuit.Side, 1f));
            var off = hold.Ship - downwind;
            Expect(Math.Abs(off.X * entry.Y - off.Y * entry.X) > hold.Radius, "expected the 45 degree entry clear of the hold");
        }

        hold = CarrierOrbit.Hold(Vector2.Zero, Land.FarEnd, true, Land.Offset);
        var route = ApproachGuidance.Onto(hold, new Vector2(3000f, -20000f));
        Expect(route.Kind == JoinKind.Orbit && Math.Abs(Vector2.Distance(route.Join, hold.Ship) - hold.Radius) < 1f, "expected the way in to meet the hold");
        Expect(Vector2.Dot(Vector2.Normalize(route.Join - new Vector2(3000f, -20000f)), route.Onward) > 0.99f, "expected it to meet the hold going its way");
        Expect(ApproachGuidance.Onto(hold, hold.Ship).Kind == JoinKind.None, "expected no way in while holding");
    }

    /// <summary>Flies the way in from a grid of places all round, on every size of circuit, and checks it against the legs.</summary>
    private static void LedRoundCircuit()
    {
        const float step = 200f;
        foreach (var circuit in Circuits)
        {
            for (var slot = 2; slot <= ApproachPattern.SlotCount + 1; slot++)
            {
                var waiting = slot > ApproachPattern.SlotCount;
                var legs = circuit.Corners(Math.Min(slot, ApproachPattern.SlotCount));
                for (var x = -30250f; x <= 30250f; x += 2750f)
                {
                    for (var y = -30250f; y <= 30250f; y += 2750f)
                    {
                        var at = new Vector2(x, y);
                        var from = at;
                        if (circuit.WayIn(at, slot).Kind == JoinKind.None)
                        {
                            continue;
                        }

                        var off = Vector2.Abs(at - circuit.Hold.Ship);
                        var fromHold = Math.Max(off.X, off.Y) <= circuit.Hold.Radius + circuit.Hold.TurnRadius;
                        var points = new List<Vector2>();
                        for (var steps = 0; circuit.WayIn(at, slot) is { Kind: not JoinKind.None } route; steps++)
                        {
                            Expect((waiting || route.Kind == JoinKind.Upwind) && steps < 1000, $"expected slot {slot} led in from {from}, lost at {at}");
                            var to = Vector2.Distance(at, route.Waypoint) > step ? route.Waypoint : route.Join;
                            var next = Vector2.Distance(at, to) > step ? at + Vector2.Normalize(to - at) * step : to;
                            Expect(!Crosses(at, next, legs), $"expected slot {slot} from {from} to cross no leg, crossed at {at}");
                            Expect(waiting || fromHold || Vector2.Distance(next, circuit.Hold.Ship) >= circuit.Hold.Radius, $"expected slot {slot} from {from} to stay out of the hold, got {next}");
                            if (points.Count == 0 || Vector2.Distance(points[^1], route.Waypoint) > 1f)
                            {
                                Expect(waiting || route.Onward == -Vector2.UnitY || points.All(point => Vector2.Distance(point, route.Waypoint) > 1f), $"expected slot {slot} from {from} not sent back to {route.Waypoint}");
                                points.Add(route.Waypoint);
                            }

                            at = next;
                        }

                        Expect(waiting ? Vector2.Distance(at, circuit.Hold.Ship) <= circuit.Hold.Radius + TurnPath.RadiusMeters + 1f : at.Y < 0f && Math.Abs(at.X + circuit.Side * circuit.Beside) <= circuit.Offset * 0.25f + 1f, $"expected slot {slot} from {from} lined up with upwind, or at the hold while waiting, got {at}");
                    }
                }
            }
        }

        foreach (var (at, waypoint, join) in new[]
            { (new Vector2(2000f, -20000f), new Vector2(463f, -5787.5f), new Vector2(463f, 0f)), (new(-9000f, 7000f), new(-6945f, 3652.3f), new(-6945f, -5787.5f)), (new(-15000f, 1000f), new(-14301.3f, -5787.5f), new(463f, -5787.5f)),
              (new(-7000f, 1000f), new(-6945f, -5787.5f), new(463f, -5787.5f)),
              (new(-10649f, 0f), new(-10123.2f, -5787.5f), new(463f, -5787.5f)),
              (new(15000f, 1000f), new(2778f, -5787.5f), new(463f, -5787.5f)), (new(-1000f, 15000f), new(-6945f, 7541f), new(-6945f, -5787.5f)) })
        {
            var route = Land.WayIn(at, 3);
            Expect(Vector2.Distance(route.Waypoint, waypoint) < 1f && Vector2.Distance(route.Join, join) < 1f, $"expected {waypoint} then {join} from {at}, got {route.Waypoint} then {route.Join}");
        }
    }

    /// <summary>
    /// A pilot at 350 kt who turns at a fixed radius toward the first point of the way in, <paramref name="error"/> radians
    /// off it, checked ten times a second. Fails when the dashes jump back to an earlier point or the path enters the hold.
    /// </summary>
    private static void FlyWayIn(Circuit circuit, int slot, Vector2 at, float heading, float radius, float error)
    {
        const float step = 18f;
        var from = $"slot {slot} from {at} turning at {radius:0} m, {error:0.00} rad off";
        var points = new List<Vector2>();
        var last = new Vector2(float.MaxValue);
        for (var steps = 0; circuit.WayIn(at, slot) is { Kind: not JoinKind.None } route; steps++)
        {
            Expect(steps < 4000, $"expected {from} to arrive, lost at {at}");
            if (Vector2.Distance(last, route.Waypoint) > 300f)
            {
                Expect(points.All(point => Vector2.Distance(point, route.Waypoint) > 300f), $"expected no way back to {route.Waypoint} for {from}, at {at}");
                points.Add(route.Waypoint);
            }

            last = route.Waypoint;
            var toward = route.Waypoint - at;
            if (toward.Length() > 300f)
            {
                heading += Math.Clamp(MathF.IEEERemainder(MathF.Atan2(toward.Y, toward.X) + error - heading, 2f * MathF.PI), -step / radius, step / radius);
            }

            at += new Vector2(MathF.Cos(heading), MathF.Sin(heading)) * step;
            Expect(Vector2.Distance(at, circuit.Hold.Ship) >= circuit.Hold.Radius, $"expected {from} to stay out of the hold, got {at}");
        }
    }

    private static void FlownWithTurns()
    {
        const float error = 3f * MathF.PI / 180f;
        foreach (var circuit in Circuits)
        {
            foreach (var radius in circuit.Offset < 4000f ? new[] { 900f } : new[] { 900f, 1300f, 2000f })
            {
                for (var slot = 2; slot <= ApproachPattern.SlotCount; slot++)
                {
                    var lane = circuit.Offset * 1.5f;
                    foreach (var wide in new[] { -100f, -2f, 0f, 2f, 100f })
                    {
                        foreach (var off in new[] { -error, 0f, error })
                        {
                            FlyWayIn(circuit, slot, new Vector2(circuit.Side * (lane + wide), 15000f), -MathF.PI / 2f, radius, off);
                        }
                    }

                    for (var along = -4000f; along <= 20000f; along += 2000f)
                    {
                        for (var beside = 1000f; beside <= 22000f; beside += 1500f)
                        {
                            var at = new Vector2(circuit.Side * beside, along);
                            var toward = circuit.WayIn(at, slot).Waypoint - at;
                            if (circuit.WayIn(at, slot).Kind != JoinKind.None && toward.Length() > radius * 2f && Vector2.Distance(at, circuit.Hold.Ship) > circuit.Hold.Radius + circuit.Hold.TurnRadius)
                            {
                                FlyWayIn(circuit, slot, at, MathF.Atan2(toward.Y, toward.X), radius, 0f);
                            }
                        }
                    }
                }
            }
        }
    }

    private static void NoWayInOnUpwind()
    {
        foreach (var circuit in Circuits)
        {
            for (var slot = 2; slot <= ApproachPattern.SlotCount; slot++)
            {
                var corners = circuit.Corners(slot);
                var lineUp = corners[0] - Vector2.UnitY * (Math.Max(ApproachGuidance.LineUpMeters, circuit.Offset * 1.25f) - 1f);
                foreach (var wide in new[] { 0f, circuit.Offset * 0.2f })
                {
                    var beyond = Vector2.UnitY * wide;
                    var points = Turned(new[] { lineUp, corners[1] + beyond, corners[2] + beyond, corners[3], corners[4], corners[5] }, circuit.Turn);
                    for (var i = 1; i < points.Length; i++)
                    {
                        for (var t = 0f; t <= 1f; t += 0.02f)
                        {
                            var at = Vector2.Lerp(points[i - 1], points[i], t);
                            Expect(circuit.WayIn(at, slot).Kind == JoinKind.None, $"expected no way in at {at} in slot {slot}");
                        }
                    }
                }
            }
        }

        foreach (var x in new[] { -600f, 0f, 600f, 2000f })
        {
            Expect(Hover.WayIn(new Vector2(x * Hover.Side, -4000f), 2).Kind == JoinKind.None, $"expected no pilot sent back out beside final, {x} m off it");
        }

        Expect(Enumerable.Range(1, 5).All(slot => ApproachGuidance.JoinsUpwind(slot, true, false) == slot is 2 or 3 or 4), "expected slots 2 to 4 in the queue led to upwind");
        Expect(Enumerable.Range(1, 5).All(slot => !ApproachGuidance.JoinsUpwind(slot, false, false) && !ApproachGuidance.JoinsUpwind(slot, true, true)),
            "expected pilots outside the queue, or on a ship's orbit, to keep their way in");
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
