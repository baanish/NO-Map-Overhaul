using System.Numerics;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.MapTools.Runway;
using NoMapOverhaul.MapTools.Track;
using NoMapOverhaul.Runways;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>
/// The approach line's choice of runway end with a target and one-way runways, its dashes and distance marks in each
/// unit, the traffic pattern's corners and side, the way into the pattern, and the Runway tool that targets an end. Runway 09/27 runs 2 km east from the origin, as in <see cref="Program"/>.
/// </summary>
internal static class ApproachLineTests
{
    private const float Range = 5000f;
    private static readonly RunwayLine EastWest = new(new Vector2(0, 0), new Vector2(2000, 0));
    private static readonly RunwayLine OneWay = new(new Vector2(0, 0), new Vector2(2000, 0), reversable: false);
    private static readonly RunwayLine North = new(new Vector2(0, 3000), new Vector2(2000, 3000));

    public static readonly (string Name, Action Test)[] All =
    {
        ("a one-way runway shows its landing end from either side", OneWayRunwayShowsLandingEnd),
        ("a targeted end shows at any range and with no aircraft flying", TargetedEndShowsAtAnyRange),
        ("a targeted end wins over a nearer runway", TargetedEndWinsOverNearerRunway),
        ("a runway snaps between road vertices in either direction, never across a bend", SnapRoad),
        ("a marked runway reads signed grade in the direction drawn", RunwayGrade),
        ("Place and Move return to picking and keep the drawing's identity and channel", MarkRunway),
        ("with no aircraft flying and no target there's no line", NoAircraftNoTargetNoLine),
        ("marks fall on every whole kilometre", MarksEveryKilometre),
        ("marks fall on every whole nautical mile and statute mile", MarksEveryMile),
        ("a mark at the line's end when its length is whole units", MarkAtWholeLength),
        ("the first mark names the unit", FirstMarkNamesUnit),
        ("dashes repeat every half unit and the last is cut at the end", DashesEveryHalfUnit),
        ("every mark sits where a dash starts", MarksStartDashes),
        ("marks and then numbers hide as the map zooms out", MarksHideZoomedOut),
        ("clicking near a runway end targets it and clicking again clears it", ClickTargetsAndClears),
        ("in ATC mode a click puts the end in use, and clicking it again or a right click clears it", AtcClickSetsRunwayInUse),
        ("unchanged runway choices reuse the shared record", UnchangedRunwayChoicesReuseRecord),
        ("each airbase in ATC mode gets its own colour, the same one every refresh", AtcAirbaseColorsDiffer),
        ("ATC tracks an aircraft inside 10 nm of an airbase, by the nearest one, and drops it outside", AtcTrackRadius),
        ("ATC counts a pilot as tracked by any track on its map, its own, a teammate's or an automatic one", AtcTrackedPilots),
        ("a pick is off the norm only when another end is in use at its airbase, and the off-norm colour is no airbase's", AtcOffNorm),
        ("a pilot's map turns the runway in use red for another end, or green for a red-like drawing colour", InUseContrastColor),
        ("clicking a one-way runway targets its landing end", ClickOneWayTargetsLandingEnd),
        ("a click away from every runway keeps the target", ClickAwayKeepsTarget),
        ("clicking another end moves the target", ClickAnotherEndMovesTarget),
        ("Clear and a new mission drop the target", ClearAndNewMissionDropTarget),
        ("the hover mark follows the end under the cursor", HoverFollowsCursor),
        ("the hover mark goes when the cursor leaves the map or the tool is switched off", HoverGoesOffMap),
        ("Flip moves the targeted end's pattern to the other side and back", FlipMovesPatternSide),
        ("on a carrier deck Orbit shows the orbit and Circuit drops it, held until a new target or Clear", OrbitButtonOnDecks),
        ("Slot names the pilot's place in line and steps 1 to 4 and round, held until a new target or Clear, on land and decks", SlotButtonCycles),
        ("a right click on the targeted end clears it, and anywhere else leaves it", RightClickClearsTarget),
        ("a targeted end's HUD callout adds the distance to its threshold in each unit, rebuilt only when it shows differently", CalloutAddsDistance),
        ("a targeted end draws its circuit, or on a deck with Orbit on the orbit instead, and the slot moves only the circuit", PictureFollowsOrbit),
        ("a left-hand pattern's corners to 09", LeftPatternTo09),
        ("a right-hand pattern mirrors it across the centre line", RightPatternTo09),
        ("the pattern to 27 turns the other way round", LeftPatternTo27),
        ("base turns with the threshold 45 degrees behind, so final is as long as downwind is wide", BaseTurnsAt45Degrees),
        ("each later slot turns base 10 s further out: 1800 m at 350 kt, and 617 m at 120 kt on a carrier's hover circuit", SlotStepPolicy),
        ("slots 2 to 4 move the base and final turns out a step each, both sides and both ways", SlotsMoveBaseTurnOut),
        ("on a carrier slots 2 to 4 step the aeroplane circuit's base turn 1800 m and the hover circuit's 617 m, final lengthened to match", SlotsOnCarrierCircuits),
        ("a later slot's straight-in lines up at its base turn and its long final draws no way in", GuidanceWithLaterSlot),
        ("on land a pattern starts on the left; on a carrier, left for an aeroplane and right for an aircraft that can hover", PatternSideOnLandAndDecks),
        ("parallel runways' patterns start on the sides away from each other", ParallelPatternsTurnApart),
        ("in front of the runway the way in is a straight-in lined up 3 nm out", GuidanceStraightIn),
        ("abeam on the pattern side the way in is a 45 degree entry to midfield downwind", GuidanceDownwind45),
        ("on the other side or behind it the way in crosses midfield onto downwind", GuidanceMidfieldCrosswind),
        ("inside the circuit or on final there's no way in drawn", GuidanceNoneInCircuit),
        ("from the far side the midfield crossing stays drawn until the aircraft reaches downwind, upwind leg included", GuidanceCrossesUntilDownwind),
        ("on final inside the line-up point with a narrow pattern there's no way in drawn", GuidanceNoneOnFinalNarrowPattern),
        ("a waypoint the aircraft is already past, flying the entry, is skipped", GuidanceSkipsPassedWaypoint),
        ("the way in names the heading of the leg it joins", GuidanceOnwardHeading),
        ("away from a carrier an aeroplane's way in joins its orbit going counter-clockwise", GuidanceJoinsCarrierOrbit),
        ("with the orbit off, the way in to a carrier follows a runway's rules", GuidanceToDeckWithoutOrbit),
        ("away from a carrier the way in for an aircraft that can hover joins its 1 nm orbit going clockwise", GuidanceJoinsVtolOrbit),
        ("the turn radius is 180 kt at 45 degrees of bank", TurnRadiusPolicy),
        ("on a carrier an aircraft that can hover flies a 1 nm circuit at 120 kt with upwind 0.1 nm off the deck; everything else the setting with jet turns and upwind 0.25 nm off", CircuitSizeByAircraft),
        ("a quarter turn starts and ends a turn radius from the corner, on a circle of that radius", QuarterTurnOnCircle),
        ("a turn on a short leg tightens to fit, sharing a leg between two turns", ShortLegsTightenTurns),
        ("a rounded route starts and ends where the corners do and turns the way the corner does", RoundedRouteEnds),
        ("the pattern's turns are a jet turn, with no upwind past the far end too", PatternTurns),
        ("an aeroplane's carrier turn in leaves the orbit astern on the left and rolls out about 2 nm out", CarrierTurnIn),
        ("a carrier turn in for an aircraft that can hover leaves astern on the right and rolls out about 0.76 nm out", VtolCarrierTurnIn),
    };

    private static void OneWayRunwayShowsLandingEnd()
    {
        Expect(ApproachSelector.Select(new[] { OneWay }, new Vector2(6000, 0), Range) is { Reverse: false }, "expected 09 from the east of a one-way runway");
        Expect(ApproachSelector.Select(new[] { OneWay }, new Vector2(1500, 0), Range) is { Reverse: false }, "expected 09 over its far half");
        Expect(ApproachSelector.Select(new[] { OneWay }, new Vector2(-4000, 0), Range) is { Reverse: false }, "expected 09 from the west");
    }

    private static void TargetedEndShowsAtAnyRange()
    {
        var targeted = new ApproachChoice(0, true);
        Expect(ApproachSelector.Select(new[] { EastWest }, new Vector2(80000, 0), Range, targeted) is { RunwayIndex: 0, Reverse: true }, "expected the target 80 km out");
        Expect(ApproachSelector.Select(new[] { EastWest }, null, Range, targeted) is { RunwayIndex: 0, Reverse: true }, "expected the target with no aircraft");
    }

