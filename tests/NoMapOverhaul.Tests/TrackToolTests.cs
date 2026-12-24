using System.Numerics;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.MapTools.Track;
using NoMapOverhaul.Runways;
using NoMapOverhaul.Sharing;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>
/// The Track tool: the data block's text, the tool's clicks and clean-up, sharing a track, and where the block sits. Positions are meters, X east and Y north; the fake map has 10 m per icon unit.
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
        ("a player's name splits into name and callsign at its last bar", SplitsPlayerName),
        ("north reads 360 in headings and bearings", NorthIs360),
        ("climbing or descending past 300 ft a minute shows a trend", TrendThresholds),
        ("the data block reads type, callsign, name, altitude, trend, speed, heading, and grid square", DataBlockPinned),
        ("the data block follows the metric unit setting", DataBlockMetric),
        ("an AI aircraft off the map grid gives a two-line block", DataBlockOffGrid),
        ("beside formation info the block leaves out the type and altitude, and drops an empty first line", DataBlockBesideFormation),
        ("a block changes its grid square only when the square does", GridSquareChangesWithSquare),
        ("a block that reads the same again keeps the string it has", UnchangedBlockKeepsItsText),
        ("the runway line reads the targeted end's name and the range from its threshold", RunwayLinePinned),
        ("a targeted runway adds its line under the grid square, and clearing it takes the line away", RunwayLineWhileTargeted),
        ("a pilot's emergency adds its line over the grid square on own and teammates' tracks, and clearing it takes the line away", EmergencyLine),
        ("a pilot's emergency line draws in its own colour and the rest of the block keeps the track's", EmergencyLineColour),
        ("a track whose fix holds without a live sighting measures its runway line from its last known position", StaleFixRunwayFromShown),
        ("a pilot's off-norm pick turns their track the off-norm colour, and a pick back in the norm turns it back", OffNormPickRecoloursTrack),
        ("an off-norm track gets a second ring on every palette colour, white included, and keeps its runway line", OffNormShowsInEveryPaletteColour),
        ("a pilot on final gets a glide path scale beside the block, in its units, and the runway line stays as it was", GlideScaleBesideBlock),
        ("clicking an aircraft tracks it and clicking it again drops it", ClickTracksAndDrops),
        ("placing and dropping a track undoes like any drawing", DropUndoes),
        ("clicking the ground or a non-friendly unit tracks nothing", ClickRefusesOthers),
        ("a click tracks the aircraft in reach over a nearer ground unit, and drops it the same way", ClickPrefersAircraft),
        ("past the track or drawing limit a click says so and tracks nothing", ClickPastCapWarns),
        ("a track goes when its aircraft dies, despawns, or changes side, and undo can't bring it back", TrackGoesWithAircraft),
        ("the block refreshes once a second and shows the trend since the last refresh", RefreshesOnceASecond),
        ("the aircraft's telemetry is read on the frames a block refreshes, not on every frame", ReadsOnRefreshFramesOnly),
        ("every block refreshes on the same second, whenever its track was placed", EveryBlockRefreshesOnTheSameSecond),
        ("changing units rebuilds the block at once", UnitsRebuildAtOnce),
        ("each track draws a ring and its block in its own colour, and keeps its block when recoloured", DrawsRingAndBlock),
        ("the block shows under the aircraft in the 3D view unless turned off", BlockInHud),
        ("the 3D block leaves out what formation info shows only on that aircraft, and the map block stays whole", HudBlockBesideFormation),
        ("a teammate's track gets its block from this player's game, and hides while the aircraft can't be read", ReceivedTrackUsesOwnGame),
        ("tracks still refresh for the maps while the 3D view's drawings are hidden", RefreshesWhileHiddenInWorld),
        ("a shared track carries the aircraft's id and colour only", SharedTrackCarriesIdOnly),
        ("one block per aircraft: your own track first, then the first teammate's", OneBlockPerAircraft),
        ("a track Other channels opacity hides leaves the map to the next track and keeps its 3D block", HiddenTrackLeavesMap),
        ("a block filling in or hiding marks the track for a redraw, and an unchanged block doesn't", BlockChangeRedraws),
        ("a track whose fix holds without a live sighting shows at the last known position", StaleFixStillShows),
        ("a track whose fix holds without a live sighting names the grid square of its last known position", StaleFixMeasuresFromShown),
        ("placing, dropping, losing, and receiving a track each log a line", TrackEventsLogged),
        ("private tracks leave no placement, removal or loss log", PrivateTracks),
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

    private static void SplitsPlayerName()
    {
        TrackBlock.SplitPlayerName("Baanish | Viper 1-1", out var name, out var callsign);
        Expect(name == "Baanish" && callsign == "Viper 1-1", $"expected name and callsign, got {name} and {callsign}");
        TrackBlock.SplitPlayerName("A|B | Falcon 2-3 ", out name, out callsign);
        Expect(name == "A|B" && callsign == "Falcon 2-3", $"expected the last bar to split, got {name} and {callsign}");
        TrackBlock.SplitPlayerName(" Baanish ", out name, out callsign);
        Expect(name == "Baanish" && callsign == null, "expected no callsign without a bar");
        TrackBlock.SplitPlayerName("Baanish |", out name, out callsign);
        Expect(name == "Baanish |" && callsign == null, "expected the whole name with nothing after the bar");
        ExpectText(TrackBlock.Shorten("Viper [72nd VFS]"), "Viper [72nd VFS]");
        ExpectText(TrackBlock.Shorten("Nightingale 12-34"), "Nighting.. 12-34");
        ExpectText(TrackBlock.Shorten("Commander Alexandria"), "Commander Alex..");
        TrackBlock.SplitPlayerName("| Viper 1-1", out name, out callsign);
        Expect(name == "| Viper 1-1" && callsign == null, "expected the whole name with nothing before the bar");
    }

    private static void NorthIs360()
    {
        ExpectText(TrackBlock.Heading(0f), "360°");
        ExpectText(TrackBlock.Heading(359.6f), "360°");
        ExpectText(TrackBlock.Heading(0.4f), "360°");
        ExpectText(TrackBlock.Heading(1f), "001°");
    }

    private static void TrendThresholds()
    {
        Expect(TrackBlock.TrendOf(1.4f) == TrackTrend.Level, "expected level under the threshold");
        Expect(TrackBlock.TrendOf(1.6f) == TrackTrend.Climbing, "expected a climb past it");
        Expect(TrackBlock.TrendOf(-1.6f) == TrackTrend.Descending, "expected a descent past it");
    }

    private static void DataBlockPinned()
    {
        var reading = Reading("FA-26", "Viper 1-1", "Baanish", new Vector2(0, 18 * 1852f), 3780f, 420 * Knot, 270f);
        ExpectText(TrackBlock.Format(reading, TrackTrend.Climbing, "Jh122", DistanceUnit.NauticalMiles),
            "FA-26 Viper 1-1 Baanish\n12.4k ft ^ 420kt 270°\nJh122");
        ExpectText(TrackBlock.Format(reading, TrackTrend.Descending, "Jh122", DistanceUnit.NauticalMiles),
            "FA-26 Viper 1-1 Baanish\n12.4k ft v 420kt 270°\nJh122");
        var noCallsign = Reading("FA-26", null, "A very long player name", new Vector2(0, 0), 3780f, 420 * Knot, 0f);
        ExpectText(TrackBlock.Format(noCallsign, TrackTrend.Level, null, DistanceUnit.NauticalMiles), "FA-26 A very long play\n12.4k ft 420kt 360°");
    }

    private static void DataBlockMetric()
    {
        var reading = Reading("FA-26", "Viper 1-1", "Baanish", new Vector2(0, 18 * 1852f), 3780f, 420 * Knot, 270f);
        ExpectText(TrackBlock.Format(reading, TrackTrend.Level, "Jh122", DistanceUnit.Kilometres),
            "FA-26 Viper 1-1 Baanish\n3780 m 778km/h 270°\nJh122");
    }

    private static void DataBlockOffGrid()
    {
        var reading = Reading("KR-67", null, null, new Vector2(5000, 0), 1500f, 300 * Knot, 89.6f);
        ExpectText(TrackBlock.Format(reading, TrackTrend.Level, null, DistanceUnit.NauticalMiles), "KR-67\n4.9k ft 300kt 090°");
    }

    private static void DataBlockBesideFormation()
    {
        var reading = Reading("FA-26", "Viper 1-1", "Baanish", new Vector2(0, 18 * 1852f), 3780f, 420 * Knot, 270f);
        ExpectText(TrackBlock.Format(reading, TrackTrend.Climbing, "Jh122\nAGRPL RWY 32 140° 12nm", DistanceUnit.NauticalMiles, besideFormation: true),
            "Viper 1-1 Baanish\n420kt 270°\nJh122\nAGRPL RWY 32 140° 12nm");
        var ai = Reading("KR-67", null, null, new Vector2(5000, 0), 1500f, 300 * Knot, 89.6f);
        ExpectText(TrackBlock.Format(ai, TrackTrend.Level, "Jh122", DistanceUnit.NauticalMiles, besideFormation: true), "300kt 090°\nJh122");
        ExpectText(TrackBlock.Format(ai, TrackTrend.Level, null, DistanceUnit.Kilometres, besideFormation: true), "556km/h 090°");
    }

    private static void GridSquareChangesWithSquare()
    {
        var mark = new TrackMark(new MapPoint(Vector2.Zero, Viper), Yellow);
        var reading = Reading("FA-26", "Viper 1-1", "Baanish", new Vector2(0, 18 * 1852f), 3780f, 420 * Knot, 270f);
        mark.Refresh(reading, 10f, DistanceUnit.NauticalMiles, "Jh122");
        var built = mark.Revision;
        mark.Refresh(reading, 11f, DistanceUnit.NauticalMiles, "Jh122");
        Expect(mark.Revision == built, "expected the same square to leave the block alone");
        mark.Refresh(reading, 12f, DistanceUnit.NauticalMiles, "Jh123");
        Expect(mark.Revision != built && mark.Text.EndsWith("\nJh123", StringComparison.Ordinal), $"expected the new square, got {mark.Text}");
    }

    private static void UnchangedBlockKeepsItsText()
    {
        var mark = new TrackMark(new MapPoint(Vector2.Zero, Viper), Yellow);
        var reading = Reading("FA-26", "Viper 1-1", "Baanish", new Vector2(0, 18 * 1852f), 3780f, 420 * Knot, 270f);
        mark.Refresh(reading, 10f, DistanceUnit.NauticalMiles, "Jh122");
        var text = mark.Text;
        mark.Refresh(reading, 11f, DistanceUnit.NauticalMiles, "Jh122");
        Expect(ReferenceEquals(mark.Text, text), "expected a block whose values read the same to keep its string");
        mark.Refresh(Reading("FA-26", "Viper 1-1", "Baanish", new Vector2(0, 18 * 1852f), 3780f, 420 * Knot, 268f), 12f,
            DistanceUnit.NauticalMiles, "Jh122");
        Expect(!ReferenceEquals(mark.Text, text) && mark.Text.EndsWith("268°\nJh122", StringComparison.Ordinal),
            $"expected a new block once the heading reads differently, got {mark.Text}");
    }

    private static void RunwayLinePinned()
    {
        var end = new RunwayEnd("AGRPL 32", new Vector2(1000, 2000));
        var northEast = new Vector3(1000 + 12 * 1852f * MathF.Sin(MathF.PI / 4), 3780f, 2000 + 12 * 1852f * MathF.Cos(MathF.PI / 4));
        ExpectText(TrackBlock.RunwayLine(end, northEast, DistanceUnit.NauticalMiles), "AGRPL 32 12nm");
        ExpectText(TrackBlock.RunwayLine(end, northEast, DistanceUnit.Kilometres), "AGRPL 32 22km");
        ExpectText(TrackBlock.RunwayLine(end, new Vector3(1000, 0, 2000 + 5000), DistanceUnit.NauticalMiles), "AGRPL 32 2.7nm");
    }

    private static void RunwayLineWhileTargeted()
    {
        var (tool, source, context) = Setup();
        tool.OnClick(OnUnit(Viper));
        var mark = Marks(context)[0];
        Expect(mark.Text.EndsWith("270°\nZ3", StringComparison.Ordinal), $"expected no runway line with none targeted, got {mark.Text}");
        source.TargetedRunway = new RunwayEnd("AGRPL 32", Vector2.Zero);
        source.Time += 1f;
        tool.OnFrame(new RecordingLabels());
        Expect(mark.Text.EndsWith("\nZ3\nAGRPL 32 18nm", StringComparison.Ordinal), $"expected the runway line under the square, got {mark.Text}");
        source.TargetedRunway = null;
        source.Time += 1f;
        tool.OnFrame(new RecordingLabels());
        Expect(mark.Text.EndsWith("270°\nZ3", StringComparison.Ordinal), $"expected clearing the target to take the line away, got {mark.Text}");
    }

    private static void EmergencyLine()
    {
        var (tool, source, context) = Setup();
        tool.OnClick(OnUnit(Viper));
        var mark = Marks(context)[0];
        var received = new TrackMark(new MapPoint(Vector2.Zero, Tanker), Cyan);
        source.Emergencies[Viper] = Emergency.Mayday;
        source.Emergencies[Tanker] = Emergency.MinFuel;
        source.TargetedRunway = new RunwayEnd("AGRPL 32", Vector2.Zero);
        source.Time += 1f;
        tool.OnFrame(new RecordingLabels());
        tool.FollowReceived(received, new RecordingLabels());
        Expect(mark.Text.EndsWith("270°\nMAYDAY\nZ3\nAGRPL 32 18nm", StringComparison.Ordinal), $"expected the emergency over the square, got {mark.Text}");
        Expect(received.Text.EndsWith("090°\nMIN FUEL\nZ0\nAGRPL 32 0.0nm", StringComparison.Ordinal), $"expected a teammate's track to show it too, got {received.Text}");
        source.Emergencies.Clear();
        source.Time += 1f;
        tool.OnFrame(new RecordingLabels());
        Expect(mark.Text.EndsWith("270°\nZ3\nAGRPL 32 18nm", StringComparison.Ordinal), $"expected the line gone once cleared, got {mark.Text}");
    }

    private static void EmergencyLineColour()
    {
        var (tool, source, context) = Setup();
        tool.OnClick(OnUnit(Viper));
        var mark = Marks(context)[0];
        source.Emergencies[Viper] = Emergency.Mayday;
        source.Time += 1f;
        var labels = new RecordingLabels();
        tool.OnFrame(labels);
        var canvas = new RecordingCanvas();
        mark.Draw(canvas);
        var label = canvas.Labels[0];
        Expect(label.Color == Yellow && label.Accent is { } mayday && mayday.Line == Array.IndexOf(mark.Text.Split('\n'), "MAYDAY") &&
               mayday.Color == EmergencyRules.DistressColor,
            $"expected the MAYDAY line in red on a block in the track's own colour, got {label.Accent}");
        Expect(labels.Below[0].Accent.Equals(label.Accent), "expected the 3D block's MAYDAY line in the same red");
        source.Emergencies[Viper] = Emergency.MinFuel;
        source.Time += 1f;
        labels = new RecordingLabels();
        tool.OnFrame(labels);
        canvas = new RecordingCanvas();
        mark.Draw(canvas);
        label = canvas.Labels[0];
        Expect(label.Color == Yellow && label.Accent is { } minFuel &&
               minFuel.Line == Array.IndexOf(mark.Text.Split('\n'), "MIN FUEL") && minFuel.Color == EmergencyRules.MinFuelColor &&
               labels.Below[0].Accent.Equals(label.Accent),
            $"expected the MIN FUEL line in amber on the map and in the 3D view, got {label.Accent}");
        source.Emergencies.Clear();
        source.Time += 1f;
        labels = new RecordingLabels();
        tool.OnFrame(labels);
        canvas = new RecordingCanvas();
        mark.Draw(canvas);
        Expect(canvas.Labels[0].Accent == null && labels.Below[0].Accent == null, "expected no accented line once cleared");
    }

    private static void OffNormPickRecoloursTrack()
    {
        var (tool, source, context) = Setup();
        tool.OnClick(OnUnit(Viper));
        source.TargetedRunway = new RunwayEnd("SNDRFT 18", Vector2.Zero, offNorm: true);
        source.Time += 1f;
        tool.OnFrame(new RecordingLabels());
        var canvas = new RecordingCanvas();
        Marks(context)[0].Draw(canvas);
        Expect(canvas.Rings[0].Color == AtcView.OffNormColor && canvas.Labels[0].Color == AtcView.OffNormColor,
            "expected an off-norm pick to draw the track in the off-norm colour");
        Expect(((TrackMark)Marks(context)[0].WithColor(Cyan)).OffNorm, "expected a recoloured track to stay off the norm");
        source.TargetedRunway = new RunwayEnd("SNDRFT 18", Vector2.Zero);
        source.Time += 1f;
        tool.OnFrame(new RecordingLabels());
        canvas = new RecordingCanvas();
        Marks(context)[0].Draw(canvas);
        Expect(canvas.Rings[0].Color == Yellow && canvas.Labels[0].Color == Yellow, "expected a pick back in the norm to draw the track as placed");
    }

    private static void OffNormShowsInEveryPaletteColour()
    {
        foreach (var color in ShapeColor.Palette)
        {
            var normal = DrawnPick(color, offNorm: false);
            var offNorm = DrawnPick(color, offNorm: true);
            Expect(normal.Rings.Count == 1 && normal.Rings[0].Color == color,
                $"expected one ring in {color} for a pick in the norm, got {normal.Rings.Count}");
            Expect(offNorm.Rings.Count == 2 && offNorm.Rings[0].Color == AtcView.OffNormColor && offNorm.Rings[1].Color == AtcView.OffNormColor &&
                   offNorm.Rings[1].Radius > offNorm.Rings[0].Radius && offNorm.Rings[0].Center == offNorm.Rings[1].Center,
                $"expected a second, wider off-norm ring round a track in {color}, got {offNorm.Rings.Count} rings");
            Expect(normal.Labels[0].Text == offNorm.Labels[0].Text && normal.Labels[0].Text.Contains("SNDRFT 18 ") && !normal.Labels[0].Text.Contains("!"),
                $"expected the same runway line on and off the norm, got '{normal.Labels[0].Text}' and '{offNorm.Labels[0].Text}'");
        }
    }

    private static void GlideScaleBesideBlock()
    {
        var (tool, source, context) = Setup();
        tool.OnClick(OnUnit(Viper));
        source.TargetedRunway = new RunwayEnd("SNDRFT 18", Vector2.Zero);
        source.Time += 1f;
        tool.OnFrame(new RecordingLabels());
        var off = new RecordingCanvas();
        Marks(context)[0].Draw(off);
        Expect(off.Glides.Count == 1 && off.Glides[0] == null, "expected no scale off final");

        source.TargetedRunway = new RunwayEnd("SNDRFT 18", Vector2.Zero, glideDeviation: 36.6f);
        source.Time += 1f;
        tool.OnFrame(new RecordingLabels());
        var mark = Marks(context)[0];
        var on = new RecordingCanvas();
        mark.Draw(on);
        Expect(on.Glides[0] is { Text: "+120ft" }, $"expected a +120ft scale on final, got '{on.Glides[0]?.Text}'");
        Expect(on.Labels[0].Text == off.Labels[0].Text, $"expected the same block text on final, got '{on.Labels[0].Text}'");
        Expect(((TrackMark)mark.WithColor(Cyan)).Glide is { Text: "+120ft" }, "expected a recoloured track to keep its scale");

        context.Units = DistanceUnit.Kilometres;
        tool.OnFrame(new RecordingLabels());
        Expect(mark.Glide is { Text: "+35m" }, $"expected the scale in metres, got '{mark.Glide?.Text}'");
    }

    private static RecordingCanvas DrawnPick(ShapeColor color, bool offNorm)
    {
        var (tool, source, context) = Setup();
        context.Color = color;
        tool.OnClick(OnUnit(Viper));
        source.TargetedRunway = new RunwayEnd("SNDRFT 18", Vector2.Zero, offNorm);
        source.Time += 1f;
        tool.OnFrame(new RecordingLabels());
        var canvas = new RecordingCanvas();
        Marks(context)[0].Draw(canvas);
        return canvas;
    }

    private static void StaleFixRunwayFromShown()
    {
        var (tool, source, context) = Setup();
        source.TargetedRunway = new RunwayEnd("AGRPL 32", Vector2.Zero);
        tool.OnClick(OnUnit(Viper));
        context.Live = false;
        source.Aircraft[Viper] = Reading("FA-26", "Viper 1-1", "Baanish", new Vector2(0, 30 * 1852f), 3780f, 420 * Knot, 270f);
        source.Time += 1f;
        tool.OnFrame(new RecordingLabels());
        var text = Marks(context)[0].Text;
        Expect(text.EndsWith("\nAGRPL 32 18nm", StringComparison.Ordinal), $"expected the range to where the map shows the aircraft, got {text}");
    }

    private static void ClickTracksAndDrops()
    {
        var (tool, _, context) = Setup();
        tool.OnClick(OnUnit(Viper));
        var marks = Marks(context);
        Expect(marks.Count == 1 && marks[0].At.UnitId == Viper && !tool.Warning, "expected the aircraft tracked");
        Expect(marks[0].Text.StartsWith("FA-26 Viper 1-1 Baanish\n", StringComparison.Ordinal), $"expected a block at once, got {marks[0].Text}");
        ExpectText(tool.Counter, "1/10");
        tool.OnClick(OnUnit(Tanker));
        Expect(Marks(context).Count == 2, "expected several tracks at once");
        tool.OnClick(OnUnit(Viper));
        marks = Marks(context);
        Expect(marks.Count == 1 && marks[0].At.UnitId == Tanker, "expected the second click to drop the track");
        ExpectText(tool.Counter, "1/10");
    }

    private static void DropUndoes()
    {
        var (tool, _, context) = Setup();
        tool.OnClick(OnUnit(Viper));
        tool.OnClick(OnUnit(Viper));
        Expect(Marks(context).Count == 0 && context.Shapes.Undo() && Marks(context).Count == 1, "expected undo to bring a dropped track back");
        Expect(context.Shapes.Undo() && Marks(context).Count == 0, "expected undo to take a new track away");
    }

    private static void ClickRefusesOthers()
    {
        var (tool, _, context) = Setup();
        tool.OnClick(new MapPointer(new Vector2(100, 100), null));
        Expect(Marks(context).Count == 0 && !tool.Warning, "expected a ground click to do nothing");
        tool.OnClick(OnUnit(Truck));
        Expect(Marks(context).Count == 0 && tool.Warning, "expected a unit the source refuses to warn and track nothing");
        tool.OnClick(OnUnit(Viper));
        Expect(Marks(context).Count == 1 && !tool.Warning, "expected the warning cleared by a good click");
    }

    private static void ClickPrefersAircraft()
    {
        var (tool, _, context) = Setup();
        var at = new Vector2(0, 18 * 1852f);
        var parked = new MapPointer(at, new MapPoint(at, Truck), new MapPoint(at, Viper));
        tool.OnClick(parked);
        var marks = Marks(context);
        Expect(marks.Count == 1 && marks[0].At.UnitId == Viper && !tool.Warning, "expected the aircraft under the ground unit's icon tracked");
        tool.OnClick(parked);
        Expect(Marks(context).Count == 0, "expected the same click to drop it");
    }

    private static void ClickPastCapWarns()
    {
        var (tool, source, context) = Setup();
        source.MaxTracks = 1;
        tool.OnClick(OnUnit(Viper));
        tool.OnClick(OnUnit(Tanker));
        Expect(Marks(context).Count == 1 && tool.Warning && tool.Status.Contains("limit"), $"expected the limit, got {tool.Status}");
        tool.OnClick(OnUnit(Viper));
        Expect(Marks(context).Count == 0 && !tool.Warning, "expected a tracked aircraft still dropped at the cap");
        context.Shapes.MaxShapes = 0;
        tool.OnClick(OnUnit(Viper));
        Expect(Marks(context).Count == 0 && tool.Warning, "expected the drawing limit to stop a track too");
    }

    private static void TrackGoesWithAircraft()
    {
        var (tool, source, context) = Setup();
        tool.OnClick(OnUnit(Viper));
        tool.OnClick(OnUnit(Tanker));
        source.Aircraft.Remove(Viper);
        tool.OnFrame(new RecordingLabels());
        var marks = Marks(context);
        Expect(marks.Count == 1 && marks[0].At.UnitId == Tanker, "expected only the gone aircraft's track to go");
        Expect(context.Shapes.Undo() && Marks(context).Count == 0, "expected undo to skip the gone track rather than bring it back");
    }

    private static void RefreshesOnceASecond()
    {
        var (tool, source, context) = Setup();
        tool.OnClick(OnUnit(Viper));
        var mark = Marks(context)[0];
        var first = mark.Text;
        var labels = new RecordingLabels();
        source.Climb(Viper, 300f);
        source.Time = 10.5f;
        tool.OnFrame(labels);
        Expect(ReferenceEquals(mark.Text, first), "expected no refresh within a second");
        source.Time = 11f;
        tool.OnFrame(labels);
        Expect(mark.Text.Contains("13.4k ft ^", StringComparison.Ordinal), $"expected a climb after a second, got {mark.Text}");
        source.Time = 12f;
        tool.OnFrame(labels);
        Expect(mark.Text.Contains("13.4k ft 420kt", StringComparison.Ordinal), $"expected level once the altitude holds, got {mark.Text}");
        source.Climb(Viper, -300f);
        source.Time = 13f;
        tool.OnFrame(labels);
        Expect(mark.Text.Contains("12.4k ft v", StringComparison.Ordinal), $"expected a descent, got {mark.Text}");
    }

    private static void ReadsOnRefreshFramesOnly()
    {
        var (tool, source, context) = Setup();
        tool.OnClick(OnUnit(Viper));
        var placed = source.Reads;
        var labels = new RecordingLabels();
        for (var frame = 1; frame < 60; frame++)
        {
            source.Time = 10f + frame / 60f;
            tool.OnFrame(labels);
        }

        Expect(source.Reads == placed, $"expected no telemetry read between refreshes, got {source.Reads - placed}");
        source.Time = 11f;
        tool.OnFrame(labels);
        Expect(source.Reads == placed + 1, $"expected one telemetry read on the refresh, got {source.Reads - placed}");
        Expect(Marks(context).Count == 1 && Marks(context)[0].Text.Length > 0, "expected the track to stay with its block");
    }

    private static void EveryBlockRefreshesOnTheSameSecond()
    {
        var (tool, source, context) = Setup();
        source.Time = 10.2f;
        tool.OnClick(OnUnit(Viper));
        source.Time = 10.7f;
        tool.OnClick(OnUnit(Tanker));
        var viper = Marks(context).Single(mark => mark.At.UnitId == Viper);
        var tanker = Marks(context).Single(mark => mark.At.UnitId == Tanker);
        var viperText = viper.Text;
        var tankerText = tanker.Text;
        source.Climb(Viper, 300f);
        source.Climb(Tanker, 300f);
        source.Time = 10.9f;
        tool.OnFrame(new RecordingLabels());
        Expect(ReferenceEquals(viper.Text, viperText) && ReferenceEquals(tanker.Text, tankerText),
            "expected both blocks to wait for the next second");
        source.Time = 11.05f;
        tool.OnFrame(new RecordingLabels());
        Expect(!ReferenceEquals(viper.Text, viperText) && !ReferenceEquals(tanker.Text, tankerText),
            "expected both blocks to rebuild on the same second");
    }

    private static void UnitsRebuildAtOnce()
    {
        var (tool, _, context) = Setup();
        tool.OnClick(OnUnit(Viper));
        context.Units = DistanceUnit.Kilometres;
        tool.OnFrame(new RecordingLabels());
        var text = Marks(context)[0].Text;
        Expect(text.Contains("3780 m", StringComparison.Ordinal), $"expected meters at once, got {text}");
    }

    private static void DrawsRingAndBlock()
    {
        var (tool, _, context) = Setup();
        tool.OnClick(OnUnit(Viper));
        context.Color = Cyan;
        tool.OnClick(OnUnit(Tanker));
        var canvas = new RecordingCanvas();
        foreach (var mark in Marks(context)) mark.Draw(canvas);
        Expect(canvas.Rings.Count == 2 && canvas.Labels.Count == 2, $"expected two rings and two blocks, got {canvas.Rings.Count} and {canvas.Labels.Count}");
        Expect(canvas.Rings[0].Radius == MapCanvasMetrics.TrackRingRadius * 10f && canvas.Rings[0].Center == new Vector2(0, 18 * 1852f),
            $"expected the ring round the aircraft, got {canvas.Rings[0].Center} r {canvas.Rings[0].Radius}");
        Expect(canvas.Labels[0].Anchor.Equals(LabelAnchor.Track(new Vector2(0, 18 * 1852f))), "expected the block anchored on the aircraft");
        Expect(canvas.Rings[0].Color == Yellow && canvas.Rings[1].Color == Cyan && canvas.Labels[1].Color == Cyan, "expected each track in the colour it was placed in");
        var recoloured = (TrackMark)Marks(context)[0].WithColor(Cyan);
        Expect(recoloured.Text == Marks(context)[0].Text && recoloured.At.UnitId == Viper, "expected a recoloured track to keep its block");
    }

    private static void BlockInHud()
    {
        var (tool, source, _) = Setup();
        tool.OnClick(OnUnit(Viper));
        var labels = new RecordingLabels();
        tool.OnFrame(labels);
        Expect(labels.Below.Count == 1 && labels.Below[0].Text.StartsWith("FA-26 Viper 1-1 Baanish\n", StringComparison.Ordinal) &&
            labels.Below[0].Position == new Vector3(0, 0, 18 * 1852f), "expected the block under the aircraft in the 3D view");
        source.ShowInHud = false;
        labels = new RecordingLabels();
        tool.OnFrame(labels);
        Expect(labels.Below.Count == 0, "expected no 3D block with the setting off");
    }

    private static void HudBlockBesideFormation()
    {
        var (tool, source, context) = Setup();
        tool.OnClick(OnUnit(Viper));
        source.FormationUnitId = Viper;
        var labels = new RecordingLabels();
        tool.OnFrame(labels);
        ExpectText(labels.Below[0].Text, "Viper 1-1 Baanish\n420kt 270°\nZ3");
        Expect(context.Shapes.Shapes.OfType<TrackMark>().Single().Text.StartsWith("FA-26 Viper 1-1 Baanish\n12.4k ft", StringComparison.Ordinal),
            "expected the map block whole");
        source.FormationUnitId = Tanker;
        labels = new RecordingLabels();
        tool.OnFrame(labels);
        Expect(labels.Below[0].Text.StartsWith("FA-26 Viper 1-1 Baanish\n", StringComparison.Ordinal), "expected the block whole with formation info on another aircraft");
    }

    private static void ReceivedTrackUsesOwnGame()
    {
        var (tool, source, _) = Setup();
        var received = new TrackMark(new MapPoint(Vector2.Zero, Viper), Cyan);
        var labels = new RecordingLabels();
        tool.FollowReceived(received, labels);
        Expect(received.Text.StartsWith("FA-26 Viper 1-1 Baanish\n12.4k ft", StringComparison.Ordinal) && labels.Below.Count == 1,
            $"expected a teammate's track to get its block from this game, got {received.Text}");
        source.Aircraft.Remove(Viper);
        tool.FollowReceived(received, labels);
        var canvas = new RecordingCanvas();
        received.Draw(canvas);
        Expect(received.Text.Length == 0 && canvas.Rings.Count == 0 && canvas.Labels.Count == 0, "expected an unreadable aircraft's track hidden");
        Expect(new TrackMark(new MapPoint(Vector2.Zero, Tanker), Cyan) is var fresh && Draws(fresh) == 0, "expected nothing drawn before the first block");
    }

    private static void RefreshesWhileHiddenInWorld()
    {
        var (tool, source, context) = Setup();
        tool.OnClick(OnUnit(Viper));
        var received = new TrackMark(new MapPoint(Vector2.Zero, Tanker), Cyan);
        source.Climb(Viper, 300f);
        source.Time = 11f;
        tool.OnFrame(null);
        tool.FollowReceived(received, null);
        Expect(Marks(context)[0].Text.Contains("13.4k ft ^", StringComparison.Ordinal), $"expected the block refreshed, got {Marks(context)[0].Text}");
        Expect(received.Text.Length > 0, "expected a teammate's track to get its block");
    }

    private static void SharedTrackCarriesIdOnly()
    {
        var (tool, _, context) = Setup();
        tool.OnClick(OnUnit(Viper));
        var mark = Marks(context)[0];
        mark.Id = 1;
        mark.Channel = "a";
        var packet = new DrawingPacket(DrawingPacketKind.Snapshot, new SharedMissionEpoch(1, 2, 3), Guid.NewGuid(), Guid.NewGuid(), 1,
            Array.Empty<string>(), new MapShape[] { mark });
        Expect(DrawingProtocol.TryEncode(packet, out var bytes), "expected a track to encode");
        Expect(DrawingProtocol.TryDecode(bytes, out var copy) && copy != null, "expected a track to decode");
        var shared = (TrackMark)copy!.Shapes[0];
        Expect(shared.At.UnitId == Viper && shared.At.Position == Vector2.Zero && shared.Text.Length == 0 && shared.Color == Yellow,
            "expected only the aircraft's id and the colour on the wire");
        Expect(SharedShapeVisibility.CanShare(shared) && SharedShapeVisibility.HasKnownAnchors(shared, id => id == Viper) &&
            !SharedShapeVisibility.HasKnownAnchors(shared, _ => false), "expected a track shown only on an aircraft the recipient knows");
        var loose = new TrackMark(new MapPoint(new Vector2(5, 5)), Yellow) { Id = 2, Channel = "a" };
        var bad = new DrawingPacket(DrawingPacketKind.Snapshot, new SharedMissionEpoch(1, 2, 3), Guid.NewGuid(), Guid.NewGuid(), 1,
            Array.Empty<string>(), new MapShape[] { loose });
        Expect(!DrawingProtocol.TryEncode(bad, out _), "expected a track off any aircraft refused");
    }

    private static void OneBlockPerAircraft()
    {
        var (tool, _, context) = Setup();
        var labels = new RecordingLabels();
        var first = new TrackMark(new MapPoint(Vector2.Zero, Viper), Cyan);
        var second = new TrackMark(new MapPoint(Vector2.Zero, Viper), Cyan);
        tool.OnFrame(labels);
        tool.FollowReceived(first, labels);
        tool.FollowReceived(second, labels);
        Expect(first.Text.Length > 0 && second.Text.Length == 0, "expected the first teammate's track alone to show");
        tool.OnClick(OnUnit(Viper));
        tool.OnFrame(labels);
        tool.FollowReceived(first, labels);
        Expect(Marks(context)[0].Text.Length > 0 && first.Text.Length == 0, "expected your own track to win over a teammate's");
        tool.OnClick(OnUnit(Viper));
        tool.OnFrame(labels);
        tool.FollowReceived(first, labels);
        Expect(first.Text.Length > 0, "expected the teammate's track back once yours is dropped");
    }

    private static void HiddenTrackLeavesMap()
    {
        var (tool, source, context) = Setup();
        context.Shapes.DrawingChannel = "alpha";
        tool.OnClick(OnUnit(Viper));
        var own = Marks(context)[0];
        var teammate = new TrackMark(new MapPoint(Vector2.Zero, Viper), Cyan) { Channel = "alpha" };
        var automatic = new TrackMark(new MapPoint(Vector2.Zero, Viper), Cyan) { Channel = "bravo", IsAutomatic = true };
        context.Shapes.DrawingChannel = "bravo";

        (int Own, int All) Frame()
        {
            var labels = new RecordingLabels();
            tool.OnFrame(labels);
            var own3D = labels.Below.Count;
            tool.FollowReceived(teammate, labels);
            tool.FollowReceived(automatic, labels);
            return (own3D, labels.Below.Count);
        }

        Frame();
        Expect(own.Text.Length > 0 && automatic.Text.Length == 0, "expected your own dimmed track to keep the block");

        source.OtherChannelsOpacity = 0f;
        var world = Frame();
        Expect(automatic.Text.Length > 0 && teammate.Text.Length == 0, "expected the automatic track alone to take the map from the hidden ones");
        Expect(world == (1, 1), "expected your own track's block alone in the 3D view");

        source.TargetedRunway = new RunwayEnd("SNDRFT 18", Vector2.Zero, offNorm: true);
        source.Time += 1f;
        Frame();
        Expect(own.OffNorm && automatic.Text.Length == 0, "expected your own off-norm track, which never dims, to keep the block");

        source.TargetedRunway = null;
        source.Time += 1f;
        Frame();
        tool.OnClick(OnUnit(Viper));
        world = Frame();
        Expect(teammate.Text.Length > 0 && automatic.Text.Length > 0 && world == (0, 1),
            "expected a teammate's hidden track to leave the map to the automatic one too");
    }

    private static void BlockChangeRedraws()
    {
        var (tool, source, _) = Setup();
        var labels = new RecordingLabels();
        var received = new TrackMark(new MapPoint(Vector2.Zero, Viper), Cyan);
        tool.OnFrame(labels);
        tool.FollowReceived(received, labels);
        var shown = received.Revision;
        Expect(shown != 0, "expected the first block to mark the track for a redraw");
        source.Time += 1f;
        tool.OnFrame(labels);
        tool.FollowReceived(received, labels);
        Expect(received.Revision == shown, "expected a parked aircraft's unchanged block to leave the drawing alone");
        source.Aircraft.Remove(Viper);
        tool.OnFrame(labels);
        tool.FollowReceived(received, labels);
        Expect(received.Revision != shown, "expected a hidden block to mark the track for a redraw");
    }

    private static void StaleFixStillShows()
    {
        var (tool, _, context) = Setup();
        tool.OnClick(OnUnit(Viper));
        context.Live = false;
        var labels = new RecordingLabels();
        tool.OnFrame(labels);
        var canvas = new RecordingCanvas { Live = false };
        Marks(context)[0].Draw(canvas);
        Expect(canvas.Rings.Count == 1 && canvas.Labels.Count == 1 && labels.Below.Count == 1,
            "expected the ring and block on the map and in the 3D view while the fix holds");
    }

    private static void StaleFixMeasuresFromShown()
    {
        var (tool, source, context) = Setup();
        tool.OnClick(OnUnit(Viper));
        context.Live = false;
        source.Aircraft[Viper] = Reading("FA-26", "Viper 1-1", "Baanish", new Vector2(0, 30 * 1852f), 3780f, 420 * Knot, 270f);
        source.Time += 1f;
        tool.OnFrame(new RecordingLabels());
        var text = Marks(context)[0].Text;
        Expect(text.EndsWith("\nZ3", StringComparison.Ordinal), $"expected the square where the map shows the aircraft, got {text}");
    }

    private static void PrivateTracks()
    {
        var (tool, source, context) = Setup();
        context.Shapes.DrawingPrivate = true;
        tool.OnClick(OnUnit(Viper));
        Expect(context.Shapes.Shapes.Single().IsPrivate, "a private track was placed");
        tool.OnClick(OnUnit(Viper));
        tool.OnClick(OnUnit(Tanker));
        source.Aircraft.Clear();
        tool.OnFrame(null);
        Expect(context.Shapes.Shapes.Count == 0 && source.Lines.Count == 0, "private tracks left no log");
    }

    private static void TrackEventsLogged()
    {
        var (tool, source, _) = Setup();
        var labels = new RecordingLabels();
        tool.OnClick(OnUnit(Viper));
        tool.OnClick(OnUnit(Viper));
        tool.OnClick(OnUnit(Tanker));
        var received = new TrackMark(new MapPoint(Vector2.Zero, Viper), Cyan) { Channel = "a" };
        tool.OnFrame(labels);
        tool.FollowReceived(received, labels);
        tool.OnFrame(labels);
        tool.FollowReceived(received, labels);
        source.Aircraft.Clear();
        tool.OnFrame(labels);
        tool.FollowReceived(received, labels);
        Expect(source.Lines.Count == 6, $"expected one line per event, got {string.Join(" / ", source.Lines)}");
        Expect(source.Lines[0].StartsWith("Track placed on unit 11", StringComparison.Ordinal) &&
            source.Lines[1].StartsWith("Track dropped on unit 11", StringComparison.Ordinal) &&
            source.Lines[3].StartsWith("Teammate's track on unit 11 shown on channel 'a'", StringComparison.Ordinal) &&
            source.Lines[4].StartsWith("Track on unit 12 lost", StringComparison.Ordinal) &&
            source.Lines[5].StartsWith("Teammate's track on unit 11 hidden", StringComparison.Ordinal), $"got {string.Join(" / ", source.Lines)}");
    }

    private static int Draws(TrackMark mark)
    {
        var canvas = new RecordingCanvas();
        mark.Draw(canvas);
        return canvas.Rings.Count + canvas.Labels.Count;
    }

    private static List<TrackMark> Marks(FakeContext context) => context.Shapes.Shapes.OfType<TrackMark>().ToList();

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

    private static AircraftReading Reading(string type, string? callsign, string? name, Vector2 at, float altitude, float speed, float heading) =>
        new(type, callsign, name, new Vector3(at.X, altitude, at.Y), speed, heading);

    /// <summary>A click on an aircraft's icon, where the fake source puts it.</summary>
    private static MapPointer OnUnit(uint unitId)
    {
        var at = unitId == Viper ? new Vector2(0, 18 * 1852f) : unitId == Tanker ? new Vector2(20000, 0) : Vector2.Zero;
        return new MapPointer(at, new MapPoint(at, unitId));
    }

    private static (TrackTool Tool, FakeSource Source, FakeContext Context) Setup()
    {
        var source = new FakeSource();
        source.Aircraft[Viper] = Reading("FA-26", "Viper 1-1", "Baanish", new Vector2(0, 18 * 1852f), 3780f, 420 * Knot, 270f);
        source.Aircraft[Tanker] = Reading("KC-81", null, null, new Vector2(20000, 0), 6000f, 280 * Knot, 90f);
        var context = new FakeContext();
        return (new TrackTool(context, source), source, context);
    }

    private sealed class FakeSource : ITrackSource
    {
        public Dictionary<uint, AircraftReading> Aircraft { get; } = new();
        public float Time { get; set; } = 10f;
        public int MaxTracks { get; set; } = 10;
        public bool ShowInHud { get; set; } = true;
        public float OtherChannelsOpacity { get; set; } = 0.5f;
        public uint FormationUnitId { get; set; }

        public List<string> Lines { get; } = new();

        /// <summary>How many times the block's telemetry was read.</summary>
        public int Reads { get; private set; }

        public bool CanTrack(uint unitId) => Aircraft.ContainsKey(unitId);

        public bool TryRead(uint unitId, out AircraftReading reading)
        {
            Reads++;
            return Aircraft.TryGetValue(unitId, out reading);
        }

        /// <summary>A stand-in for the game's grid: one square per 10 km north.</summary>
        public string? GridSquare(Vector3 position) => $"Z{(int)MathF.Floor(position.Z / 10000f)}";

        public RunwayEnd? TargetedRunway { get; set; }

        public RunwayEnd? BlockRunway(uint unitId) => TargetedRunway;

        public Dictionary<uint, Emergency> Emergencies { get; } = new();

        public Emergency BlockEmergency(uint unitId) => Emergencies.TryGetValue(unitId, out var emergency) ? emergency : Emergency.None;

        public void Log(string message) => Lines.Add(message);

        /// <summary>Moves the aircraft up by <paramref name="meters"/>.</summary>
        public void Climb(uint unitId, float meters)
        {
            var old = Aircraft[unitId];
            Aircraft[unitId] = new AircraftReading(old.TypeName, old.Callsign, old.Name, old.Position + new Vector3(0, meters, 0), old.Speed, old.Heading);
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

        /// <summary>Whether anchored points resolve on a live sighting; off, they resolve at their last known position.</summary>
        public bool Live { get; set; } = true;

        public bool TryResolve(MapPoint point, out Vector2 position)
        {
            position = point.Position;
            return Live;
        }

        public bool TryResolveWorld(MapPoint point, out Vector3 position)
        {
            position = new Vector3(point.Position.X, 0f, point.Position.Y);
            return Live;
        }

        public float GroundElevation(Vector2 position) => 0f;

        public bool IsUnitGone(uint unitId) => false;
    }

    private sealed class RecordingCanvas : IMapCanvas
    {
        public List<(Vector2 Center, float Radius, ShapeColor Color)> Rings { get; } = new();
        public List<(LabelAnchor Anchor, string Text, ShapeColor Color, LineAccent? Accent)> Labels { get; } = new();
        public List<GlideScale?> Glides { get; } = new();
        public DistanceUnit Units => DistanceUnit.NauticalMiles;
        public float MetersPerIconUnit => 10f;
        public float TextSize => 10f;
        public MapPoint? OwnAircraft => null;
        public bool Live { get; set; } = true;

        public bool TryResolve(MapPoint point, out Vector2 position)
        {
            position = point.Position;
            return Live;
        }

        public bool TryResolveWorld(MapPoint point, out Vector3 position)
        {
            position = new Vector3(point.Position.X, 0f, point.Position.Y);
            return Live;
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

        public void Label(LabelAnchor anchor, string text, ShapeColor color, GlideScale? glide = null, LineAccent? accent = null, float textScale = 1f)
        {
            Labels.Add((anchor, text, color, accent));
            Glides.Add(glide);
        }
    }

    private sealed class RecordingLabels : IWorldLabels
    {
        public List<(Vector3 Position, string Text, LineAccent? Accent)> Below { get; } = new();

        public void Add(Vector3 position, string text, ShapeColor color)
        {
        }

        public void AddBelow(Vector3 position, string text, ShapeColor color, LineAccent? accent = null) => Below.Add((position, text, accent));

        public bool TryRing(Vector3 center, float radius, ShapeColor color, object owner) => false;
    }
}
