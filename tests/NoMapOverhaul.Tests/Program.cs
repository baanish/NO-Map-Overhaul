using System.Numerics;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.Runways;

namespace NoMapOverhaul.Tests;

/// <summary>
/// Runway 09/27: Start at the west end, End at the east end, 2 km long. Landing at Start is "09" (not reversed).
/// Positions are meters, X east and Y north.
/// </summary>
internal static class Program
{
    private const float Range = 5000f;
    private static readonly RunwayLine EastWest = new(new Vector2(0, 0), new Vector2(2000, 0));
    private static readonly RunwayLine NorthSouth = new(new Vector2(1000, -1000), new Vector2(1000, 1000));

    private static int Main()
    {
        var tests = new List<(string Name, Action Test)>
        {
            ("landing estimates number arrivals and nothing else", LandingTests.ArrivalsAreNumberedAndOthersAreNot),
            ("landing places hold without an overtake", LandingTests.PlacesHoldWithoutAnOvertake),
            ("landing places follow arrival, not distance", LandingTests.PlacesFollowArrivalNotDistance),
            ("a pilot's pick decides the landing end", LandingTests.APickDecidesTheEnd),
            ("a landing number shows only on its own end", LandingTests.ANumberBelongsToItsEnd),
            ("landing estimates start over", LandingTests.EstimatesStartOver),
            ("landing times allow for slowing down", LandingTests.ArrivalAllowsForSlowingDown),
            ("landing queue patterns are numbered and the hold isn't", LandingTests.QueuedPatternsAreNumbered),
            ("recorded AI landings are numbered", LandingTests.RecordedLandingsAreNumbered),
            ("out of range selects nothing", OutOfRangeSelectsNothing),
            ("the closer end shows", CloserEndShows),
            ("side-on on a base leg shows the approach end", SideOnBaseLegShowsApproachEnd),
            ("the nearest runway wins", NearestRunwayWins),
            ("over the runway shows the closer end", OverTheRunwayShowsCloserEnd),
            ("callout without airbase", CalloutWithoutAirbase),
            ("painted number overrides the heading number", PaintedNumberOverridesHeading),
            ("parallel runways get side letters", ParallelRunwaysGetSideLetters),
            ("callout uses the squadron table", CalloutUsesTable),
            ("unknown airbase is abbreviated", UnknownAirbaseAbbreviated),
            ("runway line names the airbase without its kind", ReferenceNameDropsKind),
        };
        tests.AddRange(ApproachLineTests.All);
        tests.AddRange(ReliefTests.All);
        tests.AddRange(AtcTrackLimitTests.All);
        tests.AddRange(LandingQueueTests.All);
        tests.AddRange(MapToolTests.All);
        tests.AddRange(ChannelTests.All);
        tests.AddRange(ChannelDirectoryTests.All);
        tests.AddRange(PrivateNotesTests.All);
        tests.AddRange(ChannelKeyModifiersTests.All);
        tests.AddRange(DrawingProtocolTests.All);
        tests.AddRange(DrawingPeerTests.All);
        tests.AddRange(SessionNonceTests.All);
        tests.AddRange(DisplayNameTests.All);
        tests.AddRange(DrawingPeerStateTests.All);
        tests.AddRange(DrawingPeerQuarantineTests.All);
        tests.AddRange(DrawingDiscoveryTests.All);
        tests.AddRange(DrawingReceiveBudgetTests.All);
        tests.AddRange(DrawingNetworkScheduleTests.All);
        tests.AddRange(DrawingSnapshotBudgetTests.All);
        tests.AddRange(DrawingNetworkLogTests.All);
        tests.AddRange(SteamConnectionOwnershipTests.All);
        tests.AddRange(ReceivedDrawingsTests.All);
        tests.AddRange(WaypointTests.All);
        tests.AddRange(TrackToolTests.All);
        tests.AddRange(GlidePathTests.All);
        tests.AddRange(PatternSlopeTests.All);
        tests.AddRange(EmergencyStatusTests.All);
        tests.AddRange(OwnAircraftEmergencyTests.All);
        tests.AddRange(LineAccentTests.All);
        tests.AddRange(RenamerAliasesTests.All);
        tests.AddRange(PenTextTests.All);
        tests.AddRange(CollaborativeEraseTests.All);
        tests.AddRange(DrawingAuthorTests.All);
        tests.AddRange(PlayerRosterTests.All);
        tests.AddRange(MeasureToolTests.All);
        tests.AddRange(RacetrackToolTests.All);
        tests.AddRange(LabelLayoutTests.All);
        tests.AddRange(PilotLayoutTests.All);
        tests.AddRange(NoteRunsTests.All);
        tests.AddRange(MenuLayoutTests.All);
        tests.AddRange(MenuPlanTests.All);
        tests.AddRange(ToolboxLayoutTests.All);
        tests.AddRange(ArrivalTests.All);
        tests.AddRange(ColorWheelTests.All);
        tests.AddRange(CustomColorsTests.All);
        tests.AddRange(ChannelColorsTests.All);
        tests.AddRange(FrameStatsTests.All);
        tests.AddRange(PerfLogLinesTests.All);
        tests.AddRange(PerfTestTests.All);
        tests.AddRange(RingProjectionTests.All);
        tests.AddRange(RingMeshTests.All);
        tests.AddRange(StrokeReuseTests.All);
        tests.AddRange(KnownPositionsTests.All);
        tests.AddRange(FormationReadoutTests.All);
        tests.AddRange(MissileFlightTests.All);
        tests.AddRange(MissileCharacterizationTests.All);
        tests.AddRange(WeaponReadoutTests.All);
        tests.AddRange(SupplyPickerTests.All);
        tests.AddRange(FormationRangeTests.All);
        tests.AddRange(WindReadoutTests.All);
        tests.AddRange(SettingsMigrationTests.All);
        tests.AddRange(LookUpgradeTests.All);

        var failed = 0;
        foreach (var (name, test) in tests)
        {
            try
            {
                test();
                Console.WriteLine($"PASS {name}");
            }
            catch (Exception exception)
            {
                failed++;
                Console.WriteLine($"FAIL {name}: {exception.Message}");
            }
        }

        Console.WriteLine(failed == 0 ? $"All {tests.Count} tests passed." : $"{failed} of {tests.Count} tests failed.");
        return failed == 0 ? 0 : 1;
    }