    private static void TargetedEndWinsOverNearerRunway() =>
        Expect(ApproachSelector.Select(new[] { EastWest, North }, new Vector2(-500, 3000), Range, new ApproachChoice(0, false)) is { RunwayIndex: 0, Reverse: false },
            "expected the targeted south runway over the north one underneath");

    private static void NoAircraftNoTargetNoLine() =>
        Expect(ApproachSelector.Select(new[] { EastWest }, null, Range) is null, "expected no line");

    private static void MarksEveryKilometre()
    {
        Expect(ApproachLineLayout.MarkCount(5000f, DistanceUnit.Kilometres, 1f) == 5, "expected 5 marks on a 5 km line");
        ExpectNear(ApproachLineLayout.MarkMeters(1, DistanceUnit.Kilometres), 1000f);
        ExpectNear(ApproachLineLayout.MarkMeters(5, DistanceUnit.Kilometres), 5000f);
    }

    private static void MarksEveryMile()
    {
        Expect(ApproachLineLayout.MarkCount(5000f, DistanceUnit.NauticalMiles, 1f) == 2, "expected 2 marks on a 5 km line in nm");
        ExpectNear(ApproachLineLayout.MarkMeters(1, DistanceUnit.NauticalMiles), 1852f);
        ExpectNear(ApproachLineLayout.MarkMeters(2, DistanceUnit.NauticalMiles), 3704f);
        Expect(ApproachLineLayout.MarkCount(5000f, DistanceUnit.StatuteMiles, 1f) == 3, "expected 3 marks on a 5 km line in miles");
        ExpectNear(ApproachLineLayout.MarkMeters(3, DistanceUnit.StatuteMiles), 4828.032f);
    }

    private static void MarkAtWholeLength()
    {
        Expect(ApproachLineLayout.MarkCount(3704f, DistanceUnit.NauticalMiles, 1f) == 2, "expected a mark at the end of a 2 nm line");
        Expect(ApproachLineLayout.MarkCount(3703f, DistanceUnit.NauticalMiles, 1f) == 1, "expected no mark past the end");
        Expect(ApproachLineLayout.MarkCount(30000f, DistanceUnit.Kilometres, 1f) == ApproachLineLayout.MaxMarks, "expected 30 marks on the longest line");
    }

    private static void FirstMarkNamesUnit()
    {
        ExpectText(ApproachLineLayout.MarkNumber(1, DistanceUnit.Kilometres), "1km");
        ExpectText(ApproachLineLayout.MarkNumber(1, DistanceUnit.NauticalMiles), "1nm");
        ExpectText(ApproachLineLayout.MarkNumber(1, DistanceUnit.StatuteMiles), "1mi");
        ExpectText(ApproachLineLayout.MarkNumber(2, DistanceUnit.NauticalMiles), "2");
        ExpectText(ApproachLineLayout.MarkNumber(30, DistanceUnit.Kilometres), "30");
    }

    private static void DashesEveryHalfUnit()
    {
        Expect(ApproachLineLayout.DashCount(5000f, DistanceUnit.Kilometres) == 10, "expected 10 dashes on 5 km");
        ExpectDash(ApproachLineLayout.Dash(0, 5000f, DistanceUnit.Kilometres), 0f, 300f);
        ExpectDash(ApproachLineLayout.Dash(9, 5000f, DistanceUnit.Kilometres), 4500f, 4800f);

        Expect(ApproachLineLayout.DashCount(5000f, DistanceUnit.NauticalMiles) == 6, "expected 6 dashes on 5 km in nm");
        ExpectDash(ApproachLineLayout.Dash(0, 5000f, DistanceUnit.NauticalMiles), 0f, 555.6f);
        ExpectDash(ApproachLineLayout.Dash(5, 5000f, DistanceUnit.NauticalMiles), 4630f, 5000f);
    }

    private static void MarksStartDashes()
    {
        foreach (var unit in new[] { DistanceUnit.Kilometres, DistanceUnit.NauticalMiles, DistanceUnit.StatuteMiles })
        {
            for (var mark = 1; mark <= ApproachLineLayout.MarkCount(10000f, unit, 1f); mark++)
            {
                ExpectNear(ApproachLineLayout.Dash(mark * 2, 10000f, unit).From, ApproachLineLayout.MarkMeters(mark, unit));
            }
        }
    }

    /// <summary>A kilometre mark needs 8 icon units of screen between marks, and a number 20.</summary>
    private static void MarksHideZoomedOut()
    {
        Expect(ApproachLineLayout.MarkCount(5000f, DistanceUnit.Kilometres, 125f) == 5, "expected marks at 8 icon units apart");
        Expect(ApproachLineLayout.MarkCount(5000f, DistanceUnit.Kilometres, 126f) == 0, "expected no marks under 8 icon units apart");
        Expect(ApproachLineLayout.NumbersShown(DistanceUnit.Kilometres, 50f), "expected numbers at 20 icon units apart");
        Expect(!ApproachLineLayout.NumbersShown(DistanceUnit.Kilometres, 51f), "expected no numbers under 20 icon units apart");
        Expect(ApproachLineLayout.NumbersShown(DistanceUnit.NauticalMiles, 92f), "expected nm numbers at 92 m per icon unit");
    }

    /// <summary>The fake context has 10 m per icon unit, so a click picks a runway within 120 m of its strip.</summary>
    private static void ClickTargetsAndClears()
    {
        var (tool, target) = NewTool(EastWest);
        tool.OnClick(At(-80, 30));
        Expect(target.Targeted is { RunwayIndex: 0, Reverse: false }, $"expected 09 targeted, got {target.Targeted}");
        Expect(tool.Options.Count == 3, "expected Flip, Slot and Clear while targeted");
        tool.OnClick(At(300, 0));
        Expect(target.Targeted is null, "expected the targeted end clicked again to clear");
        Expect(tool.Options.Count == 0, "expected no buttons with nothing targeted");
    }

