using System.Numerics;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.MapTools.Track;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>
/// The Track tool: the store of tracked aircraft, the data block's text, the tool's clicks and clean-up, and where the
/// block sits. Positions are meters, X east and Y north; the fake map has 10 m per icon unit.
/// </summary>
internal static class TrackToolTests
{
    private const uint Viper = 11;
    private const uint Tanker = 12;
    private const uint Truck = 13;
    private const float Knot = 1852f / 3600f;

    private static readonly ShapeColor Yellow = new(255, 221, 51);
    private static readonly ShapeColor Cyan = new(51, 221, 255);

    public static readonly (string Name, Action Test)[] All =
    {
        ("speed reads in knots, kilometres an hour, or miles an hour", SpeedInEachUnit),
        ("a track's altitude reads to the nearest 100 ft or 10 m", TrackAltitude),
        ("a player's aircraft gives its name as the callsign, the AI's none", CallsignFromUnitName),
        ("climbing or descending past 300 ft a minute shows a trend", TrendThresholds),
        ("the data block reads callsign, type, altitude, trend, speed, heading, and the nearest base", DataBlockPinned),
        ("the data block follows the metric unit setting", DataBlockMetric),
        ("an AI aircraft with no airbase gives a two-line block", DataBlockAiNoAirbase),
        ("the nearest airbase is the one whose range and bearing show", NearestAirbase),
        ("the store refuses a second track on one unit and past its cap", StoreRefusesDuplicateAndCap),
        ("clicking an aircraft tracks it and clicking it again drops it", ClickTracksAndDrops),
        ("clicking the ground or a non-friendly unit tracks nothing", ClickRefusesOthers),
        ("past the cap a click says so and tracks nothing", ClickPastCapWarns),
        ("a track goes when its aircraft dies, despawns, or changes side", TrackGoesWithAircraft),
        ("a new mission or a team change clears every track", MissionAndTeamClear),
        ("the block refreshes once a second and shows the trend since the last refresh", RefreshesOnceASecond),
        ("changing units rebuilds the block at once", UnitsRebuildAtOnce),
        ("each track draws a ring and its block in its own colour, and nothing while hidden", DrawsRingAndBlock),
        ("a data block sits upper right of its ring on a leader from the ring", BlockUpperRightOnLeader),
        ("a blocked data block tries the other corners, then further out", BlockTriesCornersThenFurther),
    };

    private static void SpeedInEachUnit()
    {
        ExpectText(NavFormat.Speed(420 * Knot, DistanceUnit.NauticalMiles), "420kt");
        ExpectText(NavFormat.Speed(100f, DistanceUnit.Kilometres), "360km/h");
        ExpectText(NavFormat.Speed(100f, DistanceUnit.StatuteMiles), "224mph");
        ExpectText(NavFormat.Speed(-3f, DistanceUnit.NauticalMiles), "0kt");
    }

    private static void TrackAltitude()
    {
        ExpectText(TrackBlock.Altitude(3780f, DistanceUnit.NauticalMiles), "12.4k ft");
        ExpectText(TrackBlock.Altitude(244f, DistanceUnit.NauticalMiles), "0.8k ft");
        ExpectText(TrackBlock.Altitude(10500f, DistanceUnit.StatuteMiles), "34.4k ft");
        ExpectText(TrackBlock.Altitude(3784f, DistanceUnit.Kilometres), "3780 m");
        ExpectText(TrackBlock.Altitude(-5f, DistanceUnit.NauticalMiles), "0.0k ft");
    }

    private static void CallsignFromUnitName()
    {
        Expect(TrackBlock.Callsign("Baanish [FA-26]", "FA-26") == "Baanish", "expected the player's name");
        Expect(TrackBlock.Callsign("FA-26", "FA-26") == null, "expected no callsign for an AI aircraft");
        Expect(TrackBlock.Callsign(" [FA-26]", "FA-26") == null, "expected no callsign for an empty name");
        Expect(TrackBlock.Callsign("A very long player name [FA-26]", "FA-26") == "A very long play", "expected a long name cut to 16");
    }

