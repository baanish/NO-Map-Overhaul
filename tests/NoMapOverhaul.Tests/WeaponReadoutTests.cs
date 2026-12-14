using System;
using System.Collections.Generic;
using NoMapOverhaul.Hud;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class WeaponReadoutTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("weapon ETA needs one target and a bomb or missile station", Selection),
        ("an empty bomb or missile station shows no timer beside the target", EmptyStation),
        ("weapon ETA labels: BOMB to a tenth, TOF and TTI in whole seconds", Labels),
        ("the missile estimate needs the target inside the HUD's MIN to MAX range", LaunchRange),
        ("the missile estimate uses a stale track's last known position; fall and flight times need a live track", LiveTrack),
        ("a fired missile counts down the estimate it was fired on, and falls back to the map's time", InFlight),
        ("TTI labels: the newest missile of each type at each target, at most four, the soonest to hit", Labelled),
        ("TTI labels for missiles close together stack a line apart instead of overlapping", Stacked),
    };

    private static void Selection()
    {
        Expect(WeaponReadout.Select(0, true, false, 1) == WeaponTimer.None, "no target");
        Expect(WeaponReadout.Select(2, false, true, 1) == WeaponTimer.None, "several targets");
        Expect(WeaponReadout.Select(1, false, false, 80) == WeaponTimer.None, "gun");
        Expect(WeaponReadout.Select(1, true, false, 1) == WeaponTimer.Bomb, "loaded bomb");
        Expect(WeaponReadout.Select(1, false, true, 1) == WeaponTimer.Missile, "missile station");
    }

    private static void EmptyStation()
    {
        Expect(WeaponReadout.Select(1, true, false, 0) == WeaponTimer.None, "no bomb left");
        Expect(WeaponReadout.Select(1, false, true, 0) == WeaponTimer.None, "last missile fired");
    }

    private static void Labels()
    {
        ExpectText(WeaponReadout.FallTime(12.34f), "BOMB 12.3s");
        ExpectText(WeaponReadout.FallTime(-1f), "");
        ExpectText(WeaponReadout.Estimate(22.6f), "TOF ~23s");
        ExpectText(WeaponReadout.Estimate(float.NaN), "");
        ExpectText(WeaponReadout.TimeToImpact(17.6f), "TTI 18s");
        ExpectText(WeaponReadout.TimeToImpact(60f), "TTI 60s");
        ExpectText(WeaponReadout.TimeToImpact(float.PositiveInfinity), "");
    }

    private static void LaunchRange()
    {
        Expect(!WeaponReadout.InLaunchRange(21535f, 22700f, 67000f), "inside MIN: too close");
        Expect(WeaponReadout.InLaunchRange(22700f, 22700f, 67000f), "at MIN");
        Expect(WeaponReadout.InLaunchRange(29474f, 22700f, 67000f), "between MIN and MAX");
        Expect(WeaponReadout.InLaunchRange(67000f, 22700f, 67000f), "at MAX");
        Expect(!WeaponReadout.InLaunchRange(67001f, 22700f, 67000f), "past MAX: out of range");
        Expect(WeaponReadout.InLaunchRange(500f, 0f, float.PositiveInfinity), "no MIN and no MAX");
    }

    private static void LiveTrack()
    {
        Expect(!WeaponReadout.NeedsLiveTrack(WeaponTimer.Missile, false), "estimate for a missile not yet fired");
        Expect(WeaponReadout.NeedsLiveTrack(WeaponTimer.Missile, true), "missile in flight");
        Expect(WeaponReadout.NeedsLiveTrack(WeaponTimer.Bomb, false), "bomb fall time");
    }

    private static void InFlight()
    {
        Expect(WeaponReadout.InFlightSeconds(40.9f, 0f, 84f) == 40.9f, "at launch: the TOF the shot was fired on, not the map's 84 s");
        Expect(MathF.Abs(WeaponReadout.InFlightSeconds(40.9f, 20f, 30f) - 20.9f) < 1e-4f, "halfway: counted down");
        Expect(WeaponReadout.InFlightSeconds(40.9f, 41f, 2f) == 2f, "estimate run out, still flying: the map's time");
        Expect(WeaponReadout.InFlightSeconds(null, 5f, 30f) == 30f, "no estimate at launch: the map's time");
    }

    private static void Labelled()
    {
        const string tusko = "Tusko-B", agm = "AGM-68", aam = "AAM-29", ship = "frigate", other = "destroyer", plant = "plant", tank = "tank";
        var picked = new List<int>();
        string Pick(params (string Type, string Target, float Seconds)[] newestFirst)
        {
            WeaponReadout.PickLabelled(newestFirst, picked);
            return string.Join(",", picked);
        }

        ExpectText(Pick((tusko, ship, 20f)), "0");
        ExpectText(Pick((tusko, ship, 20f), (tusko, ship, 18f)), "0");
        ExpectText(Pick((tusko, ship, 20f), (tusko, other, 25f)), "0,1");
        ExpectText(Pick((agm, ship, 30f), (tusko, ship, 20f)), "0,1");
        ExpectText(Pick((agm, ship, 30f), (tusko, ship, 20f), (agm, ship, 28f), (tusko, other, 15f), (tusko, ship, 18f)), "0,1,3");
        ExpectText(Pick((aam, tank, 40f), (agm, plant, 35f), (tusko, other, 15f), (agm, ship, 30f), (tusko, ship, 20f)), "1,2,3,4");
        ExpectText(Pick((aam, tank, 10f), (agm, plant, 35f), (tusko, other, 15f), (agm, ship, 36f), (tusko, ship, 20f)), "0,1,2,4");
        ExpectText(Pick(), "");
    }

    private static void Stacked()
    {
        var size = new System.Numerics.Vector2(60f, 20f);
        var placed = new List<System.Numerics.Vector2>();
        string Spots(params System.Numerics.Vector2[] anchors)
        {
            var sizes = new System.Numerics.Vector2[anchors.Length];
            Array.Fill(sizes, size);
            WeaponReadout.StackLabels(anchors, sizes, placed);
            return string.Join(" ", placed.ConvertAll(p => $"{p.X:0},{p.Y:0}"));
        }

        ExpectText(Spots(new(100f, 300f), new(200f, 300f)), "100,300 200,300");
        ExpectText(Spots(new(100f, 300f), new(130f, 295f)), "100,300 130,280");
        ExpectText(Spots(new(100f, 300f), new(105f, 302f), new(102f, 298f)), "100,300 105,280 102,260");
        ExpectText(Spots(new(100f, 300f), new(100f, 335f)), "100,300 100,335");
        size = new System.Numerics.Vector2(60f, 20.11f);
        ExpectText(Spots(new(100f, 300f), new(100f, 300f), new(100f, 300f)), "100,300 100,280 100,260");
    }
}
