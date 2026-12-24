using System.Numerics;

namespace NoMapOverhaul.Runways;

/// <summary>Which way into the pattern <see cref="ApproachGuidance"/> points the pilot.</summary>
public enum JoinKind
{
    /// <summary>Already in the circuit or on final, where the pattern itself is the guide.</summary>
    None,

    /// <summary>Out in front of the runway: line up on the extended centre line at <see cref="ApproachGuidance.LineUpMeters"/>.</summary>
    StraightIn,

    /// <summary>On the pattern side: a 45 degree entry onto downwind abeam the runway's middle.</summary>
    Downwind45,

    /// <summary>On the other side: cross over the runway's middle and turn onto downwind there.</summary>
    MidfieldCrosswind,

    /// <summary>Join a circle the way it's flown: a carrier's orbit, or the hold while waiting for a slot (<see cref="CarrierOrbit"/>).</summary>
    Orbit,

    /// <summary>In the landing queue behind slot 1: line up with the upwind leg, to break at the slot's own place.</summary>
    Upwind,
}

/// <summary>
/// A way into the pattern: fly to <see cref="Waypoint"/>, then on to <see cref="Join"/>, and turn there onto
/// <see cref="Onward"/>, the heading of the leg joined. A straight-in, an orbit join, and a route whose waypoint is
/// already behind the aircraft have the two the same.
/// </summary>
public readonly struct JoinRoute
{
    public JoinRoute(JoinKind kind, Vector2 waypoint, Vector2 join, Vector2 onward)
    {
        Kind = kind;
        Waypoint = waypoint;
        Join = join;
        Onward = onward;
    }

    public JoinKind Kind { get; }
    public Vector2 Waypoint { get; }
    public Vector2 Join { get; }
    public Vector2 Onward { get; }
}

/// <summary>
/// The way from the aircraft into the targeted end's pattern, chosen from where the aircraft is relative to the runway
/// and never from its heading, since a pilot manoeuvring to join points every which way. Out in front, within
/// <see cref="StraightInDegrees"/> of the extended centre line and past the line-up point, it's a straight-in. Inside
/// the circuit on the pattern side of the centre line, or on final, there's none: the pattern shows the way, except
/// abeam the runway short of downwind, where a pilot crossing from the far side is led straight across onto downwind. Anywhere else on land it's a
/// join onto midfield downwind, by a 45 degree entry from the pattern side or across the runway's middle from the other
/// side; to a carrier it's a join onto the ship's orbit. A waypoint the aircraft is already past, flying the entry within
/// half a downwind offset of its line, is skipped. There's no
/// hysteresis, so on a boundary it can switch as the aircraft moves.
/// </summary>
public static class ApproachGuidance
{
    /// <summary>A straight-in lines up on the centre line at least this far out: 3 nm.</summary>
    public const float LineUpMeters = 3f * 1852f;

    /// <summary>How far inside the line-up point a pilot is still led to it by <see cref="RoundCircuit"/>.</summary>
    private const float LineUpRoomMeters = 500f;

    /// <summary>How far off the extended centre line, seen from the threshold, a straight-in is still offered.</summary>
    public const float StraightInDegrees = 30f;

    /// <param name="offset">How far downwind runs off the centre line, which also sizes the entries.</param>
    /// <param name="upwind">How far upwind runs past the far end.</param>
    /// <param name="orbit">A carrier deck's orbit, the way in away from final; null on land.</param>
    /// <param name="stagger">How much further out base is turned for the pilot's slot (<see cref="ApproachPattern.Stagger"/>), which lengthens final.</param>
    public static JoinRoute Choose(Vector2 aircraft, Vector2 threshold, Vector2 farEnd, bool left, float offset, float upwind, CarrierOrbit? orbit = null,
        float stagger = 0f)
    {
        var landing = Vector2.Normalize(farEnd - threshold);
        var side = ApproachPattern.Side(threshold, farEnd, left);
        var relative = aircraft - threshold;
        var outward = -Vector2.Dot(relative, landing);
        var lateral = Vector2.Dot(relative, side);

        // The circuit with half a downwind offset of room on every side but the far one, where it ends at the centre
        // line, and final out to the line-up point. A pilot crossing midfield from the far side keeps the way in all
        // the way to downwind, the upwind leg beside and over the runway included, since position alone can't tell
        // crossing upwind from flying it. Past the centre line it runs straight across to downwind from wherever the
        // aircraft is, so a pilot already turning onto downwind isn't sent back to midfield. A later slot's final is
        // longer, so a straight-in lines up no closer than the slot's base turn, behind the pilots ahead.
        var margin = offset * 0.5f;
        var length = Vector2.Distance(threshold, farEnd);
        if (orbit is null && lateral >= 0f && lateral < offset && outward <= 0f && outward >= -length)
        {
            var abeam = aircraft + side * (offset - lateral);
            return new JoinRoute(JoinKind.MidfieldCrosswind, abeam, abeam, -landing);
        }

        var final = offset + stagger;
        var lineUpOut = System.Math.Max(LineUpMeters, final);
        if ((outward <= final + margin && outward >= -(length + upwind + margin) && lateral >= 0f && lateral <= offset + margin) ||
            (outward > 0f && outward < lineUpOut && System.Math.Abs(lateral) <= margin))
        {
            return default;
        }

        if (outward >= lineUpOut && System.Math.Abs(lateral) <= outward * System.MathF.Tan(StraightInDegrees * System.MathF.PI / 180f))
        {
            var lineUp = threshold - landing * lineUpOut;
            return new JoinRoute(JoinKind.StraightIn, lineUp, lineUp, landing);
        }

        if (orbit is { } ship)
        {
            return Onto(ship, aircraft);
        }

        var midfield = (threshold + farEnd) * 0.5f;
        var downwind = midfield + side * offset;
        var route = lateral >= 0f
            ? new JoinRoute(JoinKind.Downwind45, downwind + Vector2.Normalize(landing + side) * offset, downwind, -landing)
            : new JoinRoute(JoinKind.MidfieldCrosswind, midfield - side * offset, downwind, -landing);
        var entryLine = Vector2.Normalize(route.Join - route.Waypoint);
        var fromWaypoint = aircraft - route.Waypoint;
        var passed = Vector2.Dot(fromWaypoint, entryLine) > 0f && System.Math.Abs(fromWaypoint.X * entryLine.Y - fromWaypoint.Y * entryLine.X) <= margin;
        return passed ? new JoinRoute(route.Kind, route.Join, route.Join, route.Onward) : route;
    }