    private static void TrendThresholds()
    {
        Expect(TrackBlock.TrendOf(1.4f) == TrackTrend.Level, "expected level under the threshold");
        Expect(TrackBlock.TrendOf(1.6f) == TrackTrend.Climbing, "expected a climb past it");
        Expect(TrackBlock.TrendOf(-1.6f) == TrackTrend.Descending, "expected a descent past it");
    }

    private static void DataBlockPinned()
    {
        var reading = Reading("Baanish [FA-26]", "FA-26", new Vector2(0, 18 * 1852f), 3780f, 420 * Knot, 270f);
        ExpectText(TrackBlock.Format(reading, TrackTrend.Climbing, Bases(), DistanceUnit.NauticalMiles),
            "Baanish FA-26\n12.4k ft ^ 420kt 270°\nNBSCLI 000° 18nm");
        ExpectText(TrackBlock.Format(reading, TrackTrend.Descending, Bases(), DistanceUnit.NauticalMiles),
            "Baanish FA-26\n12.4k ft v 420kt 270°\nNBSCLI 000° 18nm");
    }

    private static void DataBlockMetric()
    {
        var reading = Reading("Baanish [FA-26]", "FA-26", new Vector2(0, 18 * 1852f), 3780f, 420 * Knot, 270f);
        ExpectText(TrackBlock.Format(reading, TrackTrend.Level, Bases(), DistanceUnit.Kilometres),
            "Baanish FA-26\n3780 m 778km/h 270°\nNBSCLI 000° 33km");
    }

    private static void DataBlockAiNoAirbase()
    {
        var reading = Reading("KR-67", "KR-67", new Vector2(5000, 0), 1500f, 300 * Knot, 89.6f);
        ExpectText(TrackBlock.Format(reading, TrackTrend.Level, new List<AirbaseFix>(), DistanceUnit.NauticalMiles), "KR-67\n4.9k ft 300kt 090°");
    }

    private static void NearestAirbase()
    {
        var bases = Bases();
        Expect(TrackBlock.TryNearest(bases, new Vector2(30000, 2000), out var nearest) && nearest.Name == "HGSHD", $"expected the east base, got {nearest.Name}");
        Expect(!TrackBlock.TryNearest(new List<AirbaseFix>(), Vector2.Zero, out _), "expected none without airbases");
        var reading = Reading("FA-26", "FA-26", new Vector2(40000, 0), 1000f, 100f, 0f);
        var text = TrackBlock.Format(reading, TrackTrend.Level, bases, DistanceUnit.NauticalMiles);
        Expect(text.EndsWith("\nHGSHD 270° 5.4nm", StringComparison.Ordinal), $"expected range and bearing from the east base, got {text}");
    }

    private static void StoreRefusesDuplicateAndCap()
    {
        var store = new TrackStore();
        Expect(store.TryAdd(new TrackEntry(Viper, Yellow, Vector2.Zero), 2), "expected the first track");
        Expect(!store.TryAdd(new TrackEntry(Viper, Cyan, Vector2.Zero), 2), "expected a second track on one unit refused");
        Expect(store.TryAdd(new TrackEntry(Tanker, Yellow, Vector2.Zero), 2), "expected a second unit tracked");
        Expect(!store.TryAdd(new TrackEntry(Truck, Yellow, Vector2.Zero), 2), "expected the cap to refuse a third");
        Expect(store.Remove(Viper) && !store.Contains(Viper) && store.Count == 1, "expected the track removed");
        Expect(!store.Remove(Viper), "expected nothing to remove twice");
        store.Clear();
        Expect(store.Count == 0, "expected the store empty");
    }

    private static void ClickTracksAndDrops()
    {
        var (tool, _, _) = Setup();
        tool.OnClick(OnUnit(Viper));
        Expect(tool.Tracks.Contains(Viper) && !tool.Warning, "expected the aircraft tracked");
        Expect(tool.Tracks.Entries[0].Text.StartsWith("Baanish FA-26\n", StringComparison.Ordinal), $"expected a block at once, got {tool.Tracks.Entries[0].Text}");
        ExpectText(tool.Counter, "1/10");
        tool.OnClick(OnUnit(Tanker));
        Expect(tool.Tracks.Count == 2, "expected several tracks at once");
        tool.OnClick(OnUnit(Viper));
        Expect(!tool.Tracks.Contains(Viper) && tool.Tracks.Count == 1, "expected the second click to drop the track");
        ExpectText(tool.Counter, "1/10");
    }