    private static void UnchangedRunwayChoicesReuseRecord()
    {
        var sent = RunwayInUse.ForSharing(null, 1, "ATC", "Feldspar", 0, false, default);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
        {
            var choice = RunwayInUse.ForSharing(sent, 1, "ATC", "Feldspar", 0, false, default);
            Expect(choice == sent, "expected the same runway record");
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Expect(allocated == 0, $"expected no runway allocations, got {allocated} bytes");
        var other = RunwayInUse.ForSharing(sent, 1, "ATC", "Feldspar", 0, true, default);
        Expect(other.Reverse && !sent.Reverse && other.Id == RunwayInUse.FirstShapeId - 1, "changing ends replaces only the choice at that slot");
    }

    private static void AtcClickSetsRunwayInUse()
    {
        var (tool, target) = NewTool(EastWest);
        target.Atc = true;
        tool.OnClick(At(-80, 30));
        Expect(target.InUse.Contains(new ApproachChoice(0, false)) && target.Targeted is null, "expected 09 in use and nothing targeted");
        Expect(tool.Options.Count == 0, "expected no buttons in ATC mode");
        tool.OnClick(At(-80, 30));
        Expect(target.InUse.Count == 0, "expected the end in use clicked again to clear");
        tool.OnClick(At(-80, 30));
        tool.OnRightClick(At(-80, 30));
        Expect(target.InUse.Count == 0, "expected a right click on the end in use to clear it");
    }

    private static void AtcAirbaseColorsDiffer()
    {
        var colors = new HashSet<ShapeColor>();
        for (var i = 0; i < 12; i++)
        {
            Expect(colors.Add(AtcView.AirbaseColor(i)), $"expected airbase {i} to get a colour no earlier airbase has");
        }

        Expect(AtcView.AirbaseColor(3) == AtcView.AirbaseColor(3), "expected an airbase to keep its colour");
    }

    private static void AtcTrackRadius()
    {
        var airbases = new List<System.Numerics.Vector2> { new(0, 0), new(30000, 0) };
        Expect(AtcView.NearestAirbase(new(-18000, 0), airbases) == 0, "expected 18 km out to be tracked by the first airbase");
        Expect(AtcView.NearestAirbase(new(16000, 0), airbases) == 1, "expected the nearer airbase to track an aircraft both reach");
        Expect(AtcView.NearestAirbase(new(-18600, 0), airbases) is null, "expected just past 10 nm to drop the track");
        Expect(AtcView.NearestAirbase(new(0, 0), new List<System.Numerics.Vector2>()) is null, "expected no track with no airbases");
    }

    private static void AtcTrackedPilots()
    {
        var green = ShapeColor.Palette[0];
        var tracked = new HashSet<uint>();
        AtcView.AddTrackedUnits(tracked, new MapShape[]
        {
            new TrackMark(new MapPoint(Vector2.Zero, 7), green),
            new RunwayPick(new MapPoint(Vector2.Zero, 9), "Sandrift", 0, false, 1, true, false, false, green),
        });
        AtcView.AddTrackedUnits(tracked, new MapShape[] { new TrackMark(new MapPoint(Vector2.Zero, 8), green) });
        Expect(tracked.SetEquals(new uint[] { 7, 8 }), $"expected the two tracked aircraft and not the untracked pilot, got {string.Join(",", tracked)}");
    }

    private static void AtcOffNorm()
    {
        Expect(!AtcView.IsOffNorm(null, 1, true), "expected a pick at an airbase with no runway in use to be in the norm");
        Expect(!AtcView.IsOffNorm((1, true), 1, true), "expected the end in use to be in the norm");
        Expect(AtcView.IsOffNorm((1, true), 1, false), "expected the other end of the runway in use to be off the norm");
        Expect(AtcView.IsOffNorm((1, true), 0, true), "expected another runway to be off the norm");
        for (var i = 0; i < 64; i++)
        {
            var color = AtcView.AirbaseColor(i);
            Expect(Math.Min(color.R, Math.Min(color.G, color.B)) <= 64, $"expected airbase {i}'s colour to be far from the off-norm white");
        }
    }

    private static void InUseContrastColor()
    {
        var (green, white, orange, red, magenta, cyan) = (ShapeColor.Palette[0], ShapeColor.Palette[1], ShapeColor.Palette[2],
            ShapeColor.Palette[3], ShapeColor.Palette[4], ShapeColor.Palette[5]);
        Expect(AtcView.ContrastColor(green) == red, "expected red for the default green");
        Expect(AtcView.ContrastColor(cyan) == red, "expected red for cyan");
        Expect(AtcView.ContrastColor(white) == green, "expected green for white");
        Expect(AtcView.ContrastColor(orange) == green, "expected green for orange");
        Expect(AtcView.ContrastColor(red) == green, "expected green for red");
        Expect(AtcView.ContrastColor(magenta) == green, "expected green for magenta");
        Expect(AtcView.ContrastColor(new ShapeColor(40, 40, 255)) == green, "expected green for a custom blue, which is a little nearer red");
    }

    private static void ClickOneWayTargetsLandingEnd()
    {
        var (tool, target) = NewTool(OneWay);
        tool.OnClick(At(2050, 0));
        Expect(target.Targeted is { RunwayIndex: 0, Reverse: false }, "expected the one-way runway's landing end");
    }

    private static void ClickAwayKeepsTarget()
    {
        var (tool, target) = NewTool(EastWest);
        tool.OnClick(At(1900, 0));
        tool.OnClick(At(1000, 500));
        Expect(target.Targeted is { RunwayIndex: 0, Reverse: true }, "expected 27 still targeted after a click 500 m off the runway");
    }

    private static void ClickAnotherEndMovesTarget()
    {
        var (tool, target) = NewTool(EastWest, North);
        tool.OnClick(At(0, 0));
        tool.OnClick(At(2000, 3050));
        Expect(target.Targeted is { RunwayIndex: 1, Reverse: true }, "expected the north runway's east end");
    }

    private static void ClearAndNewMissionDropTarget()
    {
        var (tool, target) = NewTool(EastWest);
        tool.OnClick(At(0, 0));
        tool.OnOption(2);
        Expect(target.Targeted is null, "expected Clear to drop the target");
        tool.OnClick(At(0, 0));
        tool.OnMissionStart();
        Expect(target.Targeted is null, "expected a new mission to drop the target");
    }

    private static void HoverFollowsCursor()
    {
        var (tool, target) = NewTool(EastWest);
        tool.OnPointerMove(At(100, 0));
        tool.OnFrame(new NoLabels());
        Expect(target.Hovered is { RunwayIndex: 0, Reverse: false }, "expected 09 marked");
        tool.OnPointerMove(At(200, 0));
        tool.OnFrame(new NoLabels());
        Expect(target.HoverCalls == 1, "expected no new mark while still on 09");
        tool.OnPointerMove(At(1800, 0));
        tool.OnFrame(new NoLabels());
        Expect(target.Hovered is { RunwayIndex: 0, Reverse: true }, "expected 27 marked");
        tool.OnPointerMove(At(1000, 1000));
        tool.OnFrame(new NoLabels());
        Expect(target.Hovered is null, "expected no mark away from the runway");
    }

    /// <summary>Clicking Clear in the strip takes the cursor off the map, so the mark goes then too.</summary>
    private static void HoverGoesOffMap()
    {
        var (tool, target) = NewTool(EastWest);
        tool.OnPointerMove(At(100, 0));
        tool.OnFrame(new NoLabels());
        tool.OnPointerLeave();
        tool.OnFrame(new NoLabels());
        Expect(target.Hovered is null, "expected no mark once the cursor left the map");
        tool.OnPointerMove(At(100, 0));
        tool.OnFrame(new NoLabels());
        tool.OnDeactivate();
        tool.OnFrame(new NoLabels());
        Expect(target.Hovered is null, "expected no mark once the tool was switched off");
    }

    private static void FlipMovesPatternSide()
    {
        var (tool, target) = NewTool(EastWest);
        Expect(tool.Options.Count == 0, "expected no buttons with nothing targeted");
        tool.OnClick(At(0, 0));
        Expect(string.Join(" ", tool.Options) == "Flip Slot 1 Clear", $"expected Flip, Slot 1 and Clear once an end is targeted, got {string.Join(" ", tool.Options)}");
        Expect(tool.PickedOption == -1, "expected Flip to be a button, not a picked state");
        tool.OnOption(0);
        Expect(!target.PatternLeft, "expected Flip to put the pattern on the right");
        tool.OnOption(0);
        Expect(target.PatternLeft, "expected a second Flip to put it back");
        Expect(target.Targeted is { RunwayIndex: 0, Reverse: false }, "expected Flip to keep the target");
        tool.OnOption(2);
        Expect(target.Targeted is null, "expected Clear to drop the target");
    }

    private static void OrbitButtonOnDecks()
    {
        var (tool, target) = NewTool(EastWest, North);
        target.OnShip = true;
        tool.OnClick(At(0, 0));
        Expect(string.Join(" ", tool.Options) == "Flip Orbit Slot 1 Clear", $"expected Flip, Orbit, Slot 1 and Clear on a deck, got {string.Join(" ", tool.Options)}");
        Expect(!target.Orbit, "expected a deck to start with its circuit alone");
        tool.OnOption(1);
        Expect(target.Orbit && string.Join(" ", tool.Options) == "Flip Circuit Clear", "expected Orbit to show the orbit and turn into Circuit, with Slot hidden");
        Expect(tool.PickedOption == -1, "expected Orbit to be a button, not a picked state");
        tool.OnOption(0);
        Expect(target.Orbit && !target.PatternLeft, "expected Flip to keep the orbit");
        tool.OnOption(1);
        Expect(!target.Orbit && tool.Options[1] == "Orbit", "expected Circuit to drop the orbit");
        tool.OnOption(1);
        tool.OnClick(At(0, 3000));
        Expect(target.Targeted is { RunwayIndex: 1 } && !target.Orbit, "expected a new target to start without the orbit");
        tool.OnOption(1);
        tool.OnOption(2);
        Expect(target.Targeted is null && !target.Orbit, "expected Clear to drop the target and the orbit");
        target.OnShip = false;
        tool.OnClick(At(0, 0));
        Expect(string.Join(" ", tool.Options) == "Flip Slot 1 Clear", "expected no Orbit on a land runway");
    }

    private static void SlotButtonCycles()
    {
        var (tool, target) = NewTool(EastWest, North);
        tool.OnClick(At(0, 0));
        Expect(target.Slot == 1, "expected a new target to start in slot 1");
        foreach (var next in new[] { 2, 3, 4, 1 })
        {
            tool.OnOption(1);
            Expect(target.Slot == next && tool.Options[1] == $"Slot {next}", $"expected Slot to step to {next}, got {target.Slot} labelled {tool.Options[1]}");
        }

        Expect(tool.PickedOption == -1, "expected Slot to be a button, not a picked state");
        Expect(ReferenceEquals(tool.Options, tool.Options), "expected the same labels each frame, so the strip doesn't rebuild");
        tool.OnOption(1);
        tool.OnOption(0);
        Expect(target.Slot == 2 && target.Targeted is { RunwayIndex: 0 }, "expected Flip to keep the slot and the target");
        tool.OnClick(At(0, 3000));
        Expect(target.Slot == 1, "expected a new target to go back to slot 1");
        tool.OnOption(1);
        tool.OnOption(2);
        tool.OnClick(At(0, 3000));
        Expect(target.Slot == 1, "expected Clear to go back to slot 1");

        target.OnShip = true;
        tool.OnClick(At(0, 0));
        tool.OnOption(2);
        Expect(tool.Options[2] == "Slot 2", "expected Slot after Orbit on a deck");
        tool.OnOption(1);
        Expect(target.Orbit && target.Slot == 2 && string.Join(" ", tool.Options) == "Flip Circuit Clear", "expected Orbit to hide Slot and hold the place");
        tool.OnOption(1);
        Expect(!target.Orbit && string.Join(" ", tool.Options) == "Flip Orbit Slot 2 Clear", "expected Circuit to bring Slot back at the place held");
    }

    /// <summary>A right click picks the way a left click does, 120 m of the strip here, and only the targeted end clears.</summary>
    private static void RightClickClearsTarget()
    {
        var (tool, target) = NewTool(EastWest, North);
        Expect(!tool.HasMarkAt(new Vector2(-80, 30)), "expected nothing to take a right click with nothing targeted");
        tool.OnClick(At(-80, 30));
        Expect(tool.HasMarkAt(new Vector2(300, 100)), "expected a right click within reach of the targeted end to land on it");
        Expect(!tool.HasMarkAt(new Vector2(1800, 0)), "expected the runway's other end to leave the target");
        Expect(!tool.HasMarkAt(new Vector2(0, 3000)), "expected another runway to leave the target");
        Expect(!tool.HasMarkAt(new Vector2(1000, 1000)), "expected empty map to leave the target");
        tool.OnRightClick(At(300, 100));
        Expect(target.Targeted is null, "expected the right click to clear the target as Clear does");
        Expect(tool.Options.Count == 0, "expected no buttons once cleared");

        target.OnShip = true;
        tool.OnClick(At(0, 0));
        tool.OnOption(1);
        tool.OnOption(0);
        Expect(tool.HasMarkAt(new Vector2(0, 0)), "expected a deck's landing end to take a right click with Orbit and Flip on");
        tool.OnRightClick(At(0, 0));
        Expect(target.Targeted is null && !target.Orbit, "expected the right click to drop the deck's target and its orbit");
    }

    private static void CalloutAddsDistance()
    {
        const string callout = "AGRPL RWY 32";
        var text = new RunwayCalloutText();
        Expect(ReferenceEquals(text.Text(callout, null, DistanceUnit.NauticalMiles), callout), "expected the nearest runway's callout alone");
        ExpectText(text.Text(callout, 7778f, DistanceUnit.NauticalMiles), "AGRPL RWY 32 4.2nm");
        var shown = text.Text(callout, 7790f, DistanceUnit.NauticalMiles);
        Expect(ReferenceEquals(text.Text(callout, 7760f, DistanceUnit.NauticalMiles), shown), "expected no new text within the same tenth");
        ExpectText(text.Text(callout, 25000f, DistanceUnit.NauticalMiles), "AGRPL RWY 32 13nm");
        ExpectText(text.Text(callout, 4200f, DistanceUnit.Kilometres), "AGRPL RWY 32 4.2km");
        ExpectText(text.Text(callout, 850f, DistanceUnit.Kilometres), "AGRPL RWY 32 850m");
        ExpectText(text.Text(callout, 6759f, DistanceUnit.StatuteMiles), "AGRPL RWY 32 4.2mi");
        ExpectText(text.Text("RWY 14", 6759f, DistanceUnit.StatuteMiles), "RWY 14 4.2mi");
        ExpectText(text.Text(callout, null, DistanceUnit.StatuteMiles), callout);
    }

    private static void PictureFollowsOrbit()
    {
        const float step = ApproachPattern.SlotStepMeters;
        Expect(ApproachPattern.Drawn(shown: true, orbit: false, slot: 1, step) == (PatternPicture.Circuit, 0f), "expected the circuit alone with Orbit off");
        Expect(ApproachPattern.Drawn(shown: true, orbit: true, slot: 1, step) == (PatternPicture.Orbit, 0f), "expected the orbit alone with Orbit on");
        Expect(ApproachPattern.Drawn(shown: true, orbit: false, slot: 3, step) == (PatternPicture.Circuit, 3600f), "expected slot 3 to turn base two steps out");
        Expect(ApproachPattern.Drawn(shown: true, orbit: true, slot: 3, step) == (PatternPicture.Orbit, 0f), "expected a held slot to move nothing while the orbit shows");
        Expect(ApproachPattern.Drawn(shown: false, orbit: true, slot: 1, step).Picture == PatternPicture.None, "expected nothing with the pattern off");
        Expect(ApproachPattern.Drawn(shown: false, orbit: true, slot: 4, step).Stagger == 0f, "expected the orbit's way in to ignore the slot with the pattern off too");
        Expect(ApproachPattern.Drawn(shown: false, orbit: false, slot: 1, step).Picture == PatternPicture.None, "expected nothing with no target");
    }

    /// <summary>
    /// Downwind 2.5 nm off, so base turns 2.5 nm out, and upwind 0.5 nm past the far end: the settings' defaults. Upwind
    /// runs 0.25 nm (463 m) beside the runway on the side away from the pattern, from abeam the threshold.
    /// </summary>
    private static void LeftPatternTo09() =>
        ExpectCorners(Pattern(EastWest.Start, EastWest.End, left: true),
            new(0, -463), new(2926, -463), new(2926, 4630), new(-4630, 4630), new(-4630, 0), new(0, 0));

    private static void RightPatternTo09() =>
        ExpectCorners(Pattern(EastWest.Start, EastWest.End, left: false),
            new(0, 463), new(2926, 463), new(2926, -4630), new(-4630, -4630), new(-4630, 0), new(0, 0));

    /// <summary>Landing west, left is south, so upwind runs on the north.</summary>
    private static void LeftPatternTo27() =>
        ExpectCorners(Pattern(EastWest.End, EastWest.Start, left: true),
            new(2000, 463), new(-926, 463), new(-926, -4630), new(6630, -4630), new(6630, 0), new(2000, 0));

    private static void SlotStepPolicy()
    {
        ExpectNear(ApproachPattern.SlotStepMeters, 1800f);
        Expect(MathF.Abs(ApproachPattern.SlotStepMeters - 10f * 350f * 1852f / 3600f) < 1f, "expected the step to be 10 s at 350 kt");
        ExpectNear(ApproachPattern.VtolSlotStepMeters, 617.33f);
        Expect(MathF.Abs(ApproachPattern.VtolSlotStepMeters - 1852f / 3f) < 1f, "expected the hover circuit's step to be a third of a nm");
        Expect(ApproachPattern.SlotCount == 4, "expected four slots");
        ExpectNear(ApproachPattern.Stagger(1, ApproachPattern.SlotStepMeters), 0f);
        ExpectNear(ApproachPattern.Stagger(2, ApproachPattern.SlotStepMeters), 1800f);
        ExpectNear(ApproachPattern.Stagger(4, ApproachPattern.SlotStepMeters), 5400f);
        ExpectNear(ApproachPattern.Size(onShip: true, vtol: true, Offset).SlotStep, ApproachPattern.VtolSlotStepMeters);
        ExpectNear(ApproachPattern.Size(onShip: true, vtol: false, Offset).SlotStep, ApproachPattern.SlotStepMeters);
        ExpectNear(ApproachPattern.Size(onShip: false, vtol: true, Offset).SlotStep, ApproachPattern.SlotStepMeters);
    }

    /// <summary>Each later slot moves the base turn and the final turn 1800 m further out; the rest stays put.</summary>
    private static void SlotsMoveBaseTurnOut()
    {
        foreach (var (slot, x) in new[] { (2, -6430f), (3, -8230f), (4, -10030f) })
        {
            ExpectCorners(Pattern(EastWest.Start, EastWest.End, left: true, slot),
                new(0, -463), new(2926, -463), new(2926, 4630), new(x, 4630), new(x, 0), new(0, 0));
            ExpectCorners(Pattern(EastWest.Start, EastWest.End, left: false, slot),
                new(0, 463), new(2926, 463), new(2926, -4630), new(x, -4630), new(x, 0), new(0, 0));
        }

        ExpectCorners(Pattern(EastWest.End, EastWest.Start, left: true, 3),
            new(2000, 463), new(-926, 463), new(-926, -4630), new(10230, -4630), new(10230, 0), new(2000, 0));
    }

    /// <summary>
    /// A 200 m deck landing east: an aeroplane's 2.5 nm circuit turns base 1800 m further out per slot, and the 1 nm
    /// circuit of an aircraft that can hover 617 m, each final as long as its base turn is out, with full turns at
    /// every corner.
    /// </summary>
    private static void SlotsOnCarrierCircuits()
    {
        var corners = new Vector2[ApproachPattern.CornerCount];
        var cuts = new float[ApproachPattern.CornerCount];
        foreach (var (vtol, finals) in new[] { (false, new[] { 6430f, 8230f, 10030f }), (true, new[] { 2469.33f, 3086.67f, 3704f }) })
        {
            var (offset, turn, beside, step) = ApproachPattern.Size(onShip: true, vtol, Offset);
            var left = ApproachPattern.DefaultLeft(onShip: true, vtol, "");
            var side = left ? 1f : -1f;
            for (var slot = 2; slot <= ApproachPattern.SlotCount; slot++)
            {
                var final = finals[slot - 2];
                ApproachPattern.Corners(new Vector2(0, 0), new Vector2(200, 0), left, offset, 926f, beside, ApproachPattern.Stagger(slot, step), corners);
                ExpectPoint(corners[3], new Vector2(-final, side * offset));
                ExpectPoint(corners[4], new Vector2(-final, 0));
                ExpectNear(Vector2.Distance(corners[4], corners[5]), final);
                TurnPath.Cuts(corners, ApproachPattern.CornerCount, turn, cuts);
                ExpectNear(cuts[3], turn);
                ExpectNear(cuts[4], turn);
            }
        }
    }

    /// <summary>
    /// Slot 4 at the defaults turns base 10030 m out, past the 3 nm line-up point, so a straight-in lines up there
    /// instead, and the long final is inside the circuit, with no way in drawn.
    /// </summary>
    private static void GuidanceWithLaterSlot()
    {
        var stagger = ApproachPattern.Stagger(4, ApproachPattern.SlotStepMeters);
        JoinRoute Slot4(Vector2 aircraft) => ApproachGuidance.Choose(aircraft, EastWest.Start, EastWest.End, left: true, Offset, 926f, null, stagger);
        var route = Slot4(new Vector2(-20000, 2000));
        Expect(route.Kind == JoinKind.StraightIn, $"expected a straight-in from far out in front, got {route.Kind}");
        ExpectPoint(route.Join, new Vector2(-10030, 0));
        Expect(Slot4(new Vector2(-9000, 4630)).Kind == JoinKind.None, "expected none on slot 4's longer downwind");
        Expect(Slot4(new Vector2(-8000, 100)).Kind == JoinKind.None, "expected none on slot 4's longer final");
        Expect(Slot4(new Vector2(1000, 15000)).Kind == JoinKind.Downwind45, "expected the 45 degree entry to midfield downwind unchanged");
        ExpectPoint(Guidance(new Vector2(-20000, 2000)).Join, new Vector2(-ApproachGuidance.LineUpMeters, 0));

        var narrow = 0.5f * 1852f;
        var narrowRoute = ApproachGuidance.Choose(new Vector2(-20000, 0), EastWest.Start, EastWest.End, left: true, narrow, 926f, null, stagger);
        ExpectPoint(narrowRoute.Join, new Vector2(-(narrow + stagger), 0));
        Expect(ApproachGuidance.Choose(new Vector2(-6000, 0), EastWest.Start, EastWest.End, left: true, narrow, 926f, null, stagger).Kind == JoinKind.None,
            "expected none on a narrow pattern's slot 4 final, past the 3 nm line-up point");
        Expect(ApproachGuidance.Choose(new Vector2(-5000, 0), EastWest.Start, EastWest.End, left: true, narrow, 926f, null, ApproachPattern.Stagger(2, ApproachPattern.SlotStepMeters)).Kind == JoinKind.None,
            "expected none on a narrow pattern's slot 2 final, inside the 3 nm line-up point");

        var (vtolOffset, _, _, vtolStep) = ApproachPattern.Size(onShip: true, vtol: true, Offset);
        var vtolRoute = ApproachGuidance.Choose(new Vector2(-20000, 0), EastWest.Start, EastWest.End, left: false, vtolOffset, 926f, null,
            ApproachPattern.Stagger(4, vtolStep));
        ExpectPoint(vtolRoute.Join, new Vector2(-ApproachGuidance.LineUpMeters, 0));
    }

    private static void BaseTurnsAt45Degrees()
    {
        var corners = Pattern(EastWest.Start, EastWest.End, left: true);
        var toBaseTurn = corners[3] - corners[5];
        ExpectNear(MathF.Atan2(toBaseTurn.Y, -toBaseTurn.X) * 180f / MathF.PI, 45f);
        ExpectNear(Vector2.Distance(corners[4], corners[5]), Offset);
    }

    private static void PatternSideOnLandAndDecks()
    {
        Expect(ApproachPattern.DefaultLeft(onShip: false, vtol: false, ""), "expected a lone runway on the left");
        Expect(ApproachPattern.DefaultLeft(onShip: false, vtol: false, "C"), "expected a centre runway on the left");
        Expect(ApproachPattern.DefaultLeft(onShip: false, vtol: true, ""), "expected a lone runway on the left for an aircraft that can hover too");
        Expect(ApproachPattern.DefaultLeft(onShip: true, vtol: false, ""), "expected an aeroplane on the left on a carrier");
        Expect(!ApproachPattern.DefaultLeft(onShip: true, vtol: true, ""), "expected an aircraft that can hover on the right on a carrier");
        Expect(ApproachPattern.DefaultLeft(onShip: true, vtol: false, "R"), "expected the aircraft, not the deck's lanes, to pick the side");
        Expect(!ApproachPattern.DefaultLeft(onShip: true, vtol: true, "L"), "expected the aircraft, not the deck's lanes, to pick the side");
    }

    /// <summary>06L and 06R a kilometre apart, landing east, then the same runways from the west as 24R and 24L.</summary>
    private static void ParallelPatternsTurnApart()
    {
        var lines = new[] { EastWest, new RunwayLine(new Vector2(0, -1000), new Vector2(2000, -1000)) };
        var north = RunwayNames.ParallelSide(lines, 0);
        var south = RunwayNames.ParallelSide(lines, 1);
        Expect(north == "L" && south == "R", $"expected L and R, got {north} and {south}");
        Expect(ApproachPattern.DefaultLeft(onShip: false, vtol: false, north), "expected the north runway's circuit north, on its left landing east");
        Expect(!ApproachPattern.DefaultLeft(onShip: false, vtol: false, south), "expected the south runway's circuit south, on its right landing east");
        Expect(!ApproachPattern.DefaultLeft(onShip: false, vtol: false, RunwayNames.Mirrored(north)), "expected the north runway's circuit north, on its right landing west");
        Expect(ApproachPattern.DefaultLeft(onShip: false, vtol: false, RunwayNames.Mirrored(south)), "expected the south runway's circuit south, on its left landing west");
    }

    private static void GuidanceStraightIn()
    {
        var route = Guidance(new Vector2(-20000, 3000));
        Expect(route.Kind == JoinKind.StraightIn, $"expected a straight-in from 20 km out, got {route.Kind}");
        ExpectPoint(route.Waypoint, new Vector2(-5556, 0));
        ExpectPoint(route.Join, new Vector2(-5556, 0));
    }

    private static void GuidanceDownwind45()
    {
        var route = Guidance(new Vector2(1000, 15000));
        Expect(route.Kind == JoinKind.Downwind45, $"expected a 45 degree entry from abeam on the north, got {route.Kind}");
        ExpectPoint(route.Join, new Vector2(1000, 4630));
        ExpectPoint(route.Waypoint, new Vector2(1000 + 3273.9f, 4630 + 3273.9f));
        Expect(Guidance(new Vector2(-6000, 10000)).Kind == JoinKind.Downwind45, "expected a 45 degree entry from wide of final on the north");
        Expect(Guidance(new Vector2(20000, 500)).Kind == JoinKind.Downwind45, "expected a 45 degree entry from behind the runway, north of its line");
    }

    private static void GuidanceMidfieldCrosswind()
    {
        var route = Guidance(new Vector2(1000, -15000));
        Expect(route.Kind == JoinKind.MidfieldCrosswind, $"expected a midfield crossing from abeam on the south, got {route.Kind}");
        ExpectPoint(route.Waypoint, new Vector2(1000, -4630));
        ExpectPoint(route.Join, new Vector2(1000, 4630));
        Expect(Guidance(new Vector2(20000, -3000)).Kind == JoinKind.MidfieldCrosswind, "expected a midfield crossing from behind the runway, south of its line");
    }

    private static void GuidanceNoneInCircuit()
    {
        Expect(Guidance(new Vector2(1000, 4630)).Kind == JoinKind.None, "expected none on downwind");
        Expect(Guidance(new Vector2(-3000, 100)).Kind == JoinKind.None, "expected none on final");
        Expect(Guidance(new Vector2(2500, 0)).Kind == JoinKind.None, "expected none on the centre line past the far end");
    }

    /// <summary>
    /// A pilot a few hundred metres south of the runway, the side away from a north pattern, on its upwind leg abeam
    /// the threshold or abeam midfield, and one just inside the old far-side boundary half an offset out (2315 m), all
    /// cross midfield; their entry waypoint is behind them, so the dashes lead straight on to downwind. Over the runway
    /// and on across, abeam it, they run straight across to downwind until the aircraft reaches it, a pilot already
    /// turning onto downwind west of midfield included.
    /// </summary>
    private static void GuidanceCrossesUntilDownwind()
    {
        foreach (var aircraft in new[] { new Vector2(0, -400), new Vector2(1000, -400), new Vector2(0, -463), new Vector2(1000, -2300), new Vector2(1000, -10) })
        {
            var route = Guidance(aircraft);
            Expect(route.Kind == JoinKind.MidfieldCrosswind, $"expected a midfield crossing from {aircraft}, got {route.Kind}");
            ExpectPoint(route.Join, new Vector2(1000, 4630));
        }

        foreach (var aircraft in new[] { new Vector2(1000, 0), new Vector2(1000, 10), new Vector2(1600, 1100), new Vector2(1000, 4500), new Vector2(563, 4513) })
        {
            var route = Guidance(aircraft);
            Expect(route.Kind == JoinKind.MidfieldCrosswind, $"expected the crossing on to downwind from {aircraft}, got {route.Kind}");
            ExpectPoint(route.Waypoint, new Vector2(aircraft.X, 4630));
            ExpectPoint(route.Join, new Vector2(aircraft.X, 4630));
            ExpectPoint(route.Onward, new Vector2(-1, 0));
        }

        Expect(Guidance(new Vector2(1000, 4630)).Kind == JoinKind.None, "expected none once on downwind");
        Expect(Guidance(new Vector2(2500, 2300)).Kind == JoinKind.None, "expected none inside the circuit past the far end");
    }

    private static void GuidanceNoneOnFinalNarrowPattern()
    {
        var narrow = 1852f;
        var route = ApproachGuidance.Choose(new Vector2(-5000, 0), EastWest.Start, EastWest.End, left: true, narrow, 926f);
        Expect(route.Kind == JoinKind.None, $"expected none on final 2.7 nm out with a 1 nm pattern, got {route.Kind}");
        route = ApproachGuidance.Choose(new Vector2(-5000, -3000), EastWest.Start, EastWest.End, left: true, narrow, 926f);
        Expect(route.Kind == JoinKind.MidfieldCrosswind, $"expected wide of final on the south to still cross midfield, got {route.Kind}");
    }

    private static void GuidanceSkipsPassedWaypoint()
    {
        var route = Guidance(new Vector2(1000, -3000));
        Expect(route.Kind == JoinKind.MidfieldCrosswind, $"expected a midfield crossing past its waypoint, got {route.Kind}");
        ExpectPoint(route.Waypoint, new Vector2(1000, 4630));
        ExpectPoint(route.Join, new Vector2(1000, 4630));
        route = Guidance(new Vector2(1000, -15000));
        ExpectPoint(route.Waypoint, new Vector2(1000, -4630));
        route = Guidance(new Vector2(15000, -2000));
        Expect(route.Kind == JoinKind.MidfieldCrosswind, $"expected a midfield crossing from behind on the south, got {route.Kind}");
        ExpectPoint(route.Waypoint, new Vector2(1000, -4630));
    }

    private static void GuidanceOnwardHeading()
    {
        ExpectPoint(Guidance(new Vector2(-20000, 3000)).Onward * 1000f, new Vector2(1000, 0));
        ExpectPoint(Guidance(new Vector2(1000, 15000)).Onward * 1000f, new Vector2(-1000, 0));
        ExpectPoint(Guidance(new Vector2(1000, -15000)).Onward * 1000f, new Vector2(-1000, 0));
    }

    /// <summary>A 200 m deck landing east from the origin, so the ship is at (100, 0).</summary>
    private static void GuidanceJoinsCarrierOrbit()
    {
        var deck = (Threshold: new Vector2(0, 0), FarEnd: new Vector2(200, 0));
        var ship = new Vector2(100, 0);
        var orbit = CarrierOrbit.Of(deck.Threshold, deck.FarEnd, left: true, vtol: false);
        var route = ApproachGuidance.Choose(new Vector2(100, 20000), deck.Threshold, deck.FarEnd, left: true, Offset, 926f, orbit);
        Expect(route.Kind == JoinKind.Orbit, $"expected an orbit join from north of the ship, got {route.Kind}");
        ExpectNear(Vector2.Distance(route.Join, ship), CarrierOrbit.PlaneRadiusMeters);
        var toJoin = Vector2.Normalize(route.Join - new Vector2(100, 20000));
        ExpectNear(Vector2.Dot(toJoin, route.Onward), 1f);
        Expect(route.Onward.X * (route.Join.Y - ship.Y) - route.Onward.Y * (route.Join.X - ship.X) < 0f || Vector2.Dot(route.Join - ship, route.Onward) < 1e-3f,
            "expected the join tangent to the orbit");
        var radial = route.Join - ship;
        Expect(radial.X * route.Onward.Y - radial.Y * route.Onward.X > 0f, "expected the orbit flown counter-clockwise");
        Expect(ApproachGuidance.Choose(new Vector2(-20000, 2000), deck.Threshold, deck.FarEnd, left: true, Offset, 926f, orbit).Kind == JoinKind.StraightIn,
            "expected a straight-in from astern, in the cone");
        Expect(ApproachGuidance.Choose(new Vector2(100, 5500), deck.Threshold, deck.FarEnd, left: true, Offset, 926f, orbit).Kind == JoinKind.None,
            "expected none within a turn of the orbit");
    }

    /// <summary>The same deck with no orbit: an entry to downwind from the pattern side, a midfield crossing from the other.</summary>
    private static void GuidanceToDeckWithoutOrbit()
    {
        var deck = (Threshold: new Vector2(0, 0), FarEnd: new Vector2(200, 0));
        var north = ApproachGuidance.Choose(new Vector2(100, 20000), deck.Threshold, deck.FarEnd, left: true, Offset, 926f);
        Expect(north.Kind == JoinKind.Downwind45, $"expected a 45 degree entry from the pattern side, got {north.Kind}");
        ExpectPoint(north.Join, new Vector2(100, 4630));
        var south = ApproachGuidance.Choose(new Vector2(100, -20000), deck.Threshold, deck.FarEnd, left: true, Offset, 926f);
        Expect(south.Kind == JoinKind.MidfieldCrosswind, $"expected a midfield crossing from the other side, got {south.Kind}");
        Expect(ApproachGuidance.Choose(new Vector2(-20000, 2000), deck.Threshold, deck.FarEnd, left: true, Offset, 926f).Kind == JoinKind.StraightIn,
            "expected a straight-in from astern, in the cone");
    }

    /// <summary>The same deck with a right-hand 1 nm circuit, which the aircraft can come much closer to before joining.</summary>
    private static void GuidanceJoinsVtolOrbit()
    {
        var deck = (Threshold: new Vector2(0, 0), FarEnd: new Vector2(200, 0));
        var ship = new Vector2(100, 0);
        var orbit = CarrierOrbit.Of(deck.Threshold, deck.FarEnd, left: false, vtol: true);
        var (offset, _, _, _) = ApproachPattern.Size(onShip: true, vtol: true, Offset);
        var aircraft = new Vector2(100, 2500);
        var route = ApproachGuidance.Choose(aircraft, deck.Threshold, deck.FarEnd, left: false, offset, 926f, orbit);
        Expect(route.Kind == JoinKind.Orbit, $"expected an orbit join 2.5 km north of the ship, got {route.Kind}");
        ExpectNear(Vector2.Distance(route.Join, ship), CarrierOrbit.VtolRadiusMeters);
        ExpectNear(Vector2.Dot(Vector2.Normalize(route.Join - aircraft), route.Onward), 1f);
        var radial = route.Join - ship;
        Expect(radial.X * route.Onward.Y - radial.Y * route.Onward.X < 0f, "expected the orbit flown clockwise");
        Expect(ApproachGuidance.Choose(new Vector2(100, 2100), deck.Threshold, deck.FarEnd, left: false, offset, 926f, orbit).Kind == JoinKind.None,
            "expected none within a turn of the orbit");
    }

    private static void TurnRadiusPolicy()
    {
        var speed = 180f * 1852f / 3600f;
        ExpectNear(TurnPath.RadiusMeters, speed * speed / 9.80665f);
        Expect(MathF.Abs(TurnPath.RadiusMeters - 874f) < 1f, $"expected about 874 m, got {TurnPath.RadiusMeters}");
    }

    private static void CircuitSizeByAircraft()
    {
        var (offset, turn, beside, _) = ApproachPattern.Size(onShip: true, vtol: true, Offset);
        ExpectNear(offset, 1852f);
        ExpectNear(turn, TurnPath.Radius(120f));
        Expect(MathF.Abs(turn - 389f) < 1f, $"expected about 389 m, got {turn}");
        ExpectNear(beside, 185.2f);
        ExpectNear(ApproachPattern.UpwindBesideMeters, 463f);
        var plane = (Offset, TurnPath.RadiusMeters, ApproachPattern.UpwindBesideMeters, ApproachPattern.SlotStepMeters);
        Expect(ApproachPattern.Size(onShip: true, vtol: false, Offset) == plane, "expected an aeroplane to keep the setting on a carrier");
        Expect(ApproachPattern.Size(onShip: false, vtol: true, Offset) == plane, "expected every aircraft to keep the setting on land");
    }

    private static void QuarterTurnOnCircle()
    {
        var points = new[] { new Vector2(0, 0), new Vector2(5000, 0), new Vector2(5000, 5000) };
        var cuts = new float[3];
        TurnPath.Cuts(points, 3, 874f, cuts);
        ExpectNear(cuts[1], 874f);
        var arc = new Vector2[TurnPath.MaxPoints(360f)];
        var count = TurnPath.Arc(points[0], points[1], points[2], cuts[1], arc);
        Expect(count == 13, $"expected 12 chords in a quarter turn, got {count - 1}");
        ExpectPoint(arc[0], new Vector2(5000 - 874, 0));
        ExpectPoint(arc[count - 1], new Vector2(5000, 874));
        var center = new Vector2(5000 - 874, 874);
        for (var i = 0; i < count; i++)
        {
            Expect(MathF.Abs(Vector2.Distance(arc[i], center) - 874f) < 0.5f, $"expected chord end {i} on the turn's circle, got {arc[i]}");
        }
    }

    private static void ShortLegsTightenTurns()
    {
        var points = new[] { new Vector2(0, 0), new Vector2(300, 0), new Vector2(300, 1000), new Vector2(-2000, 1000) };
        var cuts = new float[4];
        TurnPath.Cuts(points, 4, 874f, cuts);
        ExpectNear(cuts[0], 0f);
        ExpectNear(cuts[1], 300f);
        ExpectNear(cuts[2], 500f);
        ExpectNear(cuts[3], 0f);
        var sharp = new[] { new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 1000) };
        TurnPath.Cuts(sharp, 3, 874f, cuts);
        ExpectNear(cuts[1], 0f);
    }

