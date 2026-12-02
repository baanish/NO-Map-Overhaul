using System.Collections.Generic;
using System.Numerics;

namespace NoMapOverhaul.MapTools.Track;

/// <summary>One tracked aircraft: its unit, the colour it was tracked in, and its data block as last refreshed.</summary>
public sealed class TrackEntry
{
    public TrackEntry(uint unitId, ShapeColor color, Vector2 position)
    {
        UnitId = unitId;
        Color = color;
        Position = position;
    }

    public uint UnitId { get; }

    public ShapeColor Color { get; }

    /// <summary>Where the aircraft was at the last refresh, the fallback until the map resolves it.</summary>
    public Vector2 Position { get; private set; }

    /// <summary>The data block's text, or empty before the first refresh.</summary>
    public string Text { get; private set; } = string.Empty;

    /// <summary>When <see cref="Text"/> was last built, in the source's seconds.</summary>
    public float RefreshedAt { get; private set; } = float.NegativeInfinity;

    /// <summary>The altitude at the last refresh, which the next one compares with for the climb trend.</summary>
    public float Altitude { get; private set; } = float.NaN;

    /// <summary>The units <see cref="Text"/> is in, so a change of unit setting rebuilds it at once.</summary>
    public DistanceUnit Units { get; private set; }

    public TrackTrend Trend { get; private set; }

    /// <summary>
    /// Rebuilds the data block from a fresh reading. The trend compares the altitude with the last refresh's, so it
    /// reads level on the first refresh and after a refresh too soon to judge.
    /// </summary>
    public void Refresh(in AircraftReading reading, float now, DistanceUnit units, IReadOnlyList<AirbaseFix> airbases)
    {
        var elapsed = now - RefreshedAt;
        if (!float.IsNaN(Altitude) && elapsed >= TrackBlock.MinTrendSeconds)
        {
            Trend = TrackBlock.TrendOf((reading.Position.Y - Altitude) / elapsed);
        }

        Altitude = reading.Position.Y;
        RefreshedAt = now;
        Units = units;
        Position = new Vector2(reading.Position.X, reading.Position.Z);
        Text = TrackBlock.Format(reading, Trend, airbases, units);
    }
}

/// <summary>
/// The aircraft being tracked, oldest first, up to a cap. Tracks are the player's own: they never enter the drawings'
/// store, so they are not shared, erased, or undone.
/// </summary>
public sealed class TrackStore
{
    private readonly List<TrackEntry> _entries = new();

    public IReadOnlyList<TrackEntry> Entries => _entries;

    public int Count => _entries.Count;

    public bool Contains(uint unitId) => IndexOf(unitId) >= 0;

    /// <summary>Adds a track unless the unit has one or <paramref name="max"/> are already tracked.</summary>
    public bool TryAdd(TrackEntry entry, int max)
    {
        if (_entries.Count >= max || Contains(entry.UnitId))
        {
            return false;
        }

        _entries.Add(entry);
        return true;
    }

    public bool Remove(uint unitId)
    {
        var index = IndexOf(unitId);
        if (index < 0)
        {
            return false;
        }

        _entries.RemoveAt(index);
        return true;
    }

    public void RemoveAt(int index) => _entries.RemoveAt(index);

    public void Clear() => _entries.Clear();

    private int IndexOf(uint unitId)
    {
        for (var i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].UnitId == unitId)
            {
                return i;
            }
        }

        return -1;
    }
}
