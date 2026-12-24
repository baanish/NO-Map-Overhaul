using System;
using System.Collections.Generic;

namespace NoMapOverhaul.Runways;

/// <summary>
/// The player's slot among the teammates flying to the same runway end. Every pilot's game chooses only its own slot
/// and sends it with their runway pick, so everyone reads the same order from the same picks and nothing has to work it
/// out twice. A pilot joins on the first free slot, or behind the last pilot waiting once
/// <see cref="ApproachPattern.SlotCount"/> are taken. Slots don't move up when a pilot ahead leaves, since that would
/// move the pattern a pilot is flying; the next pilot takes the gap.
/// <para>
/// Two pilots who join before hearing from each other can choose one slot. The one with the lower ticket keeps it: the
/// mission time they took it at, off the clock every client shares, then the lower aircraft unit ID. A pick without a
/// ticket comes from a pilot outside the queue, on an older release or with the setting off. Nobody joins on that
/// pilot's slot, but nobody already on it gives way, since such a pilot never will.
/// </para>
/// </summary>
public sealed class LandingQueue
{
    /// <summary>One teammate's pick for the player's runway end. A ticket of 0 is a pilot outside the queue.</summary>
    public readonly struct Entry
    {
        public Entry(uint aircraft, int slot, int ticket)
        {
            Aircraft = aircraft;
            Slot = slot;
            Ticket = ticket;
        }

        public uint Aircraft { get; }

        public int Slot { get; }

        public int Ticket { get; }
    }

    /// <summary>
    /// How long a slot has to look free before a waiting pilot takes it, in tickets (20 s). Picks go missing when
    /// sharing restarts: for a few seconds, or for the 15 s until the teammate's game times out after a third restart in
    /// 30 s. A pilot outside the queue would never give way after it.
    /// </summary>
    public const int FreeTickets = 200;

    private (uint Aircraft, string Airbase, int Runway, bool Reverse) _line;

    /// <summary>The slot that looks free to a waiting pilot, or 0, and since when.</summary>
    private (int Slot, int Since) _free;

    /// <summary>The player's slot, past <see cref="ApproachPattern.SlotCount"/> while waiting for one, or 0 out of the queue.</summary>
    public int Slot { get; private set; }

    /// <summary>When the player took <see cref="Slot"/>.</summary>
    public int Ticket { get; private set; }

    public void Leave() => Slot = 0;

    /// <param name="sharing">False while the player isn't sharing, which holds no slot: teammates can't see it, so a
    /// ticket from then would later move a pilot who was in line first. A lost connection leaves it true.</param>
    /// <param name="line">The player's aircraft and the runway end it flies to. A change of either joins afresh.</param>
    /// <param name="requested">The slot the Runway tool shows. It differs from <see cref="Slot"/> once the player clicks Slot.</param>
    /// <param name="others">Every teammate's pick for that end, the player's own left out.</param>
    /// <param name="now">The ticket for a slot taken now.</param>
    public void Update(bool sharing, (uint Aircraft, string Airbase, int Runway, bool Reverse) line, int requested, IReadOnlyList<Entry> others, int now)
    {
        if (!sharing)
        {
            Leave();
        }
        else if (Slot == 0 || line != _line)
        {
            _line = line;
            Slot = 0;
            Take(Join(requested, others), now);
        }
        else if (Slot <= ApproachPattern.SlotCount && requested != Slot)
        {
            Take(FirstFree(requested, others) is var free and > 0 ? free : Slot, now);
        }
        else if (IsBeaten(others))
        {
            Take(Join(1, others), now);
        }
        else if (Slot > ApproachPattern.SlotCount)
        {
            MoveUp(others, now);
        }
    }

    /// <summary>The longest name the order shows whole on the minimap, which has little room beside a runway.</summary>
    public const int MinimapName = 16;

    /// <summary>The longest name the order shows whole on the full map: every name a player can have.</summary>
    public const int FullMapName = 40;

    /// <summary>
    /// The order as the map shows it beside the runway end, a line per pilot by slot, or null with fewer than two. A
    /// pilot past <see cref="ApproachPattern.SlotCount"/> is named as waiting. A name over <paramref name="longest"/> characters is cut to it, ending in dots.
    /// </summary>
    public static string? Order(List<(int Slot, string Name)> pilots, int longest)
    {
        if (pilots.Count < 2)
        {
            return null;
        }

        pilots.Sort((a, b) => a.Slot != b.Slot ? a.Slot.CompareTo(b.Slot) : string.CompareOrdinal(a.Name, b.Name));
        var lines = new List<string>(pilots.Count);
        foreach (var (slot, full) in pilots)
        {
            var name = full;
            if (name.Length > longest)
            {
                var kept = longest - 3;
                name = name.Substring(0, char.IsHighSurrogate(name[kept - 1]) ? kept - 1 : kept).TrimEnd() + "...";
            }

            lines.Add(slot <= ApproachPattern.SlotCount ? $"{slot} {name}" : $"Waiting: {name}");
        }

        return string.Join("\n", lines);
    }

    private void Take(int slot, int now)
    {
        if (slot == Slot)
        {
            return;
        }

        Slot = slot;
        Ticket = now;
        _free = default;
    }

    private static int Join(int preferred, IReadOnlyList<Entry> others)
    {
        var last = 0;
        foreach (var other in others)
        {
            last = Math.Max(last, other.Slot);
        }

        return last <= ApproachPattern.SlotCount && FirstFree(preferred, others) is var free and > 0
            ? free
            : Math.Max(last, ApproachPattern.SlotCount) + 1;
    }

    /// <summary>A waiting pilot takes a slot free for <see cref="FreeTickets"/> once nobody waits ahead, or closes up behind the one who does.</summary>
    private void MoveUp(IReadOnlyList<Entry> others, int now)
    {
        var ahead = 0;
        foreach (var other in others)
        {
            if (other.Slot < Slot)
            {
                ahead = Math.Max(ahead, other.Slot);
            }
        }

        if (ahead > ApproachPattern.SlotCount)
        {
            _free = default;
            Take(ahead + 1, now);
        }
        else if (FirstFree(1, others) is var free and > 0)
        {
            if (free != _free.Slot)
            {
                _free = (free, now);
            }
            else if (now - _free.Since >= FreeTickets)
            {
                Take(free, now);
            }
        }
        else
        {
            _free = default;
            Take(ApproachPattern.SlotCount + 1, now);
        }
    }

    /// <summary>The first slot nobody else has, from <paramref name="from"/> up and round, or 0.</summary>
    private static int FirstFree(int from, IReadOnlyList<Entry> others)
    {
        for (var i = 0; i < ApproachPattern.SlotCount; i++)
        {
            var slot = (from - 1 + i) % ApproachPattern.SlotCount + 1;
            var taken = false;
            foreach (var other in others)
            {
                taken |= other.Slot == slot;
            }

            if (!taken)
            {
                return slot;
            }
        }

        return 0;
    }

    private bool IsBeaten(IReadOnlyList<Entry> others)
    {
        foreach (var other in others)
        {
            if (other.Ticket != 0 && other.Slot == Slot &&
                (other.Ticket < Ticket || (other.Ticket == Ticket && other.Aircraft < _line.Aircraft)))
            {
                return true;
            }
        }

        return false;
    }
}
