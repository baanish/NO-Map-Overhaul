using System.Numerics;

namespace NoMapOverhaul.Runways;

/// <summary>
/// A carrier's orbit and its turn in from astern, in meters, X east and Y north. The orbit is a circle of
/// <see cref="RadiusMeters"/> round the middle of the landing deck, flown counter-clockwise. The turn in leaves it
/// astern of the ship, on the deck's left, turning left at <see cref="TurnPath.RadiusMeters"/> onto the extended
/// centre line of the deck, which it meets <see cref="RollOutMeters"/> from the middle of the deck: about 2 nm.
/// </summary>
public readonly struct CarrierOrbit
{
    /// <summary>The orbit's radius: 2.5 nm, the middle of the 2 to 3 nm a carrier orbit is flown at.</summary>
    public const float RadiusMeters = 2.5f * 1852f;

    private CarrierOrbit(Vector2 ship, Vector2 landing)
    {
        Ship = ship;
        var turn = TurnPath.RadiusMeters;
        var left = new Vector2(-landing.Y, landing.X);
        var astern = System.MathF.Sqrt((RadiusMeters - turn) * (RadiusMeters - turn) - turn * turn);
        RollOut = ship - landing * astern;
        TurnCenter = RollOut + left * turn;
        Leave = ship + (TurnCenter - ship) * (RadiusMeters / (RadiusMeters - turn));
        Sweep = TurnPath.TurnAngle(Heading(Leave), landing);
    }

    /// <summary>The middle of the landing deck, which the orbit is centred on.</summary>
    public Vector2 Ship { get; }

    /// <summary>Where the turn in leaves the orbit.</summary>
    public Vector2 Leave { get; }

    /// <summary>The centre of the turn in.</summary>
    public Vector2 TurnCenter { get; }

    /// <summary>How far the turn in turns, in radians, positive to the left.</summary>
    public float Sweep { get; }

    /// <summary>Where the turn in rolls out on the extended centre line of the deck.</summary>
    public Vector2 RollOut { get; }

    /// <summary>How far astern of the middle of the deck the turn in rolls out on final.</summary>
    public static float RollOutMeters =>
        System.MathF.Sqrt((RadiusMeters - TurnPath.RadiusMeters) * (RadiusMeters - TurnPath.RadiusMeters) - TurnPath.RadiusMeters * TurnPath.RadiusMeters);

    /// <param name="threshold">The deck's landing end, at the stern.</param>
    /// <param name="farEnd">The deck's other end, toward the bow.</param>
    public static CarrierOrbit Of(Vector2 threshold, Vector2 farEnd) =>
        new((threshold + farEnd) * 0.5f, Vector2.Normalize(farEnd - threshold));

    /// <summary>The heading flown at <paramref name="point"/> on the orbit, counter-clockwise.</summary>
    public Vector2 Heading(Vector2 point)
    {
        var radial = Vector2.Normalize(point - Ship);
        return new Vector2(-radial.Y, radial.X);
    }

    /// <summary>
    /// Where a straight line from <paramref name="aircraft"/> meets the orbit going its way, or null within a turn's
    /// radius of the orbit or inside it.
    /// </summary>
    public Vector2? Entry(Vector2 aircraft)
    {
        var distance = Vector2.Distance(aircraft, Ship);
        if (distance <= RadiusMeters + TurnPath.RadiusMeters)
        {
            return null;
        }

        var radial = (aircraft - Ship) / distance;
        var angle = System.MathF.Acos(RadiusMeters / distance);
        var (sin, cos) = (System.MathF.Sin(angle), System.MathF.Cos(angle));
        return Ship + new Vector2(radial.X * cos - radial.Y * sin, radial.X * sin + radial.Y * cos) * RadiusMeters;
    }
}
