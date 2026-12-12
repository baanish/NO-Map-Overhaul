using System.Numerics;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.Runways;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class ArrivalTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("ATC advice orders arrivals by absolute time, then track ID, without joining the queue", Advice),
        ("Three recorded finals at Sandrift 36 rank separately from a fourth aircraft passing east", Sandrift),
        ("ATC accepts, moves and removes aircraft independently on each end", Edit),
        ("A lost estimate keeps a manual place until the track or runway goes away", Loss),
        ("The ATC queue fits beside the full map clear of the HUD at both menu scales", Placement),
    };

    private static void Sandrift()
    {
        var landing = new LandingQueue<object>();
        var strip = new object();
        var line = new RunwayLine(new Vector2(27877, -19300), new Vector2(28027, -17300), true);
        void Sweep(float time, params Vector3[] positions)
        {
            landing.Begin(1, time);
            landing.Add(strip, line, 137, 137);
            for (var i = 0; i < positions.Length; i++)
            {
                var point = positions[i];
                landing.Observe((uint)i + 1, new Vector2(point.X, point.Z), point.Y, i == 3 ? 165 : 120, i == 3 ? 359 : 4);
            }
        }

        Sweep(2.002f, new(27550.8f, 399.9f, -23638.2f), new(27408, 513.9f, -25538.2f),
            new(27265.1f, 627.9f, -27438.2f), new(31000, 1098.8f, -24111.8f));
        Sweep(3.207f, new(27561, 394.1f, -23498.6f), new(27418.2f, 508.1f, -25398.6f),
            new(27275.3f, 621.9f, -27298.5f), new(30998.4f, 1092.9f, -23913.8f));
        Expect(landing.Prediction(1) == null, "one interval is not enough");
        Sweep(4.531f, new(27572.2f, 385.4f, -23339.8f), new(27429.1f, 499.3f, -25239.8f),
            new(27286.2f, 613.1f, -27139.8f), new(30991.9f, 1092.1f, -23692));
        for (uint id = 1; id <= 3; id++)
            Expect(landing.Lookup(id, 4.531f) == (strip, false, $"EST #{id} FINAL HIGH"), $"final {id}");
        Expect(landing.Prediction(4) == null, "passing traffic is not a fourth arrival");
    }

    private static void Advice()
    {
        var strip = new object();
        var end = (strip, false);
        var landing = new LandingQueue<object>();
        var board = new ArrivalBoard<object>(new LocalArrivalQueue<object>());
        for (var tick = 0; tick <= 7; tick++)
        {
            var t = tick * 0.5f;
            landing.Begin(1, t);
            landing.Add(strip, new RunwayLine(Vector2.Zero, new Vector2(2000, 0), true), 0, 0);
            board.Begin();
            foreach (uint id in new uint[] { 3, 2, 1 })
            {
                if (id != 1 && tick == 0) continue;
                landing.Observe(id, new Vector2(-4000 + 100 * t + (id == 1 ? 20 : 0), 0), 240 - 6 * t, 100, 90);
                if (landing.Prediction(id) is { } hit) board.Track(id, hit.Strip, hit.Reverse, hit.Arrival);
            }
            if (tick < 5) continue;
            board.Track(4, strip, false);
            Expect(board.Rows(end, false).SequenceEqual(new uint[] { 1, 2, 3, 4 }), $"staggered samples at {t}");
            Expect(board.Queue.Entries.Count == 0 && board.Estimate(4, end, t) == "PICK", "no automatic joins");
            Expect(landing.Lookup(1, t)?.Label == "EST #1 FINAL HIGH", "map and advice agree");
        }
        Expect(board.Estimate(1, end, 3.5f) == "~0:37", "time to threshold rounds up");
    }

    private static void Edit()
    {
        var strip = new object();
        var board = new ArrivalBoard<object>(new LocalArrivalQueue<object>());
        var queue = board.Queue;
        board.Track(1, strip, false, 8);
        board.Track(2, strip, false, 4);
        board.Track(3);
        board.Track(4, strip, true, 10);
        queue.Add(1, strip, false);
        queue.Add(4, strip, true);
        queue.Add(2, strip, false);
        queue.Add(2, strip, true);
        Expect(board.Rows((strip, false), true).SequenceEqual(new uint[] { 3 }), "picker excludes queued aircraft");
        queue.Add(3, strip, false);
        queue.Move(1, 3);
        queue.Move(4, 2);
        Expect(board.Rows((strip, false), false).SequenceEqual(new uint[] { 2, 3, 1 }), "drag down across two places");
        queue.Move(1, 2);
        queue.Remove(2);
        Expect(board.Rows((strip, false), false).SequenceEqual(new uint[] { 1, 3, 2 }) && board.QueuedCount == 2,
            "drag up and remove, returning the track to advice");
        Expect(board.Rows((strip, true), false).SequenceEqual(new uint[] { 4 }), "other end unchanged");
    }

    private static void Loss()
    {
        var strip = new object();
        var board = new ArrivalBoard<object>(new LocalArrivalQueue<object>());
        board.Track(1, strip, false, 30);
        board.Queue.Add(1, strip, false);
        board.Queue.Add(2, strip, false);
        board.Begin();
        board.Track(1);
        board.Finish(new[] { strip });
        Expect(board.Rows((strip, false), false).SequenceEqual(new uint[] { 1 }) && board.Estimate(1, (strip, false), 10) == "--",
            "track loss removes 2, lost estimate keeps 1");
        board.Begin();
        board.Track(1);
        board.Finish(Array.Empty<object>());
        Expect(board.Queue.Entries.Count == 0 && board.Ends.Count == 0, "lost runway clears queue");
    }

    private static void Placement()
    {
        foreach (var height in new[] { 720, 1080 })
        foreach (var scale in new[] { 1f, 1.25f })
        {
            var pixels = height / 1080f;
            var width = 1920 * pixels;
            var map = PixelBox.Around(width / 2, height / 2f, 900 * pixels, 900 * pixels);
            var place = MenuPlan.ArrivalPlace(map, pixels, scale);
            var box = new PixelBox(map.X + place.X * pixels, map.Y + place.Y * pixels, MenuPlan.ArrivalWidth * scale * pixels,
                (MenuPlan.ArrivalHeader + MenuPlan.ArrivalRowHeight * MenuPlan.ArrivalRows + MenuPlan.ArrivalFooter) * scale * pixels);
            Expect(place.Outside && box.X >= map.Right && box.Right < width && box.Y > 0 && box.Bottom < height, $"on screen {box}");
            Expect(!MenuLayout.GameHud(width, height, pixels).Any(box.Overlaps), $"clear of HUD {box}");
        }
    }
}