    private static void RoundedRouteEnds()
    {
        var points = new[] { new Vector2(0, 0), new Vector2(5000, 0), new Vector2(5000, 5000), new Vector2(0, 5000) };
        var path = new Vector2[2 + 2 * TurnPath.MaxPoints(180f)];
        var count = TurnPath.Round(points, 4, 874f, new float[4], path);
        ExpectPoint(path[0], points[0]);
        ExpectPoint(path[count - 1], points[3]);
        Expect(count == 2 + 2 * 13, $"expected two quarter turns, got {count} points");
        for (var i = 2; i < count; i++)
        {
            var turn = TurnPath.TurnAngle(path[i - 1] - path[i - 2], path[i] - path[i - 1]);
            Expect(turn > -1e-3f, $"expected only left turns, got {turn} at {i}");
        }
    }

    /// <summary>
    /// The defaults: downwind 2.5 nm off, upwind 0.5 nm, so every turn fits a full jet turn. Upwind's leg runs the
    /// runway's length too, so with none past the far end the crosswind turn is still a full one, started beside the runway.
    /// </summary>
    private static void PatternTurns()
    {
        var corners = Pattern(EastWest.Start, EastWest.End, left: true);
        var cuts = new float[ApproachPattern.CornerCount];
        TurnPath.Cuts(corners, ApproachPattern.CornerCount, TurnPath.RadiusMeters, cuts);
        for (var corner = 1; corner <= 4; corner++)
        {
            ExpectNear(cuts[corner], TurnPath.RadiusMeters);
        }

        ApproachPattern.Corners(EastWest.Start, EastWest.End, left: true, Offset, 0f, ApproachPattern.UpwindBesideMeters, 0f, corners);
        TurnPath.Cuts(corners, ApproachPattern.CornerCount, TurnPath.RadiusMeters, cuts);
        ExpectNear(cuts[1], TurnPath.RadiusMeters);
        ExpectPoint(corners[1] - new Vector2(cuts[1], 0), new Vector2(2000 - 874.4f, -463));
    }

