using System;
using System.Collections.Generic;
using System.Numerics;

namespace NoMapOverhaul.Runways;

/// <summary>
/// Which runway end each aircraft is landing on and its place in line there, worked out only from how it flies.
/// Every aircraft is sampled at the same moment, once in <see cref="SampleSeconds"/>, so two aircraft can't swap places
/// without one passing the other. <typeparamref name="T"/> is the game's runway.
/// </summary>
internal sealed class LandingEstimates<T> where T : class
{
    public const float SampleSeconds = 1f;

    /// <summary>With a longer gap than this since the last sample, every aircraft starts over.</summary>
    public const float MaxGapSeconds = 3f;

    /// <summary>Samples in a row that must point to the same end before it shows.</summary>
    public const int MinHits = 2;

    /// <summary>Slower than this it's on the ground or hovering.</summary>
    public const float MinSpeed = 25f;

    /// <summary>Climbing faster than this, in meters per second, it isn't coming in to land.</summary>
    public const float MaxClimb = 20f;

    /// <summary>On final closer than this to the touchdown point, it has to descend by <see cref="MinSink"/>.</summary>
    public const float DescentMeters = 2500f;

    /// <summary>In meters per second. An aircraft flying level that close in is going around or passing over.</summary>
    public const float MinSink = 1f;

    /// <summary>Once shown, an estimate lasts through this many samples in a row that don't point to an end.</summary>
    public const int MaxMisses = 3;

    /// <summary>The highest an arrival can be above the runway: this share of its distance, plus <see cref="CeilingMeters"/>.</summary>
    public const float CeilingSlope = 0.12f;

    public const float CeilingMeters = 100f;

    /// <summary>On final its path over the ground points within this many degrees of the touchdown point.</summary>
    public const float AimDegrees = 8f;

    /// <summary>Closer than this to the touchdown point, a path this far to the side of it still counts as aimed at it.</summary>
    public const float AimMeters = 100f;

    /// <summary>Before final it flies straight at the extended centre line, to meet it this far out from the touchdown point.</summary>
    public const float JoinMinOut = 1500f;

    public const float JoinMaxOut = 7000f;

    /// <summary>
    /// The furthest it can be from where it meets the centre line. The landing queue's holding circle at the default
    /// Downwind offset is over 9 km from the centre line wherever a pilot on it faces the line, so nobody waiting there gets a place.
    /// </summary>
    public const float JoinMaxMeters = 9000f;

    /// <summary>Turning onto final, it can pass this far beyond the centre line.</summary>
    public const float OvershootMeters = 1000f;

    /// <summary>It meets the centre line at an angle to the landing direction between these, in degrees.</summary>
    public const float JoinMinDegrees = 5f;

    public const float JoinMaxDegrees = 110f;

    /// <summary>Turning faster than this, in degrees a second, it isn't flying straight.</summary>
    public const float JoinMaxTurn = 4f;

    /// <summary>An arrival is down to its landing speed by here, in meters from the touchdown point.</summary>
    public const float SettledMeters = 500f;

    private readonly List<End> _ends = new();
    private Dictionary<uint, Sample> _previous = new();
    private Dictionary<uint, Sample> _current = new();
    private readonly List<(uint Id, Sample Sample)> _line = new();
    private int _session;
    private float _now = float.NegativeInfinity;
    private float _elapsed;

    private readonly struct End
    {
        public End(T strip, bool reverse, Vector2 touchdown, Vector2 landing, float elevation)
        {
            Strip = strip;
            Reverse = reverse;
            Touchdown = touchdown;
            Landing = landing;
            Elevation = elevation;
        }

        public T Strip { get; }
        public bool Reverse { get; }
        public Vector2 Touchdown { get; }
        public Vector2 Landing { get; }
        public float Elevation { get; }
    }

    private struct Sample
    {
        public Vector2 Position;
        public float Altitude;
        public Vector2 Velocity;
        public float Climb;
        public bool Straight;
        public T? Strip;
        public bool Reverse;
        public int Hits;
        public int Misses;
        public float Arrival;
        public int Place;