    private static void ClickRefusesOthers()
    {
        var (tool, _, _) = Setup();
        tool.OnClick(new MapPointer(new Vector2(100, 100), null));
        Expect(tool.Tracks.Count == 0 && !tool.Warning, "expected a ground click to do nothing");
        tool.OnClick(OnUnit(Truck));
        Expect(tool.Tracks.Count == 0 && tool.Warning, "expected a unit the source refuses to warn and track nothing");
        tool.OnClick(OnUnit(Viper));
        Expect(tool.Tracks.Count == 1 && !tool.Warning, "expected the warning cleared by a good click");
    }

    private static void ClickPastCapWarns()
    {
        var (tool, source, _) = Setup();
        source.MaxTracks = 1;
        tool.OnClick(OnUnit(Viper));
        tool.OnClick(OnUnit(Tanker));
        Expect(tool.Tracks.Count == 1 && tool.Warning && tool.Status.Contains("limit"), $"expected the limit, got {tool.Status}");
        tool.OnClick(OnUnit(Viper));
        Expect(tool.Tracks.Count == 0 && !tool.Warning, "expected a tracked aircraft still dropped at the cap");
    }

    private static void TrackGoesWithAircraft()
    {
        var (tool, source, _) = Setup();
        tool.OnClick(OnUnit(Viper));
        tool.OnClick(OnUnit(Tanker));
        tool.OverlayInvalid = false;
        source.Aircraft.Remove(Viper);
        tool.OnFrame(Labels);
        Expect(!tool.Tracks.Contains(Viper) && tool.Tracks.Contains(Tanker), "expected only the gone aircraft's track to go");
        Expect(tool.OverlayInvalid, "expected the map redrawn");
    }

    private static void MissionAndTeamClear()
    {
        var (tool, _, _) = Setup();
        tool.OnClick(OnUnit(Viper));
        tool.OnMissionStart();
        Expect(tool.Tracks.Count == 0, "expected a new mission to clear the tracks");
        tool.OnClick(OnUnit(Viper));
        tool.OnTeamChange();
        Expect(tool.Tracks.Count == 0, "expected a team change to clear the tracks");
    }

    private static void RefreshesOnceASecond()
    {
        var (tool, source, _) = Setup();
        tool.OnClick(OnUnit(Viper));
        var first = tool.Tracks.Entries[0].Text;
        source.Climb(Viper, 300f);
        source.Time = 10.5f;
        tool.OverlayInvalid = false;
        tool.OnFrame(Labels);
        Expect(ReferenceEquals(tool.Tracks.Entries[0].Text, first) && !tool.OverlayInvalid, "expected no refresh within a second");
        source.Time = 11f;
        tool.OnFrame(Labels);
        var text = tool.Tracks.Entries[0].Text;
        Expect(text.Contains("13.4k ft ^", StringComparison.Ordinal) && tool.OverlayInvalid, $"expected a climb after a second, got {text}");
        source.Time = 12f;
        tool.OnFrame(Labels);
        text = tool.Tracks.Entries[0].Text;
        Expect(text.Contains("13.4k ft 420kt", StringComparison.Ordinal), $"expected level once the altitude holds, got {text}");
        source.Climb(Viper, -300f);
        source.Time = 13f;
        tool.OnFrame(Labels);
        text = tool.Tracks.Entries[0].Text;
        Expect(text.Contains("12.4k ft v", StringComparison.Ordinal), $"expected a descent, got {text}");
    }

    private static void UnitsRebuildAtOnce()
    {
        var (tool, _, context) = Setup();
        tool.OnClick(OnUnit(Viper));
        context.Units = DistanceUnit.Kilometres;
        tool.OnFrame(Labels);
        var text = tool.Tracks.Entries[0].Text;
        Expect(text.Contains("3780 m", StringComparison.Ordinal), $"expected meters at once, got {text}");
    }

