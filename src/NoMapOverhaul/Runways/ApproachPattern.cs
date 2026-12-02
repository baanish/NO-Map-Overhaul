using System.Numerics;

namespace NoMapOverhaul.Runways;

/// <summary>
/// The traffic pattern to a targeted runway end, as six corners in meters (X east, Y north): the far end of the
/// runway, the end of the upwind leg, the end of the crosswind leg, the base turn at the end of downwind, the final
/// turn, and the threshold. Its legs join each corner to the next: upwind straight on past the far end, crosswind
/// out to the pattern side, downwind back past the threshold, base in to the extended centre line, and final to the
/// threshold. Downwind runs <c>offset</c> off the centre line, and upwind runs <c>upwind</c> past the far end. Base is
/// turned once the threshold is 45 degrees behind, which is <c>offset</c> past it, so final is as long as downwind is
/// wide. The corners are where the legs would meet; the map turns through them as they're flown, with
/// <see cref="TurnPath"/>.
/// </summary>
public static class ApproachPattern
{
    public const int CornerCount = 6;

    /// <summary>How wide a carrier's circuit is for an aircraft that can hover: 1 nm.</summary>
    public const float VtolOffsetMeters = 1f * 1852f;

    /// <summary>The speed an aircraft that can hover flies a carrier's circuit at, which sets its turn radius.</summary>
    public const float VtolKnots = 120f;

    /// <param name="threshold">The end the pilot lands at.</param>
    /// <param name="farEnd">The runway's other end, which the landing rolls toward.</param>
    /// <param name="left">True for a left-hand pattern, turning left from upwind onto crosswind.</param>
    /// <param name="corners">Filled with <see cref="CornerCount"/> points.</param>
    public static void Corners(Vector2 threshold, Vector2 farEnd, bool left, float offset, float upwind, Vector2[] corners)
    {
        var landing = Vector2.Normalize(farEnd - threshold);
        var side = Side(threshold, farEnd, left) * offset;
        corners[0] = farEnd;
        corners[1] = farEnd + landing * upwind;
        corners[2] = corners[1] + side;
        corners[3] = threshold - landing * offset + side;
        corners[4] = threshold - landing * offset;
        corners[5] = threshold;
    }

    /// <summary>
    /// The side a targeted end's pattern starts on, before the player flips it. On a carrier's deck it goes by the
    /// player's own aircraft: an aeroplane flies left-hand, and an aircraft that can hover (<paramref name="vtol"/>, the
    /// game's own auto hover flag) flies right-hand. A carrier's launch lanes can lie beside its landing lane, so they
    /// play no part. On land it's left for every aircraft, except on parallel runways, where it's the side away from the
    /// other runway so the two circuits don't cross: <paramref name="parallelSide"/> is the end's letter from
    /// <see cref="RunwayNames.ParallelSide"/>, so an L end turns left, an R end right, and a centre one keeps left.
    /// </summary>
    public static bool DefaultLeft(bool onShip, bool vtol, string parallelSide) =>
        onShip ? !vtol : parallelSide != "R";

    /// <summary>
    /// How wide the circuit is and the radius of its turns. An aircraft that can hover flies a carrier's circuit
    /// <see cref="VtolOffsetMeters"/> wide at <see cref="VtolKnots"/>; everything else is <paramref name="offset"/>, the
    /// Downwind offset setting, with a jet's turns at <see cref="TurnPath.RadiusMeters"/>.
    /// </summary>
    public static (float Offset, float TurnRadius) Size(bool onShip, bool vtol, float offset) =>
        onShip && vtol ? (VtolOffsetMeters, TurnPath.Radius(VtolKnots)) : (offset, TurnPath.RadiusMeters);

    /// <summary>A unit vector from the centre line out to the pattern side.</summary>
    internal static Vector2 Side(Vector2 threshold, Vector2 farEnd, bool left)
    {
        var landing = Vector2.Normalize(farEnd - threshold);
        return left ? new Vector2(-landing.Y, landing.X) : new Vector2(landing.Y, -landing.X);
    }
}
