using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using NoMapOverhaul.Runways;

namespace NoMapOverhaul.Tests;

/// <summary>A runway 2 km long, landing east (09) or west (27), its touchdown points 230 m in from each end and 100 m above sea level.</summary>
internal static class LandingTests
{
    private const float LandingSpeed = 70f;
    private static readonly object Strip = new();

    private sealed class Field
    {
        public LandingEstimates<object> Landings { get; } = new();

        public bool Begin(float now, int session = 1, bool reversable = true)
        {
            if (!Landings.Begin(session, now))
            {
                return false;
            }

            Landings.AddEnd(Strip, false, new Vector2(230, 0), new Vector2(2000, 0), 100);
            if (reversable)
            {
                Landings.AddEnd(Strip, true, new Vector2(1770, 0), new Vector2(-2000, 0), 100);
            }

            return true;
        }

        /// <summary>One aircraft over flat ground at the runway's height.</summary>
        public void Fly(uint id, float x, float y, float height, float speed, float heading, bool? pickReverse = null) =>
            Landings.Observe(id, new Vector2(x, y), 100 + height, height, speed, heading, LandingSpeed, pickReverse is { } reverse ? (Strip, reverse) : null);

        public void Expect(uint id, int place, bool reverse = false)
        {
            var landing = Landings.Of(id);
            Program.Expect(landing is { } l && l.Strip == Strip && l.Reverse == reverse && l.Place == place,
                $"aircraft {id} expected #{place} on {(reverse ? "27" : "09")}, got {landing}");
        }

        public void ExpectNone(uint id) => Program.Expect(Landings.Of(id) == null, $"aircraft {id} isn't landing, got {Landings.Of(id)}");
    }

    public static void ArrivalsAreNumberedAndOthersAreNot()
    {
        var field = new Field();
        for (var t = 0; t <= 8; t++)
        {
            field.Begin(t);
            field.Fly(1, -5000 + 100 * t, 0, 310 - 6 * t, 100, 90); // straight in
            field.Fly(2, -3500, 2700 - 100 * t, 340 - 6 * t, 100, 180); // base
            field.Fly(3, -2200 + 80 * t, 60, t < 4 ? 160 - 5 * t : 145 + 8 * (t - 3), 80, 90); // goes around at 4 s
            field.Fly(4, -2200 + 150 * t, 0, 250, 150, 90); // flies over level
            field.Fly(5, 2100 + 100 * t, 0, 30 + 8 * t, 100, 90); // takes off to the east
            field.Fly(6, 6000 - 100 * t, 0, 260 - 6 * t, 100, 270); // straight in the other way
            field.Fly(7, -5000 + 200 * t, 0, 3000 - 40 * t, 200, 90); // descends through 3 km overhead
            field.Fly(8, -4000 + 15 * t, 0, 260 - 6 * t, 15, 90); // too slow to be flying
            field.Fly(9, -4000, 7000 - 100 * t, 300, 100, 180); // still 11 km of flying away, but straight at the final
            field.Fly(10, -4000, -7000 - 100 * t, 300, 100, 180); // the same place, flying away
            field.Fly(11, -12000 + 100 * t, 8000, 300, 100, 90); // abeam, flying past
            field.Landings.Rank();
            if (t < 2)
            {
                field.ExpectNone(1);
            }

            if (t == 3)
            {
                field.Expect(3, 1);
            }
        }

        field.Expect(1, 1);
        field.Expect(2, 2);
        field.Expect(9, 3);
        field.Expect(6, 1, reverse: true);
        foreach (uint id in new uint[] { 3, 4, 5, 7, 8, 10, 11 })
        {
            field.ExpectNone(id);
        }
    }

    /// <summary>Two aircraft at one speed 20 m apart keep their places on every refresh, however often the map refreshes.</summary>
    public static void PlacesHoldWithoutAnOvertake()
    {
        var field = new Field();
        for (var tick = 0; tick <= 80; tick++)
        {
            var t = tick * 0.1f;
            if (field.Begin(t))
            {
                field.Fly(1, -5000 + 100 * t, 0, 310 - 6 * t, 100, 90);
                field.Fly(2, -5020 + 100 * t, 0, 310 - 6 * t, 100, 90);
                field.Landings.Rank();
            }

            if (t >= 2.2f)
            {
                field.Expect(1, 1);
                field.Expect(2, 2);
            }
        }
    }