    /// <summary>A 200 m deck landing east from the origin: the turn in leaves on the north, turns left, and rolls out on the centre line.</summary>
    private static void CarrierTurnIn()
    {
        var orbit = CarrierOrbit.Of(new Vector2(0, 0), new Vector2(200, 0), left: true, vtol: false);
        ExpectNear(orbit.Radius, CarrierOrbit.PlaneRadiusMeters);
        ExpectNear(orbit.TurnRadius, TurnPath.RadiusMeters);
        Expect(orbit.Leave.X < 0f && orbit.Leave.Y > 0f, $"expected the turn in to leave astern on the left, got {orbit.Leave}");
        Expect(orbit.Sweep > 0f, "expected a left turn in");
        ExpectTurnIn(orbit, 3652f);
    }

    /// <summary>The same deck with a right-hand circuit: the turn in leaves on the south, turns right, and rolls out closer in.</summary>
    private static void VtolCarrierTurnIn()
    {
        var orbit = CarrierOrbit.Of(new Vector2(0, 0), new Vector2(200, 0), left: false, vtol: true);
        ExpectNear(orbit.Radius, CarrierOrbit.VtolRadiusMeters);
        ExpectNear(orbit.TurnRadius, TurnPath.Radius(ApproachPattern.VtolKnots));
        Expect(orbit.Leave.X < 0f && orbit.Leave.Y < 0f, $"expected the turn in to leave astern on the right, got {orbit.Leave}");
        Expect(orbit.Sweep < 0f, "expected a right turn in");
        var radial = orbit.Leave - orbit.Ship;
        var heading = orbit.Heading(orbit.Leave);
        Expect(radial.X * heading.Y - radial.Y * heading.X < 0f, "expected the orbit flown clockwise");
        ExpectTurnIn(orbit, 1411f);
    }