    private static ApproachChoice? Select(Vector2 position, params RunwayLine[] runways) =>
        ApproachSelector.Select(runways.Length == 0 ? new[] { EastWest } : runways, position, Range);

    private static void OutOfRangeSelectsNothing() =>
        Expect(Select(new Vector2(-6000, 0)) is null, "expected nothing beyond 5 km of the runway");

    private static void CloserEndShows()
    {
        ExpectEnd(Select(new Vector2(-4000, 0)), reverse: false);
        ExpectEnd(Select(new Vector2(6000, 0)), reverse: true);
    }

    /// <summary>The line's main use: judging the turn onto final while flying 90 degrees to the runway.</summary>
    private static void SideOnBaseLegShowsApproachEnd() =>
        ExpectEnd(Select(new Vector2(-1500, 1200)), reverse: false);

    private static void NearestRunwayWins()
    {
        var north = new RunwayLine(new Vector2(0, 400), new Vector2(2000, 400));
        Expect(Select(new Vector2(-3000, 50), EastWest, north) is { RunwayIndex: 0 }, "expected the south runway");
        Expect(Select(new Vector2(-2500, 380), EastWest, north) is { RunwayIndex: 1, Reverse: false }, "expected the north runway");
        Expect(Select(new Vector2(1050, -3000), EastWest, NorthSouth) is { RunwayIndex: 1, Reverse: false }, "expected the crossing runway");
    }

    private static void OverTheRunwayShowsCloserEnd()
    {
        ExpectEnd(Select(new Vector2(500, 0)), reverse: false);
        ExpectEnd(Select(new Vector2(1500, 0)), reverse: true);
    }

    private static void CalloutWithoutAirbase() =>
        ExpectText(RunwayNames.Callout("27", null), "RWY 27");

    private static void PaintedNumberOverridesHeading()
    {
        ExpectText(RunwayNames.Painted("Feldspar International Airport", "33"), "34");
        ExpectText(RunwayNames.Painted("Feldspar International Airport", "15"), "16");
        ExpectText(RunwayNames.Painted("Feldspar International Airport", "06"), "06");
        ExpectText(RunwayNames.Painted("Harmony Sands Airstrip", "13"), "14");
        ExpectText(RunwayNames.Painted("Harmony Sands Airstrip", "31"), "32");
        ExpectText(RunwayNames.Painted("Maris Airport", "33"), "33");
        ExpectText(RunwayNames.Painted(null, "33"), "33");
    }