    /// <summary>The aircraft closer in gets the higher number when the one behind it is fast enough to be there first.</summary>
    public static void PlacesFollowArrivalNotDistance()
    {
        var field = new Field();
        for (var t = 0; t <= 2; t++)
        {
            field.Begin(t);
            field.Fly(1, -3000 + 40 * t, 0, 190 - 3 * t, 40, 90);
            field.Fly(2, -3600 + 140 * t, 0, 220 - 8 * t, 140, 90);
            field.Landings.Rank();
        }

        field.Expect(2, 1);
        field.Expect(1, 2);
    }

    public static void APickDecidesTheEnd()
    {
        var field = new Field();
        for (var t = 0; t <= 2; t++)
        {
            field.Begin(t);
            field.Fly(1, -4000 + 100 * t, 0, 250 - 6 * t, 100, 90);
            field.Fly(2, -3000 + 100 * t, 0, 190 - 6 * t, 100, 90, pickReverse: true); // picked 27, flying to 09
            field.Fly(3, -2000 + 100 * t, 0, 130 - 6 * t, 100, 90, pickReverse: false);
            field.Landings.Rank();
        }

        field.Expect(3, 1);
        field.Expect(1, 2);
        field.ExpectNone(2);
    }

    public static void ANumberBelongsToItsEnd()
    {
        var landings = Approaching().Landings;
        Program.Expect(landings.PlaceOn(1, Strip, false) == 1, "the end it's landing on has its number");
        Program.Expect(landings.PlaceOn(1, Strip, true) == null, "a pilot who just picked 27 has no number there yet");
        Program.Expect(landings.PlaceOn(1, new object(), false) == null, "nor on another runway");
    }

    public static void EstimatesStartOver()
    {
        foreach (var (now, session) in new[] { (2.5f, 2), (6f, 1), (0.5f, 1) }) // a new mission, a gap, time going back
        {
            var field = Approaching();
            field.Expect(1, 1);
            field.Begin(now, session);
            field.Fly(1, -4000 + 100 * now, 0, 250 - 6 * now, 100, 90);
            field.Landings.Rank();
            field.ExpectNone(1);
        }

        var gone = Approaching();
        gone.Begin(3);
        gone.Landings.Rank();
        gone.ExpectNone(1);

        var cleared = Approaching();
        cleared.Landings.Clear();
        cleared.ExpectNone(1);

        var oneWay = new Field();
        for (var t = 0; t <= 2; t++)
        {
            oneWay.Begin(t, reversable: false);
            oneWay.Fly(1, 6000 - 100 * t, 0, 250 - 6 * t, 100, 270);
            oneWay.Landings.Rank();
        }

        oneWay.ExpectNone(1);
    }

    /// <summary>
    /// Four pilots in the landing queue fly upwind together and break 900 m after each other onto the same final, while a fifth
    /// waits on the holding circle. Each gets a number on base, over a minute before touchdown, and keeps the right one.
    /// </summary>
    public static void QueuedPatternsAreNumbered()
    {
        const float speed = 180f * 1852f / 3600f, offset = 2.5f * 1852f, upwind = 926f, beside = 463f;
        var (threshold, farEnd) = (Vector2.Zero, new Vector2(2000, 0));
        var paths = new List<List<Vector2>>();
        for (var slot = 1; slot <= ApproachPattern.SlotCount; slot++)
        {
            var corners = new Vector2[ApproachPattern.CornerCount];
            var later = ApproachPattern.LaterBreak(slot, ApproachPattern.SlotStepMeters, queued: true);
            ApproachPattern.Corners(threshold, farEnd, true, offset, upwind + later, beside, 0f, corners);
            corners[^1] = new Vector2(230, 0);
            var turned = new Vector2[128];
            var count = TurnPath.Round(corners, corners.Length, TurnPath.RadiusMeters, new float[corners.Length], turned);
            paths.Add(EverySecond(turned.AsSpan(0, count), speed));
        }

        var hold = CarrierOrbit.Hold(threshold, farEnd, true, offset);
        var field = new Field();
        for (var t = 0; t < paths[^1].Count; t++)
        {
            field.Begin(t);
            for (var i = 0; i < paths.Count; i++)
            {
                if (t < paths[i].Count)
                {
                    var left = (paths[i].Count - 1 - t) * speed;
                    FlyTo(field, (uint)i + 1, paths[i][Math.Max(t - 1, 0)], paths[i][t], MathF.Min(457f, left * GlidePath.Slope), speed);
                }
            }

            var angle = t * speed / hold.Radius;
            var at = hold.Ship + hold.Radius * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            FlyTo(field, 5, at - hold.Heading(at), at, 600f, speed, hold.Heading(at));
            field.Landings.Rank();
            field.ExpectNone(5);
            var landed = paths.FindAll(path => path.Count <= t).Count;
            for (var i = landed; i < paths.Count; i++)
            {
                var toGo = paths[i].Count - 1 - t;
                if (field.Landings.Of((uint)i + 1) != null || (toGo <= 65 && toGo >= 5))
                {
                    field.Expect((uint)i + 1, i + 1 - landed);
                }
            }
        }
    }

