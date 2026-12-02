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
    public AircraftReading(string typeName, string? callsign, string? name, Vector3 position, float speed, float heading)
    {
        TypeName = typeName;
        Callsign = callsign;
        Name = name;
        Position = position;
        Speed = speed;
        Heading = heading;
    }

    /// <summary>The aircraft type's name.</summary>
    public string TypeName { get; }

    /// <summary>The pilot's callsign, such as "Viper 1-1", or null when none is known or the pilot is the AI.</summary>
    public string? Callsign { get; }

    /// <summary>The player's name without the callsign, or null for the AI.</summary>
    public string? Name { get; }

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
/// FA-26 Viper 1-1 Baanish
/// 12.4k ft ^ 420kt 270°
/// NBSCLI 045° 18nm
/// </code>
/// The type, callsign and player's name (an AI aircraft shows its type alone), then altitude above sea level with the
/// climb or descent trend, speed and heading, then a reference line such as <see cref="AirbaseLine"/>. Units follow the
/// map tools' distance setting. Headings and bearings read 360 for north, never 000. Culture-invariant.
/// </summary>
public static class TrackBlock
{
    /// <summary>Climbing or descending faster than this reads as a trend: about 300 ft a minute.</summary>
    public const float TrendMetersPerSecond = 1.5f;

    /// <summary>The shortest gap between two altitudes the trend is judged over, so one jittery frame can't flip it.</summary>
    public const float MinTrendSeconds = 0.5f;

    /// <summary>Longest callsign or name shown; a longer one is cut short.</summary>
    public const int MaxNameLength = 16;

    /// <summary>The map's HUD font holds ASCII alone, so an arrow glyph such as U+2191 would show as "?".</summary>
    public const string ClimbMark = " ^";

    public const string DescentMark = " v";

    public static TrackTrend TrendOf(float metersPerSecond) =>
        metersPerSecond > TrendMetersPerSecond ? TrackTrend.Climbing
        : metersPerSecond < -TrendMetersPerSecond ? TrackTrend.Descending
        : TrackTrend.Level;

    /// <summary>
    /// A player's name split into the name and the callsign after its last "|", the form "name | Viper 1-1", each
    /// trimmed. No "|", or nothing on one side of it, leaves the whole name and no callsign.
    /// </summary>
    public static void SplitPlayerName(string playerName, out string name, out string? callsign)
    {
        var bar = playerName.LastIndexOf('|');
        name = playerName.Trim();
        callsign = null;
        if (bar < 0)
        {
            return;
        }

        var before = playerName.Substring(0, bar).Trim();
        var after = playerName.Substring(bar + 1).Trim();
        if (before.Length > 0 && after.Length > 0)
        {
            name = before;
            callsign = after;
        }
    }

    /// <summary>"270°", with north as "360°" the way controllers say it.</summary>
    public static string Heading(float degrees)
    {
        var text = NavFormat.Bearing(degrees);
        return text == "000°" ? "360°" : text;
    }

    /// <summary>
    /// The nearest airbase's short name, with the bearing from it to the aircraft and the range, or null with no
    /// airbase. The block's third line until a runway reference replaces it.
    /// </summary>
    public static string? AirbaseLine(IReadOnlyList<AirbaseFix> airbases, Vector3 position, DistanceUnit unit)
    {
        var flat = new Vector2(position.X, position.Z);
        if (!TryNearest(airbases, flat, out var airbase))
        {
            return null;
        }

        return airbase.Name + " " + Heading(NavFormat.BearingDegrees(airbase.Position, flat)) + " " +
            NavFormat.Distance(Vector2.Distance(airbase.Position, flat), unit);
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

    /// <param name="reference">The third line, or null for none.</param>
    public static string Format(in AircraftReading reading, TrackTrend trend, string? reference, DistanceUnit unit)
    {
        var text = new StringBuilder(64);
        text.Append(reading.TypeName);
        if (reading.Callsign != null)
        {
            text.Append(' ').Append(Cut(reading.Callsign));
        }

        if (reading.Name != null)
        {
            text.Append(' ').Append(Cut(reading.Name));
        }

        text.Append('\n').Append(Altitude(reading.Position.Y, unit));
        text.Append(trend == TrackTrend.Climbing ? ClimbMark : trend == TrackTrend.Descending ? DescentMark : string.Empty);
        text.Append(' ').Append(NavFormat.Speed(reading.Speed, unit)).Append(' ').Append(Heading(reading.Heading));
        if (reference != null)
        {
            text.Append('\n').Append(reference);
        }

        return text.ToString();
    }

    private static string Cut(string text) => text.Length > MaxNameLength ? text.Substring(0, MaxNameLength) : text;
}