    /// <summary>Feldspar International on Ignus and Harmony Sands, as <c>tools/dump_runways.py</c> prints them.</summary>
    private static void ParallelRunwaysGetSideLetters()
    {
        var feldspar = new[]
        {
            new RunwayLine(new Vector2(610, 3550), new Vector2(2868, 4853)),
            new RunwayLine(new Vector2(2168, 2801), new Vector2(1088, 4674)),
            new RunwayLine(new Vector2(782, 3218), new Vector2(3590, 4837)),
        };
        ExpectText(RunwayNames.ParallelSide(feldspar, 0), "L");
        ExpectText(RunwayNames.ParallelSide(feldspar, 1), "");
        ExpectText(RunwayNames.ParallelSide(feldspar, 2), "R");
        ExpectText(RunwayNames.Mirrored(RunwayNames.ParallelSide(feldspar, 0)), "R");
        ExpectText(RunwayNames.Mirrored(RunwayNames.ParallelSide(feldspar, 2)), "L");

        var harmonySands = new[]
        {
            new RunwayLine(new Vector2(-77368, 34220), new Vector2(-75105, 31958)),
            new RunwayLine(new Vector2(-75473, 33852), new Vector2(-74181, 32559)),
            new RunwayLine(new Vector2(-75333, 33712), new Vector2(-74181, 32559)), // takeoff-only, on top of [1]
        };
        ExpectText(RunwayNames.ParallelSide(harmonySands, 0), "R");
        ExpectText(RunwayNames.ParallelSide(harmonySands, 1), "L");
        ExpectText(RunwayNames.ParallelSide(harmonySands, 2), "L");

        var three = new[] { EastWest, new RunwayLine(new Vector2(0, 400), new Vector2(2000, 400)), new RunwayLine(new Vector2(0, 800), new Vector2(2000, 800)) };
        ExpectText(RunwayNames.ParallelSide(three, 0), "R");
        ExpectText(RunwayNames.ParallelSide(three, 1), "C");
        ExpectText(RunwayNames.ParallelSide(three, 2), "L");
        ExpectText(RunwayNames.ParallelSide(new[] { EastWest, NorthSouth }, 0), "");

        // A mission can list an airbase's runways in any order; the letters mustn't change with it.
        ExpectText(RunwayNames.ParallelSide(new[] { harmonySands[2], harmonySands[0], harmonySands[1] }, 1), "R");
        var main = EastWest;
        var north = new RunwayLine(new Vector2(0, 60), new Vector2(2000, 60));
        var south = new RunwayLine(new Vector2(0, -60), new Vector2(2000, -60));
        ExpectText(RunwayNames.ParallelSide(new[] { north, south, main }, 2), "");
        ExpectText(RunwayNames.ParallelSide(new[] { main, north, south }, 0), "");
    }

    private static void CalloutUsesTable()
    {
        ExpectText(RunwayNames.Callout("27", "North Boscali Airbase"), "NBSCLI RWY 27");
        ExpectText(RunwayNames.AbbreviateAirbase("Ashwood Auxiliary Airstrip"), "ASHWD AUX");
    }

    private static void UnknownAirbaseAbbreviated()
    {
        ExpectText(RunwayNames.AbbreviateAirbase("Dustbowl Highway Strip"), "DSTBWL HWY STRP");
        ExpectText(RunwayNames.AbbreviateAirbase("Opal Airport"), "OPL");
        ExpectText(RunwayNames.AbbreviateAirbase("Maris Heliport"), "MRS HELI");
    }

    private static void ReferenceNameDropsKind()
    {
        ExpectText(RunwayNames.ReferenceName("06L", "Feldspar International Airport"), "FLDSPR 06L");
        ExpectText(RunwayNames.ReferenceName("32", "Agrapol Airbase"), "AGRPL 32");
        ExpectText(RunwayNames.ReferenceName("27", "Ashwood Airbase"), "ASHWD 27");
        ExpectText(RunwayNames.ReferenceName("27", "Ashwood Auxiliary Airstrip"), "ASHWD AUX 27");
        ExpectText(RunwayNames.ReferenceName("14", "Harmony Sands Airstrip"), "HMNY SNDS 14");
        ExpectText(RunwayNames.ReferenceName("16", "Dustbowl Highway Strip"), "DSTBWL 16");
        ExpectText(RunwayNames.ReferenceName("09", "Opal Airport"), "OPL 09");
        ExpectText(RunwayNames.ReferenceName("27", null), "RWY 27");
        ExpectText(RunwayNames.ShortAirbase("Hyperion"), "HYPRN");
        ExpectText(RunwayNames.Callout("06L", "Feldspar International Airport"), "FLDSPR INT RWY 06L");
    }

    private static void ExpectEnd(ApproachChoice? choice, bool reverse) =>
        Expect(choice is { } c && c.Reverse == reverse, $"expected {(reverse ? "27" : "09")}, got {Describe(choice)}");

    internal static void ExpectText(string actual, string expected) =>
        Expect(actual == expected, $"expected '{expected}', got '{actual}'");

    private static string Describe(ApproachChoice? choice) =>
        choice is { } c ? $"runway {c.RunwayIndex} reverse={c.Reverse}" : "none";

    /// <summary>Whether the tool asked for its overlay to be redrawn since the last call, cleared as the map layer does.</summary>
    internal static bool TakeOverlayInvalid(MapTool tool)
    {
        var invalid = tool.OverlayInvalid;
        tool.OverlayInvalid = false;
        return invalid;
    }

    internal static void Expect(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