    private static void DrawsRingAndBlock()
    {
        var (tool, source, context) = Setup();
        tool.OnClick(OnUnit(Viper));
        context.Color = Cyan;
        tool.OnClick(OnUnit(Tanker));
        var canvas = new RecordingCanvas();
        tool.DrawOverlay(canvas);
        Expect(canvas.Rings.Count == 2 && canvas.Labels.Count == 2, $"expected two rings and two blocks, got {canvas.Rings.Count} and {canvas.Labels.Count}");
        Expect(canvas.Rings[0].Radius == MapCanvasMetrics.TrackRingRadius * 10f && canvas.Rings[0].Center == new Vector2(0, 18 * 1852f),
            $"expected the ring round the aircraft, got {canvas.Rings[0].Center} r {canvas.Rings[0].Radius}");
        Expect(canvas.Labels[0].Anchor.Equals(LabelAnchor.Track(new Vector2(0, 18 * 1852f))), "expected the block anchored on the aircraft");
        Expect(canvas.Rings[0].Color == Yellow && canvas.Rings[1].Color == Cyan && canvas.Labels[1].Color == Cyan, "expected each track in the colour it was placed in");
        source.Shown = false;
        tool.OnFrame(Labels);
        Expect(tool.OverlayInvalid, "expected hiding to redraw");
        canvas = new RecordingCanvas();
        tool.DrawOverlay(canvas);
        Expect(canvas.Rings.Count == 0 && canvas.Labels.Count == 0, "expected nothing drawn while hidden");
    }

    private static void BlockUpperRightOnLeader()
    {
        var label = TrackLabel();
        new LabelLayout().Place(new List<PlacedLabel> { label }, new List<LabelBox>());
        var corner = LabelLayout.TrackReach * MathF.Sqrt(0.5f);
        Expect(label.Slot == 0 && Near(label.Center, new Vector2(corner + 30, corner + 12)), $"expected upper right, got {label.Center}");
        var ring = MapCanvasMetrics.TrackRingRadius * MathF.Sqrt(0.5f);
        Expect(label.Leader && Near(label.LeaderTo, new Vector2(corner, corner)) && Near(label.LeaderFrom, new Vector2(ring, ring)),
            $"expected a leader from the ring to the block's corner, got {label.LeaderFrom} to {label.LeaderTo}");
    }

    private static void BlockTriesCornersThenFurther()
    {
        var corner = LabelLayout.TrackReach * MathF.Sqrt(0.5f);
        var label = TrackLabel();
        new LabelLayout().Place(new List<PlacedLabel> { label }, new List<LabelBox> { new(new Vector2(0, 0), new Vector2(200, 200)) });
        Expect(label.Slot == 1 && Near(label.Center, new Vector2(-corner - 30, corner + 12)), $"expected upper left, got {label.Center}");
        label = TrackLabel();
        new LabelLayout().Place(new List<PlacedLabel> { label }, new List<LabelBox> { new(new Vector2(-200, 0), new Vector2(200, 200)) });
        Expect(label.Slot == 2 && Near(label.Center, new Vector2(corner + 30, -corner - 12)), $"expected lower right, got {label.Center}");
        label = TrackLabel();
        new LabelLayout().Place(new List<PlacedLabel> { label }, new List<LabelBox> { new(new Vector2(-80, -33), new Vector2(80, 33)) });
        Expect(label.Slot == 4 && Near(label.Center, new Vector2(2 * corner + 30, 2 * corner + 12)), $"expected upper right further out, got {label.Center}");
        Expect(LabelLayout.SlotCount(LabelKind.Track) == 8, "expected eight slots");
    }

    private static PlacedLabel TrackLabel() => new() { Anchor = LabelAnchor.Track(Vector2.Zero), HalfSize = new Vector2(30, 12), Text = "block" };

    private static bool Near(Vector2 actual, Vector2 expected) => Vector2.Distance(actual, expected) < 0.01f;

    private static AircraftReading Reading(string name, string type, Vector2 at, float altitude, float speed, float heading) =>
        new(name, type, new Vector3(at.X, altitude, at.Y), speed, heading);

    /// <summary>A base at the origin and one 50 km east.</summary>
    private static List<AirbaseFix> Bases() => new()
    {
        new AirbaseFix("NBSCLI", Vector2.Zero),
        new AirbaseFix("HGSHD", new Vector2(50000, 0)),
    };