        public readonly bool Shows(T strip, bool reverse) => Hits >= MinHits && Strip == strip && Reverse == reverse;
    }

    public void Clear()
    {
        _previous.Clear();
        _current.Clear();
        _ends.Clear();
        _now = float.NegativeInfinity;
    }

    /// <summary>True when a new sample is due, after which the caller adds every runway end and aircraft and calls <see cref="Rank"/>.</summary>
    public bool Begin(int session, float now)
    {
        var gap = now - _now;
        if (session == _session && gap >= 0f && gap < SampleSeconds)
        {
            return false;
        }

        if (session != _session || !(gap >= 0f && gap <= MaxGapSeconds))
        {
            Clear();
        }

        _elapsed = gap;
        _session = session;
        _now = now;
        (_previous, _current) = (_current, _previous);
        _current.Clear();
        _ends.Clear();
        return true;
    }

    /// <param name="touchdown">The game's touchdown point on this end, global meters: X east, Y north.</param>
    /// <param name="landing">The landing direction, any length.</param>
    /// <param name="elevation">The end's height above sea level, meters.</param>
    public void AddEnd(T strip, bool reverse, Vector2 touchdown, Vector2 landing, float elevation)
    {
        if (landing.LengthSquared() > 1f && float.IsFinite(landing.LengthSquared()))
        {
            _ends.Add(new End(strip, reverse, touchdown, Vector2.Normalize(landing), elevation));
        }
    }

    /// <param name="altitude">Meters above sea level.</param>
    /// <param name="radarAltitude">Meters above the ground below.</param>
    /// <param name="landingSpeed">The speed the aircraft type touches down at, meters per second.</param>
    /// <param name="pick">The end its pilot picked, the only one it's checked against, or null to check them all.</param>
    public void Observe(uint id, Vector2 position, float altitude, float radarAltitude, float speed, float heading, float landingSpeed,
        (T Strip, bool Reverse)? pick = null)
    {
        var next = new Sample { Position = position, Altitude = altitude };
        if (_previous.TryGetValue(id, out var last) && speed >= MinSpeed)
        {
            next.Velocity = (position - last.Position) / _elapsed;
            next.Climb = (altitude - last.Altitude) / _elapsed;
            next.Straight = last.Velocity != default && Vector2.Dot(last.Velocity, next.Velocity) >=
                last.Velocity.Length() * next.Velocity.Length() * MathF.Cos(JoinMaxTurn * _elapsed * MathF.PI / 180f);
            var best = float.PositiveInfinity;
            foreach (var end in _ends)
            {
                if ((pick is { } picked && (picked.Strip != end.Strip || picked.Reverse != end.Reverse)) ||
                    Remaining(end, next, last.Shows(end.Strip, end.Reverse), radarAltitude, heading, out var miss) is not { } distance || miss >= best)
                {
                    continue;
                }

                best = miss;
                next.Strip = end.Strip;
                next.Reverse = end.Reverse;
                next.Arrival = _now + Seconds(distance, speed, landingSpeed);
            }

            if (next.Strip != null)
            {
                next.Hits = last.Strip == next.Strip && last.Reverse == next.Reverse ? last.Hits + 1 : 1;
            }
            else if (last.Hits >= MinHits && last.Misses < MaxMisses && next.Climb <= MaxClimb && (pick is not { } chosen || last.Shows(chosen.Strip, chosen.Reverse)))
            {
                next.Strip = last.Strip;
                next.Reverse = last.Reverse;
                next.Hits = last.Hits;
                next.Misses = last.Misses + 1;
                next.Arrival = last.Arrival;
            }
        }

        _current[id] = next;
    }

