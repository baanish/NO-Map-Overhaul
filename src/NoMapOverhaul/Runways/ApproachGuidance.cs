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

    /// <summary>On the other side: cross over the runway's middle and join downwind there.</summary>
    MidfieldCrosswind,
}

/// <summary>A way into the pattern: fly to <see cref="Waypoint"/>, then on to <see cref="Join"/>. A straight-in has the two the same.</summary>
public readonly struct JoinRoute
{
    public JoinRoute(JoinKind kind, Vector2 waypoint, Vector2 join)
    {
        Kind = kind;
        Waypoint = waypoint;
        Join = join;
    }

    public JoinKind Kind { get; }
    public Vector2 Waypoint { get; }
    public Vector2 Join { get; }
}

/// <summary>
/// The way from the aircraft into the targeted end's pattern, chosen from where the aircraft is relative to the runway
/// and never from its heading, since a pilot manoeuvring to join points every which way. Out in front, within
/// <see cref="StraightInDegrees"/> of the extended centre line and past the line-up point, it's a straight-in. Inside
/// the circuit, or over the runway or on final, there's none: the pattern shows the way. Anywhere else it's a join onto
/// midfield downwind, by a 45 degree entry from the pattern side or across the runway's middle from the other side.
/// There's no hysteresis, so on a boundary it can switch as the aircraft moves.
/// </summary>
public static class ApproachGuidance
{
    /// <summary>A straight-in lines up on the centre line at least this far out: 3 nm.</summary>
    public const float LineUpMeters = 3f * 1852f;

    /// <summary>How far off the extended centre line, seen from the threshold, a straight-in is still offered.</summary>
    public const float StraightInDegrees = 30f;

    /// <param name="offset">How far downwind runs off the centre line, which also sizes the entries.</param>
    /// <param name="upwind">How far upwind runs past the far end.</param>
    public static JoinRoute Choose(Vector2 aircraft, Vector2 threshold, Vector2 farEnd, bool left, float offset, float upwind)
    {
        var landing = Vector2.Normalize(farEnd - threshold);
        var side = ApproachPattern.Side(threshold, farEnd, left);
        var relative = aircraft - threshold;
        var outward = -Vector2.Dot(relative, landing);
        var lateral = Vector2.Dot(relative, side);

        // The circuit with half a downwind offset of room all round.
        var margin = offset * 0.5f;
        var length = Vector2.Distance(threshold, farEnd);
        if (outward <= offset + margin && outward >= -(length + upwind + margin) && lateral >= -margin && lateral <= offset + margin)
        {
            return default;
        }

        if (outward >= LineUpMeters && System.Math.Abs(lateral) <= outward * System.MathF.Tan(StraightInDegrees * System.MathF.PI / 180f))
        {
            var lineUp = threshold - landing * LineUpMeters;
            return new JoinRoute(JoinKind.StraightIn, lineUp, lineUp);
        }

        var midfield = (threshold + farEnd) * 0.5f;
        var downwind = midfield + side * offset;
        return lateral >= 0f
            ? new JoinRoute(JoinKind.Downwind45, downwind + Vector2.Normalize(landing + side) * offset, downwind)
            : new JoinRoute(JoinKind.MidfieldCrosswind, midfield - side * offset, downwind);
    }
}
