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

    /// <summary>
    /// The ship type whose deck has a right-hand pattern: the Annex class carrier. Every other deck, the Hyperion class
    /// included, flies the usual left-hand one.
    /// </summary>
    public const string RightHandShip = "AssaultCarrier1";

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
    /// The side a targeted end's pattern starts on, before the player flips it. On a deck it's the ship's:
    /// <paramref name="shipType"/> is its unit type, null off a ship, and only <see cref="RightHandShip"/> flies right.
    /// A carrier's launch lanes can lie beside its landing lane, so the ship decides alone. On land it's left, except on
    /// parallel runways, where it's the side away from the other runway so the two circuits don't cross:
    /// <paramref name="parallelSide"/> is the end's letter from <see cref="RunwayNames.ParallelSide"/>, so an L end turns
    /// left, an R end right, and a centre one keeps left.
    /// </summary>
    public static bool DefaultLeft(string? shipType, string parallelSide) =>
        shipType != null ? shipType != RightHandShip : parallelSide != "R";

    /// <summary>A unit vector from the centre line out to the pattern side.</summary>
    internal static Vector2 Side(Vector2 threshold, Vector2 farEnd, bool left)
    {
        var landing = Vector2.Normalize(farEnd - threshold);
        return left ? new Vector2(-landing.Y, landing.X) : new Vector2(landing.Y, -landing.X);
    }
}