    /// <summary>
    /// AI aircraft recorded landing at Sandrift 36 in game version 0.35.4: a propeller aircraft, two of them with a vertical lander between, and
    /// another behind. They touched down at 173, 196, 204 and 211 s. From 25 s before each lands its number is right, but for the 5 s either
    /// side of a touchdown when the numbers move up.
    /// </summary>
    public static void RecordedLandingsAreNumbered()
    {
        var landings = new LandingEstimates<object>();
        var touchdowns = new Dictionary<uint, (float Time, float LandingSpeed)> { [130] = (173.3f, 50f), [137] = (195.9f, 50f), [143] = (204.0f, 65f), [136] = (211.1f, 55f) };
        var lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", "recorded-landings.txt"));
        for (var i = 0; i < lines.Length;)
        {
            var now = Row(lines[i])[0];
            Program.Expect(landings.Begin(1, now), $"no sample due at {now}");
            landings.AddEnd(Strip, false, new Vector2(27857, -19316), new Vector2(98, 1303), 135.6f);
            landings.AddEnd(Strip, true, new Vector2(27921, -18465), new Vector2(-98, -1303), 133.4f);
            for (; i < lines.Length && Row(lines[i]) is var row && row[0] == now; i++)
            {
                landings.Observe((uint)row[1], new Vector2(row[2], row[3]), row[4], row[5], row[6], row[7], touchdowns[(uint)row[1]].LandingSpeed);
            }

            landings.Rank();
            foreach (var (id, (time, _)) in touchdowns)
            {
                var ahead = 1;
                var touchingDown = false;
                foreach (var other in touchdowns.Values)
                {
                    ahead += other.Time < time && other.Time > now ? 1 : 0;
                    touchingDown |= MathF.Abs(other.Time - now) < 5f;
                }

                if (now < time - 25f || now > time || touchingDown)
                {
                    continue;
                }

                Program.Expect(landings.Of(id) is { Reverse: false } landing && landing.Place == ahead && MathF.Abs(landing.Arrival - time) < 6f,
                    $"{id} at {now}: expected #{ahead} at {time}, got {landings.Of(id)}");
            }
        }

        static float[] Row(string line) => Array.ConvertAll(line.Split(' '), value => float.Parse(value, CultureInfo.InvariantCulture));
    }

    private static void FlyTo(Field field, uint id, Vector2 from, Vector2 at, float height, float speed, Vector2? facing = null)
    {
        var way = facing ?? at - from;
        field.Fly(id, at.X, at.Y, height, speed, MathF.Atan2(way.X, way.Y) * 180f / MathF.PI);
    }

    /// <summary>Where an aircraft at this speed is each second along the path, to its last point.</summary>
    private static List<Vector2> EverySecond(ReadOnlySpan<Vector2> path, float speed)
    {
        var points = new List<Vector2> { path[0] };
        var spare = 0f;
        for (var i = 1; i < path.Length; i++)
        {
            var leg = Vector2.Distance(path[i - 1], path[i]);
            for (spare += leg; spare >= speed; spare -= speed)
            {
                points.Add(Vector2.Lerp(path[i], path[i - 1], (spare - speed) / leg));
            }
        }

        return points;
    }

    /// <summary>Slowing evenly from 145 to 70 m/s, 5.5 km takes 55.7 s, not the 37.9 s it takes at 145.</summary>
    public static void ArrivalAllowsForSlowingDown()
    {
        ExpectSeconds(5500, 145, 70, 55.7f);
        ExpectSeconds(5500, 60, 70, 91.7f);
        ExpectSeconds(400, 100, 70, 5.7f);
        ExpectSeconds(5000, 100, 0, 50f);
    }

    private static void ExpectSeconds(float meters, float speed, float landingSpeed, float expected)
    {
        var actual = LandingEstimates<object>.Seconds(meters, speed, landingSpeed);
        Program.Expect(System.MathF.Abs(actual - expected) < 0.05f, $"{meters} m from {speed} m/s expected {expected} s, got {actual}");
    }

    private static Field Approaching()
    {
        var field = new Field();
        for (var t = 0; t <= 2; t++)
        {
            field.Begin(t);
            field.Fly(1, -4000 + 100 * t, 0, 250 - 6 * t, 100, 90);
            field.Landings.Rank();
        }

        return field;
    }
}
