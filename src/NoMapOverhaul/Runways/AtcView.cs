using System.Collections.Generic;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.MapTools.Track;
using FlatVector = System.Numerics.Vector2;

namespace NoMapOverhaul.Runways;

/// <summary>
/// What ATC mode decides without the game: each airbase's colour, which aircraft are close enough to track, whose
/// runway picks show, and which picks are off the norm.
/// </summary>
internal static class AtcView
{
    /// <summary>
    /// A pick off the runway in use, usually a pilot in a mayday or pan pan, draws its pattern and the pilot's track in
    /// white. No airbase colour is white, since all of them are mostly saturated. A pilot can draw in white too, so the
    /// track's runway line also starts with <see cref="OffNormMark"/>, which no colour can hide.
    /// </summary>
    public static readonly ShapeColor OffNormColor = new(255, 255, 255);

    /// <summary>Starts an off-norm pick's runway line in the track block: "! SNDRFT 36 0.4nm".</summary>
    public const string OffNormMark = "! ";

    /// <summary>10 nautical miles in meters: an aircraft this close to a friendly airbase is tracked on its own.</summary>
    public const float TrackRadius = 18520f;

    /// <summary>
    /// The colour of the airbase at this place in the side's airbase list. Hues step round the wheel by the golden
    /// ratio, so airbases next to each other in the list never come out alike however many there are; full brightness
    /// and most of the saturation keep each one readable over terrain and sea.
    /// </summary>
    public static ShapeColor AirbaseColor(int index) => ColorWheel.ToRgb(index * 0.618034f % 1f, 0.8f, 1f);

    /// <summary>The index of the nearest airbase within <see cref="TrackRadius"/>, or null when none is that close.</summary>
    public static int? NearestAirbase(FlatVector position, IReadOnlyList<FlatVector> airbases)
    {
        int? nearest = null;
        var best = TrackRadius * TrackRadius;
        for (var i = 0; i < airbases.Count; i++)
        {
            var distance = FlatVector.DistanceSquared(position, airbases[i]);
            if (distance <= best)
            {
                nearest = i;
                best = distance;
            }
        }

        return nearest;
    }

    /// <summary>Adds the aircraft each track among <paramref name="shapes"/> is on: ATC shows only these pilots' picks.</summary>
    public static void AddTrackedUnits(HashSet<uint> tracked, IReadOnlyList<MapShape> shapes)
    {
        for (var i = 0; i < shapes.Count; i++)
        {
            if (shapes[i] is TrackMark track)
            {
                tracked.Add(track.At.UnitId);
            }
        }
    }

    /// <summary>
    /// A pilot's pick is off the norm when ATC set a runway end in use at that airbase and the pick is another end. With
    /// none in use there's no norm to be off.
    /// </summary>
    public static bool IsOffNorm((int Runway, bool Reverse)? inUse, int runway, bool reverse) =>
        inUse is { } end && (end.Runway != runway || end.Reverse != reverse);
}