    /// <summary>True for a slot in the landing queue behind slot 1, which joins by <see cref="RoundCircuit"/>. Every other pilot's way in is <see cref="Choose"/>.</summary>
    public static bool JoinsUpwind(int slot, bool queued, bool orbit) => queued && !orbit && slot > 1 && slot <= ApproachPattern.SlotCount;

    /// <summary>
    /// The way in for a slot in the landing queue that breaks later (<see cref="ApproachPattern.LaterBreak"/>): to the
    /// start of upwind from anywhere, since a pilot who joins past the break gets nothing from it. In front, it's a
    /// line-up point before the threshold, in line with upwind, and on along it. From anywhere else it goes round the
    /// circuit to that point, half an offset outside the legs, the way downwind is flown: down whichever side the
    /// aircraft is on, and from past the far end out to that side first. There's none in the circuit, on
    /// final, on upwind or lined up with it, nor for a wide turn off upwind. A pilot waiting for a slot goes round the
    /// same way to the <paramref name="hold"/>, or straight to it from outside downwind. Everyone else goes round
    /// the hold: from past the far end by the circuit's outside corner, then down past the near side of the circle, or
    /// its far side from beyond it. The first point goes by which side of a few lines the aircraft is on, and not by
    /// whether the straight way is clear, which changes back and forth as a pilot turns.
    /// </summary>
    /// <param name="upwind">How far upwind runs past the far end, the slot's later break included.</param>
    /// <param name="beside">How far beside the runway upwind runs.</param>
    public static JoinRoute RoundCircuit(Vector2 aircraft, Vector2 threshold, Vector2 farEnd, bool left, float offset, float upwind, float beside, CarrierOrbit hold, bool waiting)
    {
        var landing = Vector2.Normalize(farEnd - threshold);
        var side = ApproachPattern.Side(threshold, farEnd, left);
        var relative = aircraft - threshold;
        var along = Vector2.Dot(relative, landing);
        var lateral = Vector2.Dot(relative, side);
        var margin = offset * 0.5f;
        var lineUpOut = System.Math.Max(LineUpMeters, offset * 1.25f);
        var start = threshold - side * beside;
        var lineUp = start - landing * lineUpOut;
        var corner = threshold - landing * lineUpOut + side * (offset + margin);
        if (waiting && lateral > offset + margin * 0.5f)
        {
            return Onto(hold, aircraft);
        }

        // Room for a pilot crossing to the line-up point. Any closer in, one beside final would be sent back out along it.
        if (along < -(lineUpOut - LineUpRoomMeters))
        {
            if (waiting)
            {
                var onto = Onto(hold, corner);
                return new JoinRoute(onto.Kind, corner, onto.Join, onto.Onward);
            }

            return along > -lineUpOut && System.Math.Abs(lateral + beside) <= margin * 0.5f
                ? default
                : new JoinRoute(JoinKind.Upwind, lineUp, start, landing);
        }

        var lane = lateral >= 0f ? offset + margin : -beside - margin;
        var pastEnd = Vector2.Distance(threshold, farEnd) + upwind + margin;
        var reach = hold.Radius + hold.TurnRadius;
        var outside = System.Math.Max(pastEnd, reach);
        if (!waiting && lateral >= 0f && along > (lateral > offset + margin * 0.5f ? outside + hold.TurnRadius : pastEnd))
        {
            return new JoinRoute(JoinKind.Upwind, threshold + landing * outside + side * lane, corner, -side);
        }

        if (lateral <= offset + margin * 0.5f && lateral >= -beside - margin * 0.5f)
        {
            var across = aircraft + side * (lane - lateral);
            return along <= pastEnd ? default : new JoinRoute(JoinKind.Upwind, across, across, -landing);
        }

        if (waiting || lateral < 0f)
        {
            return new JoinRoute(JoinKind.Upwind, threshold - landing * lineUpOut + side * lane, waiting ? corner : lineUp, landing);
        }

        var holdOut = Vector2.Distance(hold.Ship, threshold);
        var pastHold = lateral - holdOut + hold.Radius;
        if (along > 0f && pastHold > 0f && lateral - holdOut < along * 1.2f)
        {
            return new JoinRoute(JoinKind.Upwind, threshold + landing * reach + side * lane, corner, -side);
        }

        // Slides out from the lane to clear of the hold's far side, so a pilot drifting along the lane is steered back to it.
        var outer = holdOut + reach;
        var down = lane + (outer - lane) * System.Math.Clamp(pastHold / (hold.Radius + reach), 0f, 1f);
        return new JoinRoute(JoinKind.Upwind, threshold - landing * lineUpOut + side * down, lineUp, landing);
    }

    /// <summary>The way onto a circle, or none on it, inside it or within a turn of it.</summary>
    public static JoinRoute Onto(CarrierOrbit circle, Vector2 aircraft) =>
        circle.Entry(aircraft) is { } entry ? new JoinRoute(JoinKind.Orbit, entry, entry, circle.Heading(entry)) : default;
}