    private static MapPointer OnUnit(uint unitId) => new(Vector2.Zero, new MapPoint(Vector2.Zero, unitId));

    private static (TrackTool Tool, FakeSource Source, FakeContext Context) Setup()
    {
        var source = new FakeSource();
        source.Aircraft[Viper] = Reading("Baanish [FA-26]", "FA-26", new Vector2(0, 18 * 1852f), 3780f, 420 * Knot, 270f);
        source.Aircraft[Tanker] = Reading("KC-81", "KC-81", new Vector2(20000, 0), 6000f, 280 * Knot, 90f);
        var context = new FakeContext();
        return (new TrackTool(context, source), source, context);
    }

    private static readonly NoLabels Labels = new();

    private sealed class FakeSource : ITrackSource
    {
        public Dictionary<uint, AircraftReading> Aircraft { get; } = new();
        public float Time { get; set; } = 10f;
        public int MaxTracks { get; set; } = 10;
        public bool Shown { get; set; } = true;

        public bool TryRead(uint unitId, out AircraftReading reading) => Aircraft.TryGetValue(unitId, out reading);

        public IReadOnlyList<AirbaseFix> Airbases() => Bases();

        /// <summary>Moves the aircraft up by <paramref name="meters"/>.</summary>
        public void Climb(uint unitId, float meters)
        {
            var old = Aircraft[unitId];
            Aircraft[unitId] = new AircraftReading(old.UnitName, old.TypeName, old.Position + new Vector3(0, meters, 0), old.Speed, old.Heading);
        }
    }

    /// <summary>Every point, anchored or not, resolves where it was last seen.</summary>
    private sealed class FakeContext : IMapToolContext
    {
        public ShapeStore Shapes { get; } = new();
        public ShapeColor Color { get; set; } = Yellow;
        public float LineWidth => 1.5f;
        public DistanceUnit Units { get; set; } = DistanceUnit.NauticalMiles;
        public float MetersPerIconUnit => 10f;
        public float TextSize => 10f;
        public MapPoint? OwnAircraft => null;

        public bool TryResolve(MapPoint point, out Vector2 position)
        {
            position = point.Position;
            return true;
        }

        public bool TryResolveWorld(MapPoint point, out Vector3 position)
        {
            position = new Vector3(point.Position.X, 0f, point.Position.Y);
            return true;
        }

        public float GroundElevation(Vector2 position) => 0f;

        public bool IsUnitGone(uint unitId) => false;
    }

    private sealed class RecordingCanvas : IMapCanvas
    {
        public List<(Vector2 Center, float Radius, ShapeColor Color)> Rings { get; } = new();
        public List<(LabelAnchor Anchor, string Text, ShapeColor Color)> Labels { get; } = new();
        public DistanceUnit Units => DistanceUnit.NauticalMiles;
        public float MetersPerIconUnit => 10f;
        public float TextSize => 10f;
        public MapPoint? OwnAircraft => null;

        public bool TryResolve(MapPoint point, out Vector2 position)
        {
            position = point.Position;
            return true;
        }

        public bool TryResolveWorld(MapPoint point, out Vector3 position)
        {
            position = new Vector3(point.Position.X, 0f, point.Position.Y);
            return true;
        }

        public void Line(Vector2 from, Vector2 to, ShapeColor color)
        {
        }

        public void Arrow(Vector2 from, Vector2 to, ShapeColor color)
        {
        }

        public void Polyline(IReadOnlyList<Vector2> points, ShapeColor color)
        {
        }

        public void Circle(Vector2 center, float radius, ShapeColor color) => Rings.Add((center, radius, color));

        public void Marker(Vector2 position, ShapeColor color)
        {
        }

        public void Label(LabelAnchor anchor, string text, ShapeColor color) => Labels.Add((anchor, text, color));
    }

    private sealed class NoLabels : IWorldLabels
    {
        public void Add(Vector3 position, string text, ShapeColor color)
        {
        }

        public void Ring(Vector3 center, float radius, ShapeColor color, object owner)
        {
        }
    }
}