    /// <summary>The turn in off <paramref name="orbit"/>, on a deck landing east, rolls out <paramref name="rollOut"/> meters astern heading east.</summary>
    private static void ExpectTurnIn(CarrierOrbit orbit, float rollOut)
    {
        ExpectPoint(orbit.Ship, new Vector2(100, 0));
        ExpectNear(Vector2.Distance(orbit.Leave, orbit.Ship), orbit.Radius);
        ExpectNear(orbit.RollOut.Y, 0f);
        ExpectNear(orbit.Ship.X - orbit.RollOut.X, CarrierOrbit.RollOutDistance(orbit.Radius, orbit.TurnRadius));
        Expect(MathF.Abs(orbit.Ship.X - orbit.RollOut.X - rollOut) < 1f, $"expected about {rollOut} m astern, got {orbit.Ship.X - orbit.RollOut.X}");
        var arc = new Vector2[TurnPath.MaxPoints(360f)];
        var count = TurnPath.Around(orbit.TurnCenter, orbit.Leave, orbit.Sweep, arc);
        Expect(Vector2.Distance(arc[count - 1], orbit.RollOut) < 1f, $"expected the turn in to end at the roll out, got {arc[count - 1]}");
        ExpectNear(Vector2.Dot(Vector2.Normalize(arc[count - 1] - arc[count - 2]), new Vector2(1, 0)), 1f);
    }

