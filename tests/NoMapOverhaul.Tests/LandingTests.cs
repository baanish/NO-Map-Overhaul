using System.Numerics;
using NoMapOverhaul.Runways;

namespace NoMapOverhaul.Tests;

internal static class LandingTests
{
    // Synthetic one-second samples on Program's 09/27. Both thresholds are 100 m MSL.
    public static void Replay(RunwayLine line)
    {
        var queue = new LandingQueue<object>();
        var strip = new object();
        void Sweep(int time, int session = 1)
        {
            queue.Begin(session, time);
            queue.Add(strip, line, 100, 100);
        }

        void Check(uint id, int time, string? label = null, bool reverse = false)
        {
            var entry = queue.Lookup(id, time);
            Program.Expect(entry?.Label == label && (entry == null || (entry.Value.Strip == strip && entry.Value.Reverse == reverse)),
                $"track {id} at {time} expected {label ?? "none"}, got {entry}");
        }

        for (var t = 0; t <= 3; t++)
        {
            Sweep(t);
            var x = -4000 + 100 * t;
            var y = 340 - 6 * t;
            queue.Observe(1, new Vector2(x, 0), y, 100, 90); // straight in
            queue.Observe(2, new Vector2(-3500, 2200 - 100 * t), y, 100, 180); // pattern entry on base
            queue.Observe(3, new Vector2(x + 1000, 90), t == 3 ? 300 : y - 60, 100, 90); // go-around
            queue.Observe(4, new Vector2(x, 0), 340, 100, 90); // level overflight
            queue.Observe(5, new Vector2(2100 + 100 * t, 0), 120 + 6 * t, 100, 90); // departure
            queue.Observe(6, new Vector2(2000 - x, 0), y, 100, 270);
            queue.Observe(7, new Vector2(-300 + 100 * t, 0), 126 - 6 * t, 100, 90); // touchdown
            Check(1, t, t < 2 ? null : t == 2 ? "EST #3 FINAL HIGH" : "EST #1 FINAL HIGH");
            Check(2, t, t < 2 ? null : t == 2 ? "EST #4 BASE LOW" : "EST #2 BASE LOW");
            Check(3, t, t == 2 ? "EST #2 FINAL MED" : null);
            Check(4, t);
            Check(5, t);
            Check(6, t, t < 2 ? null : "EST #1 FINAL HIGH", true);
            Check(7, t, t == 2 ? "EST #1 FINAL HIGH" : null);
        }

        queue.Pick(8, strip, false, 1);
        queue.Pick(2, strip, true, 2);
        Check(1, 3, "EST #2 FINAL HIGH");
        Check(2, 3, "PICK #2", true);
        Check(8, 3, "PICK #1");
        Check(1, 7); // stale
        Sweep(4);
        queue.Add(new object(), line, 100, 100);
        queue.Observe(1, new Vector2(-3600, 0), 316, 100, 90);
        Check(1, 4); // ambiguous
        Check(6, 4); // missing
        for (var t = 5; t <= 8; t++)
        {
            Sweep(t, t == 8 ? 2 : 1);
            foreach (uint id in new uint[] { 10, 9 })
            {
                queue.Observe(id, new Vector2(-4000 + t * 100, 0), 340 - t * 6, 100, 90);
            }

            Check(9, t, t == 7 ? "EST #1 FINAL HIGH" : null);
            Check(10, t, t == 7 ? "EST #2 FINAL HIGH" : null);
        }

        queue.Pick(9, strip, false, 4);
        queue.Clear();
        Check(9, 8);

        for (var tick = 0; tick <= 10; tick++)
        {
            var t = tick * 0.25f;
            queue.Begin(3, t);
            if (tick < 10) queue.Add(strip, new RunwayLine(line.Start, line.End, false), 100, 100);
            var x = -4000 + 100 * t;
            var y = 340 - 6 * t;
            queue.Observe(1, new Vector2(x, 0), y, 100, 90);
            queue.Observe(2, new Vector2(2000 - x, 0), y, 100, 270);
            queue.Observe(3, new Vector2(x, 0), y, float.NaN, 90);
            queue.Observe(4, new Vector2(-4000, 0), y, 100, 90);
            Program.Expect(queue.Lookup(1, t)?.Label == (tick is 8 or 9 ? "EST #1 FINAL HIGH" : null), "lost field or cadence");
            Program.Expect(queue.Lookup(2, t) == null && queue.Lookup(3, t) == null && queue.Lookup(4, t) == null,
                "one-way, unknown speed or frozen position");
        }
    }
}