    /// <summary>
    /// Meters left to fly to the touchdown point, or null when the aircraft isn't landing on this end. It is when it's on final and aimed at
    /// the touchdown point, or flying straight at the centre line further out. An end already <paramref name="shown"/> also
    /// stays through the turn onto final. The end with the smallest <paramref name="miss"/> is the likeliest.
    /// </summary>
    private static float? Remaining(in End end, in Sample now, bool shown, float radarAltitude, float heading, out float miss)
    {
        var toTouchdown = end.Touchdown - now.Position;
        var along = Vector2.Dot(toTouchdown, end.Landing);
        var side = toTouchdown - along * end.Landing;
        var cross = side.Length();
        var distance = toTouchdown.Length();
        var speed = now.Velocity.Length();
        miss = cross;
        if (along <= 0f || speed <= 0f || now.Climb > MaxClimb || now.Altitude - end.Elevation > CeilingMeters + distance * CeilingSlope)
        {
            return null;
        }

        var ahead = Vector2.Dot(now.Velocity, end.Landing) / speed;
        if (GlidePath.OnFinal(now.Position, heading, radarAltitude, end.Touchdown, end.Landing))
        {
            if (along < DescentMeters && now.Climb > -MinSink)
            {
                return null;
            }

            var aim = MathF.Abs(toTouchdown.X * now.Velocity.Y - toTouchdown.Y * now.Velocity.X) / speed;
            if (shown || aim <= MathF.Max(AimMeters, distance * MathF.Sin(AimDegrees * MathF.PI / 180f)))
            {
                miss = MathF.Min(cross, aim);
                return ahead > 0f ? distance : null;
            }
        }

        if (radarAltitude < GlidePath.MinHeightMeters || ahead < MathF.Cos(JoinMaxDegrees * MathF.PI / 180f))
        {
            return null;
        }

        var closing = cross > 0f ? Vector2.Dot(now.Velocity, side) / (speed * cross) : 0f;
        if (shown && along >= JoinMinOut && (closing >= 0f || cross <= OvershootMeters))
        {
            var turn = cross / MathF.Max(closing, 0.7f);
            return turn + MathF.Max(along - turn * ahead, 0f);
        }

        if (!now.Straight || closing < MathF.Sin(JoinMinDegrees * MathF.PI / 180f))
        {
            return null;
        }

        var join = cross / closing;
        var outward = along - join * ahead;
        return join <= JoinMaxMeters && outward >= JoinMinOut && outward <= JoinMaxOut ? join + outward : null;
    }

    /// <summary>
    /// The time to fly that far while slowing evenly over the ground, as the game's AI does, from the speed now to landing speed
    /// <see cref="SettledMeters"/> before the touchdown point.
    /// </summary>
    internal static float Seconds(float meters, float speed, float landingSpeed)
    {
        if (!(landingSpeed > 0f) || speed <= landingSpeed * 1.01f)
        {
            return meters / speed;
        }

        var settled = MathF.Min(meters, SettledMeters);
        return settled / landingSpeed + (meters - settled) * MathF.Log(speed / landingSpeed) / (speed - landingSpeed);
    }

    /// <summary>Numbers the aircraft landing on each end by when they'll get there. Equal times go to the lower unit ID.</summary>
    public void Rank()
    {
        _line.Clear();
        foreach (var pair in _current)
        {
            if (pair.Value.Hits >= MinHits)
            {
                _line.Add((pair.Key, pair.Value));
            }
        }

        foreach (var (id, sample) in _line)
        {
            var ranked = sample;
            ranked.Place = 1;
            foreach (var (otherId, other) in _line)
            {
                if (other.Strip == sample.Strip && other.Reverse == sample.Reverse &&
                    (other.Arrival < sample.Arrival || (other.Arrival == sample.Arrival && otherId < id)))
                {
                    ranked.Place++;
                }
            }

            _current[id] = ranked;
        }
    }

    /// <summary>The end this aircraft is landing on, its place in line there from 1, and when it gets there in the caller's time, or null.</summary>
    public (T Strip, bool Reverse, int Place, float Arrival)? Of(uint id) =>
        _current.TryGetValue(id, out var sample) && sample.Place > 0 && sample.Strip is { } strip
            ? (strip, sample.Reverse, sample.Place, sample.Arrival)
            : null;

    /// <summary>Its place in line at this end, or null while the last sample has it landing on another, as just after its pilot picks a new one.</summary>
    public int? PlaceOn(uint id, T strip, bool reverse) =>
        Of(id) is { } landing && landing.Strip == strip && landing.Reverse == reverse ? landing.Place : null;
}
