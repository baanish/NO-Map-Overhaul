using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text;

namespace NoMapOverhaul.MapTools.Track;

public enum TrackTrend
{
    Level,
    Climbing,
    Descending,
}

/// <summary>What the game knows about a tracked aircraft, read the way its own map tooltip reads it.</summary>
public readonly struct AircraftReading
{
    public AircraftReading(string unitName, string typeName, Vector3 position, float speed, float heading)
    {
        UnitName = unitName;
        TypeName = typeName;
        Position = position;
        Speed = speed;
        Heading = heading;
    }

    /// <summary>The unit's name: "Player [Type]" for a player's aircraft, the type alone for the AI's.</summary>
    public string UnitName { get; }

    /// <summary>The aircraft type's name.</summary>
    public string TypeName { get; }

    /// <summary>Global meters: X east, Y up from sea level, Z north.</summary>
    public Vector3 Position { get; }

    /// <summary>Meters per second.</summary>
    public float Speed { get; }

    /// <summary>Degrees true, clockwise from north.</summary>
    public float Heading { get; }
}

/// <summary>A friendly airbase a track gives its range and bearing from, by its short name.</summary>
public readonly struct AirbaseFix
{
    public AirbaseFix(string name, Vector2 position)
    {
        Name = name;
        Position = position;
    }

    public string Name { get; }

    /// <summary>Meters: X east, Y north.</summary>
    public Vector2 Position { get; }
}

/// <summary>
/// A track's data block, laid out like a radar controller's:
/// <code>
/// Baanish FA-26
/// 12.4k ft ^ 420kt 270°
/// NBSCLI 045° 18nm
/// </code>
/// The callsign (a player's name; an AI aircraft has none) and type, then altitude above sea level with the climb or
/// descent trend, speed and heading, then the nearest friendly airbase with the bearing from it to the aircraft and the
/// range. Units follow the map tools' distance setting. Culture-invariant.
/// </summary>
public static class TrackBlock
{
    /// <summary>Climbing or descending faster than this reads as a trend: about 300 ft a minute.</summary>
    public const float TrendMetersPerSecond = 1.5f;

    /// <summary>The shortest gap between two altitudes the trend is judged over, so one jittery frame can't flip it.</summary>
    public const float MinTrendSeconds = 0.5f;

    /// <summary>Longest callsign shown; a longer player name is cut short.</summary>
    public const int MaxCallsignLength = 16;

    /// <summary>The map's HUD font holds ASCII alone, so an arrow glyph such as U+2191 would show as "?".</summary>
    public const string ClimbMark = " ^";

    public const string DescentMark = " v";

    public static TrackTrend TrendOf(float metersPerSecond) =>
        metersPerSecond > TrendMetersPerSecond ? TrackTrend.Climbing
        : metersPerSecond < -TrendMetersPerSecond ? TrackTrend.Descending
        : TrackTrend.Level;

    /// <summary>
    /// The player's name in "Player [Type]", the name the game gives a player's aircraft, or null for any other name,
    /// such as an AI aircraft's, which is its type.
    /// </summary>
    public static string? Callsign(string unitName, string typeName)
    {
        var suffix = " [" + typeName + "]";
        if (!unitName.EndsWith(suffix, StringComparison.Ordinal) || unitName.Length == suffix.Length)
        {
            return null;
        }

        var name = unitName.Substring(0, unitName.Length - suffix.Length).Trim();
        return name.Length == 0 ? null : name.Length > MaxCallsignLength ? name.Substring(0, MaxCallsignLength) : name;
    }

    /// <summary>"12.4k ft" to the nearest 100 ft at any height, or "3780 m" to the nearest 10 m. Below sea level shows as 0.</summary>
    public static string Altitude(float meters, DistanceUnit unit)
    {
        if (float.IsNaN(meters) || meters < 0f)
        {
            meters = 0f;
        }

        if (unit == DistanceUnit.Kilometres)
        {
            return ((long)Math.Round(meters / 10.0, MidpointRounding.AwayFromZero) * 10).ToString(CultureInfo.InvariantCulture) + " m";
        }

        var hundreds = (long)Math.Round(meters / NavFormat.MetersPerFoot / 100.0, MidpointRounding.AwayFromZero);
        return (hundreds / 10).ToString(CultureInfo.InvariantCulture) + "." + (hundreds % 10).ToString(CultureInfo.InvariantCulture) + "k ft";
    }

    /// <summary>
    /// The nearest airbase to a point, by straight distance over the map, or false with none. Ties go to the first.
    /// </summary>
    public static bool TryNearest(IReadOnlyList<AirbaseFix> airbases, Vector2 position, out AirbaseFix nearest)
    {
        nearest = default;
        var best = float.PositiveInfinity;
        for (var i = 0; i < airbases.Count; i++)
        {
            var distance = Vector2.DistanceSquared(airbases[i].Position, position);
            if (distance < best)
            {
                best = distance;
                nearest = airbases[i];
            }
        }

        return !float.IsPositiveInfinity(best);
    }

    public static string Format(in AircraftReading reading, TrackTrend trend, IReadOnlyList<AirbaseFix> airbases, DistanceUnit unit)
    {
        var text = new StringBuilder(64);
        var callsign = Callsign(reading.UnitName, reading.TypeName);
        if (callsign != null)
        {
            text.Append(callsign).Append(' ');
        }

        text.Append(reading.TypeName).Append('\n');
        text.Append(Altitude(reading.Position.Y, unit));
        text.Append(trend == TrackTrend.Climbing ? ClimbMark : trend == TrackTrend.Descending ? DescentMark : string.Empty);
        text.Append(' ').Append(NavFormat.Speed(reading.Speed, unit)).Append(' ').Append(NavFormat.Bearing(reading.Heading));
        var flat = new Vector2(reading.Position.X, reading.Position.Z);
        if (TryNearest(airbases, flat, out var airbase))
        {
            text.Append('\n').Append(airbase.Name).Append(' ')
                .Append(NavFormat.Bearing(NavFormat.BearingDegrees(airbase.Position, flat))).Append(' ')
                .Append(NavFormat.Distance(Vector2.Distance(airbase.Position, flat), unit));
        }

        return text.ToString();
    }
}
