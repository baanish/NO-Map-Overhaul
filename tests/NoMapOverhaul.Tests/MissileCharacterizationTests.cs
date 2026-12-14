using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using NoMapOverhaul.Hud;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>
/// Stock missiles against launches recorded in game. <c>Fixtures/missile-profiles.txt</c> holds the mod's own log lines for
/// each missile type (its "Missile ETA profile" line) and the air density, read from the game by <see cref="MissileProfiles"/>.
/// Each shot below is one recorded launch from a KR-67: where the missile left, how it
/// and the aircraft's nose were moving, where the target was and how it moved, all as the mod logged them at launch, and
/// the time the missile flew until it hit.
/// </summary>
internal static class MissileCharacterizationTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("missile flight pins stock missiles' predicted times within 5% (at least 0.5 s) of recorded launches", MatchesRecordedLaunches),
        ("the coarser Estimate precisions keep every recorded launch within a second (±1 s) and a second and a half (Rough) of the time it flew", CoarserPrecisionsMatchRecordedLaunches),
        ("a missile estimate costs under 0.15 ms and allocates only its setup, however long the flight", StaysCheap),
    };

    /// <summary>The tolerance: 5% of the flown time, and never tighter than half a second.</summary>
    private static float Tolerance(float flown) => MathF.Max(0.05f * flown, 0.5f);

    private sealed record RecordedShot(string Missile, Vector3 From, Vector3 Velocity, Vector3 Nose, Vector3 Target, Vector3 TargetVelocity, float Predicted, float Flown);

    /// <summary>
    /// The recorded launches. <c>Predicted</c> is the model's time for the shot, pinned to a hundredth of a second so a
    /// change to the model shows here; <c>Flown</c> is the time the missile flew in game. The air shots are at CI-22s, flying
    /// away from IRM-S2 shots and at the launching aircraft for AAM-29 shots. The ground targets stood still; their launches
    /// were logged by range and heights alone, so they're placed straight ahead of a level aircraft.
    /// </summary>
    private static readonly RecordedShot[] Shots =
    {
        new("IRM-S2", new(27342.96f, 2998.283f, -24991.75f), new(-0.059f, -2.102f, 233.208f), new(0f, 0.031f, 1f),
            new(27341.55f, 2992.049f, -22197.19f), new(0.211f, 0.539f, 118.842f), 4.58f, 4.6f),
        new("IRM-S2", new(27342.92f, 2999.289f, -24857.2f), new(-0.058f, -3.706f, 236.084f), new(0f, 0.027f, 1f),
            new(27341.39f, 2994.401f, -19157.19f), new(0.141f, 0.798f, 120.403f), 10.37f, 10.3f),
        new("AAM-29 Scythe", new(27341.84f, 2999.07f, -24979.37f), new(-0.063f, -1.171f, 233.566f), new(0f, 0.03f, 1f),
            new(27338.32f, 2991.937f, -10724.49f), new(-0.239f, 0.613f, -118.737f), 13.50f, 13.6f),
        new("AAM-29 Scythe", new(27341.88f, 2998.895f, -25094.73f), new(-0.047f, -0.962f, 231.314f), new(0f, 0.034f, 0.999f),
            new(27335.51f, 2993.54f, 9249.063f), new(-0.246f, 0.407f, -119.074f), 35.12f, 35.6f),
        Ahead("ARAD-116", 14238f, 2998f, 242f, 102f, 16.68f, 16.7f),
        Ahead("AGM-68", 5273f, 3000f, 278f, 123f, 9.79f, 9.9f),
        Ahead("AGM-68", 5987f, 2999f, 325f, 102f, 10.26f, 10.5f),
        new("AGM-68", new(88961.36f, 1496.548f, 43213.7f), new(-0.137f, -3.881f, 268.971f), new(-0.001f, 0.022f, 1f),
            new(88961.88f, 6.249f, 57748.41f), new(-0.002f, 0f, 0.157f), 29.74f, 30.3f),
        new("Tusko-B (HE)", new(88965.69f, 1496.905f, 44576f), new(-0.254f, -4.176f, 284.774f), new(-0.003f, 0.018f, 1f),
            new(88961.77f, 6.107f, 57726.58f), new(-0.002f, 0f, 0.108f), 21.16f, 21.2f),
        new("Tusko-B (HE)", new(-27271.07f, 1128.111f, -3983.354f), new(-391.919f, -13.443f, -206.962f), new(-0.884f, -0.015f, -0.468f),
            new(-36484.84f, 114f, -10465.03f), Vector3.Zero, 16.31f, 16.5f),
        new("AGM-68", new(748.534f, 3489.354f, 23946.33f), new(-340.73f, -3.57f, 122.764f), new(-0.941f, 0.002f, 0.337f),
            new(-17807.1f, 140.839f, 32158f), Vector3.Zero, 38.28f, 38.5f),
        new("AAM-29 Scythe", new(6068.981f, 3286.906f, 22063.46f), new(-270.059f, 11.414f, 94.788f), new(-0.941f, 0.072f, 0.33f),
            new(-17807.1f, 140.839f, 32158f), Vector3.Zero, 28.08f, 27.7f),
    };

    private static void CoarserPrecisionsMatchRecordedLaunches()
    {
        var profiles = LoadProfiles();
        var failures = new List<string>();
        foreach (var (precision, within) in new[] { (EstimatePrecision.WithinASecond, 1f), (EstimatePrecision.Rough, 1.5f) })
        {
            foreach (var shot in Shots)
            {
                var launch = new MissileLaunch(shot.From, shot.Velocity, shot.Nose, shot.Target, shot.TargetVelocity, Vector3.Zero, 0.02f, topAttack: false);
                var time = MissileFlight.TimeOfFlight(profiles[shot.Missile], launch, FlightSteps.For(precision));
                var line = $"{precision} {shot.Missile} at {Vector3.Distance(shot.From, shot.Target):0} m: predicted {(time.HasValue ? time.Value.ToString("0.00", CultureInfo.InvariantCulture) : "blank")}, flew {shot.Flown:0.0}";
                Console.WriteLine("  " + line);
                if (!time.HasValue || MathF.Abs(time.Value - shot.Flown) > within)
                {
                    failures.Add(line);
                }
            }
        }

        Expect(failures.Count == 0, "outside the precision's reach: " + string.Join("; ", failures));
    }

    private static RecordedShot Ahead(string missile, float range, float fromAltitude, float speed, float toAltitude, float predicted, float flown)
    {
        var climb = toAltitude - fromAltitude;
        return new(missile, new(0f, fromAltitude, 0f), new(0f, 0f, speed), Vector3.UnitZ,
            new(0f, toAltitude, MathF.Sqrt(range * range - climb * climb)), Vector3.Zero, predicted, flown);
    }

    private static void MatchesRecordedLaunches()
    {
        var profiles = LoadProfiles();
        var failures = new List<string>();
        foreach (var shot in Shots)
        {
            var launch = new MissileLaunch(shot.From, shot.Velocity, shot.Nose, shot.Target, shot.TargetVelocity, Vector3.Zero, 0.02f, topAttack: false);
            var time = MissileFlight.TimeOfFlight(profiles[shot.Missile], launch);
            var line = $"{shot.Missile} at {Vector3.Distance(shot.From, shot.Target):0} m: predicted {(time.HasValue ? time.Value.ToString("0.00", CultureInfo.InvariantCulture) : "blank")}, pinned {shot.Predicted:0.00}, flew {shot.Flown:0.0}";
            Console.WriteLine("  " + line);
            if (!time.HasValue || MathF.Abs(time.Value - shot.Predicted) > 0.01f || MathF.Abs(time.Value - shot.Flown) > Tolerance(shot.Flown))
            {
                failures.Add(line);
            }
        }

        Expect(failures.Count == 0, "outside tolerance or off its pin: " + string.Join("; ", failures));
    }

    /// <summary>
    /// The longest recorded shot (AAM-29, 35 s) and the shortest (IRM-S2, 4.6 s), each timed as the best of several
    /// batches after a warm-up, so a pause on a busy machine doesn't count. The budgets leave several times the headroom
    /// a typical machine needs. The two AAM-29 shots, 13.6 s and 35 s, allocate the same: only the flight's own setup.
    /// </summary>
    private static void StaysCheap()
    {
        var profiles = LoadProfiles();
        foreach (var (shot, budgetMicroseconds) in new[] { (Shots[3], 150.0), (Shots[0], 60.0) })
        {
            var launch = Launch(shot);
            for (var i = 0; i < 30; i++)
            {
                MissileFlight.TimeOfFlight(profiles[shot.Missile], launch);
            }

            var microseconds = double.MaxValue;
            for (var batch = 0; batch < 5; batch++)
            {
                const int runs = 10;
                var watch = System.Diagnostics.Stopwatch.StartNew();
                for (var i = 0; i < runs; i++)
                {
                    MissileFlight.TimeOfFlight(profiles[shot.Missile], launch);
                }

                microseconds = Math.Min(microseconds, watch.Elapsed.TotalMilliseconds * 1000.0 / runs);
            }

            Console.WriteLine($"  {shot.Missile} {shot.Flown:0.0} s shot: {microseconds:0} us per estimate");
            Expect(microseconds < budgetMicroseconds, $"{shot.Missile} estimate took {microseconds:0} us, over its {budgetMicroseconds:0} us budget");
        }

        var bytes = new[] { Shots[2], Shots[3] }.Select(shot => AllocatedPerEstimate(profiles[shot.Missile], Launch(shot))).ToArray();
        Console.WriteLine($"  AAM-29 Scythe 13.6 s and 35.6 s shots: {bytes[0]} and {bytes[1]} bytes per estimate");
        Expect(bytes[0] == bytes[1], $"the 35.6 s flight allocated {bytes[1]} bytes and the 13.6 s one {bytes[0]}: something in the loop allocates");
    }

    private static MissileLaunch Launch(RecordedShot shot) =>
        new(shot.From, shot.Velocity, shot.Nose, shot.Target, shot.TargetVelocity, Vector3.Zero, 0.02f, topAttack: false);

    private static long AllocatedPerEstimate(MissileProfile profile, MissileLaunch launch)
    {
        const int runs = 20;
        MissileFlight.TimeOfFlight(profile, launch);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < runs; i++)
        {
            MissileFlight.TimeOfFlight(profile, launch);
        }

        return (GC.GetAllocatedBytesForCurrentThread() - before) / runs;
    }

    private static Dictionary<string, MissileProfile> LoadProfiles()
    {
        var lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", "missile-profiles.txt"));
        var density = Curve(0f, 40f, lines.Single(l => l.StartsWith("Missile ETA air density every 250 m: ", StringComparison.Ordinal)).Split(": ")[1]);
        var profiles = new Dictionary<string, MissileProfile>();
        foreach (var line in lines.Where(l => l.StartsWith("Missile ETA profile ", StringComparison.Ordinal)))
        {
            var profile = Parse(line, density);
            profiles[profile.Name] = profile;
        }

        return profiles;
    }

    /// <summary>Reads one "Missile ETA profile" log line, the format <c>MissileProfiles.Describe</c> writes.</summary>
    private static MissileProfile Parse(string line, SampledCurve density)
    {
        var name = Regex.Match(line, "^Missile ETA profile (.+?): ").Groups[1].Value;
        float F(string pattern) => float.Parse(Regex.Match(line, pattern).Groups[1].Value, CultureInfo.InvariantCulture);
        const string number = @"([-0-9.E+]+)";
        var motors = Regex.Match(line, @"motors \[(.*?)\]").Groups[1].Value.Split("; ").Select(m =>
        {
            var v = Regex.Match(m, $"^{number} N {number} s {number} kg top {number} delay {number}$").Groups;
            float G(int i) => float.Parse(v[i].Value, CultureInfo.InvariantCulture);
            return new MissileMotor(G(1), G(2), G(3), G(4), G(5));
        }).ToArray();
        var pid = Regex.Match(line, $"PID {number}/{number}/{number}").Groups;
        var damping = Regex.Match(line, $"damping {number}/{number}").Groups;
        var topAttack = Regex.Match(line, $"top attack {number} {number} {number} {number}").Groups;
        return new MissileProfile
        {
            Name = name,
            Seeker = Enum.Parse<MissileSeekerKind>(Regex.Match(line, @"^Missile ETA profile .+?: (\w+),").Groups[1].Value),
            Mass = F($"mass {number}"),
            FinArea = F($"fins {number}"),
            FoldingFins = line.Contains(" folding,", StringComparison.Ordinal),
            SupersonicDrag = F($"supersonic {number}"),
            LinearDamping = float.Parse(damping[1].Value, CultureInfo.InvariantCulture),
            AngularDamping = float.Parse(damping[2].Value, CultureInfo.InvariantCulture),
            MaxAngularSpeed = F($"max spin {number}"),
            Gravity = F($"gravity {number}"),
            Torque = F($"torque {number}"),
            GLimit = F($", g {number}"),
            MaxTurnRateDegrees = F($"turn {number}"),
            PidP = float.Parse(pid[1].Value, CultureInfo.InvariantCulture),
            PidI = float.Parse(pid[2].Value, CultureInfo.InvariantCulture),
            PidD = float.Parse(pid[3].Value, CultureInfo.InvariantCulture),
            Motors = motors,
            GuidanceDelay = F($"guidance {number}"),
            FinDelay = F($"fins at {number}"),
            ArmDelay = F($"arm {number}"),
            LoftAmount = F($"loft {number}"),
            MaxLead = F($"lead {number}"),
            MaxTargetSpeed = F($"max target speed {number}"),
            SeekerTopSpeed = F($"seeker top {number}"),
            SelfDestructSpeed = F($"self-destruct {number}"),
            TopAttackAmount = float.Parse(topAttack[1].Value, CultureInfo.InvariantCulture),
            TopAttackMinRange = float.Parse(topAttack[2].Value, CultureInfo.InvariantCulture),
            TopAttackMaxRange = float.Parse(topAttack[3].Value, CultureInfo.InvariantCulture),
            TopAttackTooCloseRange = float.Parse(topAttack[4].Value, CultureInfo.InvariantCulture),
            Lift = Curve(0f, MathF.PI, Regex.Match(line, "lift ([^ ]+), drag").Groups[1].Value),
            Drag = Curve(0f, MathF.PI, Regex.Match(line, "drag ([^ ]+)$").Groups[1].Value),
            AirDensity = density,
        };
    }

    private static SampledCurve Curve(float from, float to, string samples) =>
        new(from, to, samples.Split(',').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray());
}