    private const float Offset = 2.5f * 1852f;

    /// <summary>To 09 with a left-hand pattern, on the north, at the settings' defaults.</summary>
    private static JoinRoute Guidance(Vector2 aircraft) =>
        ApproachGuidance.Choose(aircraft, EastWest.Start, EastWest.End, left: true, Offset, 0.5f * 1852f);

    private static void ExpectPoint(Vector2 actual, Vector2 expected) =>
        Expect(Vector2.Distance(actual, expected) < 1f, $"expected {expected}, got {actual}");

    private static Vector2[] Pattern(Vector2 threshold, Vector2 farEnd, bool left, int slot = 1)
    {
        var corners = new Vector2[ApproachPattern.CornerCount];
        ApproachPattern.Corners(threshold, farEnd, left, Offset, 0.5f * 1852f, ApproachPattern.UpwindBesideMeters, ApproachPattern.Stagger(slot, ApproachPattern.SlotStepMeters), corners);
        return corners;
    }

    private static void ExpectCorners(Vector2[] actual, params Vector2[] expected)
    {
        for (var i = 0; i < expected.Length; i++)
        {
            Expect(Vector2.Distance(actual[i], expected[i]) < 0.01f, $"expected corner {i} at {expected[i]}, got {actual[i]}");
        }
    }

