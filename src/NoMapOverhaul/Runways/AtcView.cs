using System.Collections.Generic;
using NoMapOverhaul.MapTools;
using FlatVector = System.Numerics.Vector2;

namespace NoMapOverhaul.Runways;

/// <summary>What ATC mode decides without the game: each airbase's colour, and which aircraft are close enough to track.</summary>
internal static class AtcView
{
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
}
