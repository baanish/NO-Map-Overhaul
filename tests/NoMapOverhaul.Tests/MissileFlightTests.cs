using System.Numerics;
using NoMapOverhaul.Hud;
using NoMapOverhaul.Tracking;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class MissileFlightTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("missile flight matches the rocket equation on a straight shot with no air or gravity", MatchesRocketEquation),
        ("missile flight reads blank for a missile that slows below its self-destruct speed short of the target", BlankWhenTooFar),
        ("missile flight takes longer off the nose, less against a closing target, and reads blank against one it can't catch", FollowsGeometry),
        ("a turn after the last fix cannot change the missile flight time", StaleTurn),
    };

    private const float Step = 0.02f;

    private static void StaleTurn()
    {
        var missile = AirToAir();
        var track = new TrackMotion();
        var position = Vector3.UnitZ * 8000f;
        var inbound = -Vector3.UnitZ * 100f;
        var turned = Vector3.UnitX * 150f;
        track.Read(position, 0f, 3f, inbound);
        float? Time(float spotted, Vector3 velocity)
        {
            var fix = track.Read(position, spotted, 6f, velocity);
            return MissileFlight.TimeOfFlight(missile, Shot(fix.Position, fix.Velocity));
        }

        var straight = Time(0f, inbound);
        Expect(straight.HasValue && Time(0f, turned) == straight, "hidden turn does not affect TOF");
        Expect(straight == MissileFlight.TimeOfFlight(missile, Shot(Vector3.UnitZ * 7800f, inbound)), "two seconds of drift");
        Expect(Time(6f, turned) > straight, "the turn affects TOF once seen");
    }

    /// <summary>A missile in still air with no lift, drag or gravity, so only the motor moves it.</summary>
    private static MissileProfile Vacuum() => new()
    {
        Name = "vacuum",
        Seeker = MissileSeekerKind.AntiRadiation,
        Mass = 200f,
        FinArea = 0.1f,
        Gravity = 0f,
        Torque = 20f,
        GLimit = 30f,
        MaxTurnRateDegrees = 40f,
        PidP = 1f,
        PidD = 0.1f,
        Motors = new[] { new MissileMotor(10000f, 5f, 50f, float.MaxValue, 0f) },
        Lift = SampledCurve.Sample(0f, MathF.PI, 2, _ => 0f),
        Drag = SampledCurve.Sample(0f, MathF.PI, 2, _ => 0f),
        AirDensity = SampledCurve.Sample(0f, 40f, 2, _ => 1f),
        GuidanceDelay = 1f,
        SelfDestructSpeed = 200f,
    };

    /// <summary>A missile with plausible air-to-air numbers: a 6 s motor, lift and drag curves, and a turn limit.</summary>
    private static MissileProfile AirToAir()
    {
        var missile = new MissileProfile
        {
            Name = "air to air",
            Seeker = MissileSeekerKind.Infrared,
            Mass = 150f,
            FinArea = 0.1f,
            SupersonicDrag = 0.5f,
            Torque = 40f,
            GLimit = 30f,
            MaxTurnRateDegrees = 40f,
            PidP = 1f,
            PidD = 0.1f,
            Motors = new[] { new MissileMotor(15000f, 6f, 60f, float.MaxValue, 0f) },
            Lift = SampledCurve.Sample(0f, MathF.PI, 181, a => MathF.Sin(2f * a) * 1.5f),
            Drag = SampledCurve.Sample(0f, MathF.PI, 181, a => 0.1f + 1.5f * MathF.Sin(a) * MathF.Sin(a)),
            AirDensity = SampledCurve.Sample(0f, 40f, 161, km => 1.225f * MathF.Exp(-km / 8.5f)),
            GuidanceDelay = 0.25f,
            MaxLead = 5f,
            SelfDestructSpeed = 200f,
        };
        missile.SeekerTopSpeed = MissileFlight.TopSpeed(missile, 0f);
        return missile;
    }

    private static MissileLaunch Shot(Vector3 target, Vector3 targetVelocity = default) =>
        new(new Vector3(0f, 3000f, 0f), new Vector3(0f, 0f, 250f), Vector3.UnitZ, new Vector3(0f, 3000f, 0f) + target, targetVelocity, Vector3.Zero, Step, topAttack: false);

    private static void MatchesRocketEquation()
    {
        const float v0 = 250f, m0 = 200f, rate = 10f, thrust = 10000f, burn = 5f, range = 10000f;
        var exhaust = thrust / rate;
        var burnt = m0 - rate * burn;
        var burnoutSpeed = v0 + exhaust * MathF.Log(m0 / burnt);
        var burnDistance = v0 * burn + exhaust * (burn * MathF.Log(m0) - (m0 * MathF.Log(m0) - m0 - (burnt * MathF.Log(burnt) - burnt)) / rate);
        var expected = burn + (range - burnDistance) / burnoutSpeed;

        var time = MissileFlight.TimeOfFlight(Vacuum(), Shot(new Vector3(0f, 0f, range)));
        Expect(time.HasValue, "a straight shot in a vacuum reaches the target");
        Expect(MathF.Abs(time!.Value - expected) < 2f * Step, $"expected {expected:0.00} s, got {time.Value:0.00} s");
    }

    private static void BlankWhenTooFar()
    {
        var missile = AirToAir();
        Expect(MissileFlight.TimeOfFlight(missile, Shot(new Vector3(0f, 0f, 8000f))).HasValue, "8 km straight ahead is in reach");
        Expect(MissileFlight.TimeOfFlight(missile, Shot(new Vector3(0f, 0f, 60000f))) is null, "60 km is out of reach and reads blank");
    }

    private static void FollowsGeometry()
    {
        var missile = AirToAir();
        var ahead = MissileFlight.TimeOfFlight(missile, Shot(new Vector3(0f, 0f, 4000f)));
        var abeam = MissileFlight.TimeOfFlight(missile, Shot(new Vector3(4000f, 0f, 0f)));
        Expect(ahead.HasValue && abeam.HasValue, "both shots reach the target");
        Expect(abeam!.Value > ahead!.Value + 1f, $"turning 90 degrees first takes longer: {ahead.Value:0.0} s ahead, {abeam.Value:0.0} s abeam");

        var still = MissileFlight.TimeOfFlight(missile, Shot(new Vector3(0f, 0f, 8000f)));
        var closing = MissileFlight.TimeOfFlight(missile, Shot(new Vector3(0f, 0f, 8000f), new Vector3(0f, 0f, -250f)));
        var running = MissileFlight.TimeOfFlight(missile, Shot(new Vector3(0f, 0f, 8000f), new Vector3(0f, 0f, 700f)));
        Expect(closing.HasValue && still.HasValue && closing.Value < still.Value, "a target flying at the missile is reached sooner");
        Expect(running is null, "a target running away faster than the missile flies can't be caught and reads blank");
    }
}