    private static void SnapRoad()
    {
        var road = new[] { Vector2.Zero, new Vector2(500, 4), new Vector2(1200, 0) };
        var drag = new RunwayPlacement(new Vector2(1000, 10), 2f);
        drag.AddRoad(road, p => p);
        Expect(drag.Snap(new Vector2(100, 10), out var line) && line.Start.X > 990 && line.End.X < 110 &&
            line.Start.Y < 2 && line.End.Y < 2, "must project both ends without reversing them");
        Expect(!drag.Snap(new Vector2(100, 100), out line) && line.Start == new Vector2(1000, 10) &&
            line.End == new Vector2(100, 100), "away from the road both ends are free");
        drag = new RunwayPlacement(Vector2.Zero, 100f);
        road[1] = new Vector2(500, 6);
        drag.AddRoad(road, p => p);
        Expect(!drag.Snap(road[2], out _), "a straight runway cannot cut a corner");
    }

    private static void RunwayGrade()
    {
        var line = new RunwayLine(Vector2.Zero, new Vector2(500, 0));
        Expect(RunwayPlacement.Readout(line, 10, DistanceUnit.Kilometres, true) == "Road  500m  090°  grade +2.0%", "east uphill");
        Expect(RunwayPlacement.Readout(new RunwayLine(line.End, line.Start), -10, DistanceUnit.Kilometres, false) ==
            "Free  500m  270°  grade -2.0%", "west downhill");
    }

    private static void MarkRunway()
    {
        var context = new FakeContext();
        var target = new FakeTarget(new[] { EastWest });
        var calls = 0;
        var tool = new RunwayTool(context, target, true, placement =>
        {
            calls++;
            placement.AddRoad(new[] { Vector2.Zero, new Vector2(2000, 0) }, p => p);
        });
        var store = context.Shapes;
        store.DrawingChannel = "flight";
        tool.OnClick(At(10, 0));
        Expect(target.Targeted != null && !tool.CapturesDrag && calls == 0, "picking keeps normal map panning");
        tool.OnOption(tool.Options.ToList().IndexOf("Place"));
        tool.OnPointerDown(At(100, 10));
        tool.OnPointerUp(At(1100, 10));
        Expect(calls == 1 && !tool.InProgress && store.Shapes.Count == 1 && store.Shapes[0] is ForwardRunway, "one road lookup per placement");
        var initial = (ForwardRunway)store.Shapes[0];
        Expect(initial.Points[0] == new Vector2(100, 0) && initial.Points[1] == new Vector2(1100, 0), "road centre");
        store.DrawingChannel = "other";
        tool.OnOption(tool.Options.ToList().IndexOf("Move"));
        tool.OnPointerDown(At(500, 0));
        tool.OnPointerUp(At(500, 250));
        var moved = (ForwardRunway)store.Shapes.Single();
        Expect(moved.Key == initial.Key && moved.Channel == "flight" && moved.Points[0] == new Vector2(100, 250) &&
            moved.Points[1] == new Vector2(1100, 250) && !tool.CapturesDrag, "move translates the same strip");
        Expect(store.Undo() && store.Shapes[0] == initial, "move takes one undo");
        tool.OnOption(tool.Options.ToList().IndexOf("Place"));
        tool.OnOption(0);
        tool.OnPointerDown(At(100, 10));
        tool.OnPointerUp(At(1100, 10));
        Expect(calls == 1 && ((ForwardRunway)store.Shapes[1]).Points[0].Y == 10, "snap off bypasses roads");
        tool.OnOption(tool.Options.ToList().IndexOf("Move"));
        tool.OnPointerDown(At(500, 0));
        tool.OnPointerDrag(At(500, 300));
        tool.AllowPlacement(false);
        tool.OnPointerUp(At(500, 300));
        Expect(!tool.InProgress && !tool.Options.Contains("Move") && store.Shapes[0] == initial, "disabling cancels a pending move");
        tool.AllowPlacement(true);
        Expect(tool.Options.Contains("Place") && tool.Options.Contains("Move"), "placement controls return");
    }

    private static (RunwayTool Tool, FakeTarget Target) NewTool(params RunwayLine[] runways)
    {
        var target = new FakeTarget(runways);
        return (new RunwayTool(new FakeContext(), target), target);
    }

    private static MapPointer At(float x, float y) => new(new Vector2(x, y), null);

    private static void ExpectNear(float actual, float expected) =>
        Expect(MathF.Abs(actual - expected) < 0.01f, $"expected {expected}, got {actual}");

    private static void ExpectDash((float From, float To) dash, float from, float to)
    {
        ExpectNear(dash.From, from);
        ExpectNear(dash.To, to);
    }

    private sealed class FakeTarget : IRunwayTarget
    {
        public FakeTarget(IReadOnlyList<RunwayLine> lines) => Lines = lines;

        public IReadOnlyList<RunwayLine> Lines { get; }

        public ApproachChoice? Targeted { get; private set; }

        public bool PatternLeft { get; set; } = true;

        /// <summary>Whether every runway here counts as a carrier's deck.</summary>
        public bool OnShip { get; set; }

        public bool TargetedOnShip => OnShip && Targeted is not null;

        public bool Orbit { get; set; }

        public int Slot { get; set; } = 1;

        public ApproachChoice? Hovered { get; private set; }

        public int HoverCalls { get; private set; }

        public bool Atc { get; set; }

        public HashSet<ApproachChoice> InUse { get; } = new();

        public bool IsInUse(ApproachChoice end) => InUse.Contains(end);

        public void SetInUse(ApproachChoice end, bool inUse)
        {
            if (inUse)
            {
                InUse.Add(end);
            }
            else
            {
                InUse.Remove(end);
            }
        }

        public void Target(ApproachChoice? end)
        {
            Targeted = end;
            PatternLeft = true;
            Orbit = false;
            Slot = 1;
        }

        public void Hover(ApproachChoice? end)
        {
            Hovered = end;
            HoverCalls++;
        }
    }

    private sealed class NoLabels : IWorldLabels
    {
        public void Add(Vector3 position, string text, ShapeColor color)
        {
        }

        public void AddBelow(Vector3 position, string text, ShapeColor color, LineAccent? accent = null)
        {
        }

        public bool TryRing(Vector3 center, float radius, ShapeColor color, object owner) => false;
    }

    private sealed class FakeContext : IMapToolContext
    {
        public ShapeStore Shapes { get; } = new();
        public ShapeColor Color => new(255, 255, 255);
        public float LineWidth => 1.5f;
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

        public float GroundElevation(Vector2 position) => 0f;

        public bool IsUnitGone(uint unitId) => false;
    }
}
