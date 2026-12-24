using System.Numerics;

namespace NoMapOverhaul.Runways;

/// <summary>
/// A carrier's orbit and its turn in from astern, in meters, X east and Y north. The orbit is a circle round the middle
/// of the landing deck, flown the way the circuit turns: counter-clockwise with a left-hand circuit, clockwise with a
/// right-hand one. For an aeroplane it's <see cref="PlaneRadiusMeters"/> with a jet's turn, and for an aircraft that
/// can hover <see cref="VtolRadiusMeters"/> with the turn at <see cref="ApproachPattern.VtolKnots"/>, each as wide as
/// its circuit. The turn in leaves the orbit astern of the ship, on the circuit's side of the deck, and turns at the
/// same radius onto the extended centre line of the deck, which it meets <c>sqrt((r - R)² - R²)</c> astern of the
/// middle of the deck: about 2 nm for an aeroplane and 0.76 nm for an aircraft that can hover.
/// <para>
/// <see cref="Hold"/> is the same kind of circle for a pilot waiting for a slot in the landing queue, on land and at a
/// carrier. It has no turn in. The ship's orbit can't be the hold, since it crosses final where the queue turns onto it.
/// </para>
/// </summary>
public readonly struct CarrierOrbit
{
    /// <summary>An aeroplane's orbit radius: 2.5 nm, the middle of the 2 to 3 nm a carrier orbit is flown at.</summary>
    public const float PlaneRadiusMeters = 2.5f * 1852f;

    /// <summary>An aircraft that can hover orbits at 1 nm, as wide as its circuit.</summary>
    public const float VtolRadiusMeters = 1f * 1852f;

    /// <summary>The holding circle's radius: 1.5 nm.</summary>
    public const float HoldRadiusMeters = 1.5f * 1852f;

    private CarrierOrbit(Vector2 ship, Vector2 landing, bool left, float radius, float turn)
    {
        Ship = ship;
        Radius = radius;
        TurnRadius = turn;
        Left = left;
        var side = left ? new Vector2(-landing.Y, landing.X) : new Vector2(landing.Y, -landing.X);
        RollOut = ship - landing * RollOutDistance(radius, turn);
        TurnCenter = RollOut + side * turn;
        Leave = ship + (TurnCenter - ship) * (radius / (radius - turn));
        Sweep = TurnPath.TurnAngle(Heading(Leave), landing);
    }

    /// <summary>The middle of the landing deck, which the orbit is centred on.</summary>
    public Vector2 Ship { get; }

    public float Radius { get; }

    public float TurnRadius { get; }

    /// <summary>True for a counter-clockwise orbit, with a left-hand circuit.</summary>
    public bool Left { get; }

    /// <summary>Where the turn in leaves the orbit.</summary>
    public Vector2 Leave { get; }

    /// <summary>The centre of the turn in.</summary>
    public Vector2 TurnCenter { get; }

    /// <summary>How far the turn in turns, in radians, positive to the left.</summary>
    public float Sweep { get; }

    /// <summary>Where the turn in rolls out on the extended centre line of the deck.</summary>
    public Vector2 RollOut { get; }

    /// <summary>How far astern of the middle of the deck a turn of <paramref name="turn"/> off an orbit of <paramref name="radius"/> rolls out.</summary>
    public static float RollOutDistance(float radius, float turn) => System.MathF.Sqrt((radius - turn) * (radius - turn) - turn * turn);

    /// <param name="threshold">The deck's landing end, at the stern.</param>
    /// <param name="farEnd">The deck's other end, toward the bow.</param>
    /// <param name="left">The circuit's side: true for left-hand, which flies the orbit counter-clockwise.</param>
    /// <param name="vtol">True for an aircraft that can hover, which flies the smaller orbit.</param>
    public static CarrierOrbit Of(Vector2 threshold, Vector2 farEnd, bool left, bool vtol) =>
        new((threshold + farEnd) * 0.5f, Vector2.Normalize(farEnd - threshold), left, vtol ? VtolRadiusMeters : PlaneRadiusMeters,
            vtol ? TurnPath.Radius(ApproachPattern.VtolKnots) : TurnPath.RadiusMeters);

    /// <summary>
    /// The holding circle for a pilot waiting to land, on the pattern side abeam the threshold. Its near edge is half an
    /// offset outside downwind, past the room <see cref="ApproachGuidance"/> and <see cref="GlidePath"/> give the
    /// circuit, so it's clear of every slot's legs, both finals of a parallel pair and the 45 degree entry to midfield
    /// downwind. It's flown against the circuit's turn, so its near side runs the way downwind does.
    /// </summary>
    /// <param name="offset">The Downwind offset setting, for an aircraft that can hover too, so its hold is clear of a jet's circuit to the same deck.</param>
    public static CarrierOrbit Hold(Vector2 threshold, Vector2 farEnd, bool left, float offset) =>
        new(threshold + ApproachPattern.Side(threshold, farEnd, left) * (offset * 1.5f + HoldRadiusMeters), Vector2.Normalize(farEnd - threshold), !left,
            HoldRadiusMeters, TurnPath.RadiusMeters);

    /// <summary>
    /// The first point to fly to from <paramref name="from"/> so the way to <paramref name="to"/> goes round the hold:
    /// past its side nearest downwind, which runs the same way, or a turn's radius clear of its outside, which runs the
    /// other way, when that's shorter. It's <paramref name="to"/> itself when
    /// the straight line is clear, and for a pilot in the hold or within a turn of it.
    /// </summary>
    /// <param name="side">The side of the runway the hold is on.</param>
    /// <param name="room">How far off the hold's edge the near point is.</param>
    public Vector2 Round(Vector2 from, Vector2 to, Vector2 landing, Vector2 side, float room)
    {
        var (reach, offset, path) = (Radius + TurnRadius, from - Ship, Vector2.Normalize(to - from));
        var (past, outside) = (Vector2.Dot(offset, landing), Vector2.Dot(offset, side));
        if (offset.Length() <= reach || Vector2.Dot(offset, path) >= 0f || System.Math.Abs(offset.X * path.Y - offset.Y * path.X) >= (outside < reach ? Radius : reach))
        {
            return to;
        }

        var near = Ship + landing * reach - side * (Radius + room);
        var outer = Ship + (side - landing) * reach;
        return outside >= reach && (past < reach || Vector2.Distance(from, outer) + Vector2.Distance(outer, to) < Vector2.Distance(from, near) + Vector2.Distance(near, to))
            ? outer : near;
    }

    /// <summary>The heading flown at <paramref name="point"/> on the orbit.</summary>
    public Vector2 Heading(Vector2 point)
    {
        var radial = Vector2.Normalize(point - Ship);
        return Left ? new Vector2(-radial.Y, radial.X) : new Vector2(radial.Y, -radial.X);
    }

    /// <summary>
    /// Where a straight line from <paramref name="aircraft"/> meets the orbit going its way, or null within a turn's
    /// radius of the orbit or inside it.
    /// </summary>
    public Vector2? Entry(Vector2 aircraft)
    {
        var distance = Vector2.Distance(aircraft, Ship);
        if (distance <= Radius + TurnRadius)
        {
            return null;
        }

        var radial = (aircraft - Ship) / distance;
        var angle = System.MathF.Acos(Radius / distance) * (Left ? 1f : -1f);
        var (sin, cos) = (System.MathF.Sin(angle), System.MathF.Cos(angle));
        return Ship + new Vector2(radial.X * cos - radial.Y * sin, radial.X * sin + radial.Y * cos) * Radius;
    }
}
