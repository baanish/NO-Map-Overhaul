using System.Numerics;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.Runways;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>
/// Which aircraft keep an automatic ATC track over Most tracks. One airbase at the origin, and aircraft east of it by
/// their distance in meters, numbered from 1 in the game's list order.
/// </summary>
internal static class AtcTrackLimitTests
{
    private static readonly Vector2[] Airbases = { Vector2.Zero };

    public static readonly (string Name, Action Test)[] All =
    {
        ("over the limit an aircraft on short final last in the list gets a track, then the nearest do", ShortFinalComesFirst),
        ("over the limit an aircraft in the air gets a track before nearer ones on the ground, which fill what's left", AirborneBeforeGround),
        ("two aircraft trading places at the cutoff change no track until one is a mile nearer", TradingPlacesKeepsTracks),
        ("up to the limit every aircraft is tracked in the list's order and none is ranked", UnderLimitTracksAll),
        ("an aircraft keeps its place for 10 s after leaving final or touching down", PriorityHeldBriefly),
        ("over the limit tracks are chosen once a second, or at once when the limit changes", ChosenOnceASecond),
        ("ATC counts an aircraft on final to either end as on approach, but not on departure or to a one-way runway's far end", OnApproachToEitherEnd),
    };

    private static void ShortFinalComesFirst()
    {
        var distances = Enumerable.Range(0, 40).Select(i => 17000f - i * 100f).ToArray();
        distances[39] = 18000f;
        var tracked = Choose(new AtcTrackLimit(), 32, 0f, onApproach: 40, distances);
        Expect(tracked.SequenceEqual(Enumerable.Range(9, 32).Select(i => (uint)i)),
            $"expected the 31 nearest and the one on final, in the list's order, got {string.Join(",", tracked)}");
    }

    private static void AirborneBeforeGround()
    {
        var limit = new AtcTrackLimit();
        var tracks = Tracks(100f, 200f, 300f, 15000f, 18000f);
        limit.Choose(tracks, Airbases, 3, 0f, index => index < 3 ? AtcPriority.OnGround : AtcPriority.Airborne);
        Expect(tracks.Select(track => track.UnitId).SequenceEqual(new uint[] { 1, 4, 5 }),
            $"expected both in the air and the nearest on the ground, got {string.Join(",", tracks.Select(track => track.UnitId))}");
    }

    private static void TradingPlacesKeepsTracks()
    {
        var limit = new AtcTrackLimit();
        Expect(Choose(limit, 2, 0f, 0, 1000f, 9000f, 9100f).SequenceEqual(new uint[] { 1, 2 }), "expected the two nearest");
        for (var second = 1; second <= 20; second++)
        {
            var swing = second % 2 == 0 ? 900f : -900f;
            Expect(Choose(limit, 2, second, 0, 1000f, 9000f - swing, 9000f + swing).SequenceEqual(new uint[] { 1, 2 }),
                $"expected no change while the two trade places, at {second} s");
        }

        Expect(Choose(limit, 2, 21f, 0, 1000f, 9000f, 7100f).SequenceEqual(new uint[] { 1, 3 }), "expected over a mile nearer to take the place");
        Expect(Choose(limit, 2, 22f, 0, 1000f, 9000f, 9500f).SequenceEqual(new uint[] { 1, 3 }), "expected it to keep the place it took");
    }

    private static void UnderLimitTracksAll()
    {
        var limit = new AtcTrackLimit();
        var tracks = Tracks(9000f, 1000f, 5000f);
        limit.Choose(tracks, Airbases, 3, 0f, _ => throw new InvalidOperationException("ranked under the limit"));
        Expect(tracks.Select(track => track.UnitId).SequenceEqual(new uint[] { 1, 2, 3 }), "expected every aircraft in the list's order");
        Expect(limit.ChoiceDue(3, 0f), "expected every aircraft looked at on each refresh");
    }

    private static void PriorityHeldBriefly()
    {
        var limit = new AtcTrackLimit();
        Expect(Choose(limit, 1, 0f, 2, 1000f, 15000f).Single() == 2, "expected the one on final");
        Expect(Choose(limit, 1, 9f, 0, 1000f, 15000f).Single() == 2, "expected it held 9 s after leaving final");
        Expect(Choose(limit, 1, 10f, 0, 1000f, 15000f).Single() == 1, "expected the nearest after 10 s");

        limit = new AtcTrackLimit();
        Expect(Landing(limit, 0f, AtcPriority.Airborne) == 1, "expected the nearer of two in the air");
        Expect(Landing(limit, 9f, AtcPriority.OnGround) == 1, "expected it held 9 s after touching down");
        Expect(Landing(limit, 10f, AtcPriority.OnGround) == 2, "expected the one in the air after 10 s");
    }

    /// <summary>One track between aircraft 1 near the airbase and aircraft 2, always in the air further out.</summary>
    private static uint Landing(AtcTrackLimit limit, float now, AtcPriority first)
    {
        var tracks = Tracks(1000f, 15000f);
        limit.Choose(tracks, Airbases, 1, now, index => index == 0 ? first : AtcPriority.Airborne);
        return tracks.Single().UnitId;
    }

    private static void ChosenOnceASecond()
    {
        var limit = new AtcTrackLimit();
        Choose(limit, 2, 5f, 0, 1000f, 2000f, 3000f);
        Expect(!limit.ChoiceDue(2, 5.9f), "expected no new choice within the second");
        Expect(limit.IsChosen(1) && limit.IsChosen(2) && !limit.IsChosen(3), "expected only the chosen looked at in between");
        Expect(limit.ChoiceDue(2, 6f), "expected a new choice after a second");
        Expect(limit.ChoiceDue(1, 5.1f), "expected a new limit to choose at once");
        limit.Reset();
        Expect(limit.ChoiceDue(2, 5.1f), "expected ATC mode back on to choose at once");
    }

    private static void OnApproachToEitherEnd()
    {
        var runways = new[] { new RunwayLine(new Vector2(0, 0), new Vector2(2000, 0)) };
        var oneWay = new[] { new RunwayLine(new Vector2(0, 0), new Vector2(2000, 0), reversable: false) };
        Expect(AtcView.OnApproach(new(-3000, 0), 90f, 180f, runways), "expected final to 09");
        Expect(AtcView.OnApproach(new(5000, 0), 270f, 180f, runways), "expected final to 27");
        Expect(!AtcView.OnApproach(new(5000, 0), 90f, 180f, runways), "expected a departure from 09 to be off approach");
        Expect(AtcView.OnApproach(new(-3000, 0), 90f, 180f, oneWay), "expected final to a one-way runway's landing end");
        Expect(!AtcView.OnApproach(new(5000, 0), 270f, 180f, oneWay), "expected none to its far end");
    }

    private static uint[] Choose(AtcTrackLimit limit, int most, float now, uint onApproach, params float[] distances)
    {
        var tracks = Tracks(distances);
        limit.Choose(tracks, Airbases, most, now, index => index + 1 == onApproach ? AtcPriority.OnFinal : AtcPriority.Airborne);
        return tracks.Select(track => track.UnitId).ToArray();
    }

    private static List<(uint UnitId, Vector2 Position, ShapeColor Color)> Tracks(params float[] distances) =>
        distances.Select((distance, i) => ((uint)i + 1, new Vector2(distance, 0), ShapeColor.Palette[0])).ToList();
}
