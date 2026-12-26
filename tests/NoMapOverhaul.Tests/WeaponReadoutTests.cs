using System;
using System.Collections.Generic;
using System.Numerics;
using NoMapOverhaul.Hud;
using NoMapOverhaul.Tracking;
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
        ("target and weapon times use the last fix until the target is seen again", LiveTrack),
        ("old moving fixes stop at 30 seconds or sea level and keep their time", OldTrack),
        ("the missile fallback needs closure and a reachable time", MissileClosure),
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
        var motion = new TrackMotion();
        var known = Vector3.UnitZ * 6000f;
        var inbound = -Vector3.UnitZ * 100f;
        var turned = Vector3.UnitX * 200f;
        var live = motion.Read(known, 0, 3.9f, inbound);
        Expect(!live.Stale, "live through the observation window");
        ExpectText(FormationReadout.EtaLine(live.RelativeTo(default, Vector3.UnitZ * 200f)), "ETA 0:20");
        var stale = motion.Read(known, 0, 4f, turned);
        Expect(stale.Stale && stale.Position == known && stale.Velocity == inbound, "the first stale frame ignores a turn");
        var later = motion.Read(known, 0, 7f, turned);
        Expect(later.Stale && later.Position.Z == 5700f && later.Position.X == 0f, "advance from the last fix, not the last spot");
        ExpectText(FormationReadout.EtaLine(later.RelativeTo(default, Vector3.UnitZ * 200f)), "ETA 0:19");
        ExpectText(WeaponReadout.TimeToImpact(later.MissileSeconds(default, Vector3.UnitZ * 500f)), "TTI 10s");
        var found = motion.Read(known, 8, 8, turned);
        Expect(!found.Stale && found.Velocity == turned, "reacquired");
        ExpectText(FormationReadout.EtaLine(found.RelativeTo(default, Vector3.UnitZ * 200f)), "ETA 0:30");
    }

    private static void OldTrack()
    {
        var motion = new TrackMotion();
        var known = new Vector3(0f, 100f, 2000f);
        Expect(motion.Read(known, 0, 50, default).Position == known, "first selected when stale");
        motion.Read(known, 60, 60, Vector3.UnitZ * 100f);
        Expect(motion.Read(known, 60, 94, default).Position.Z == 5000f, "30 seconds of drift");
        var held = motion.Read(known, 60, 160, default);
        Expect(held.Stale && held.Position.Z == 5000f && held.Velocity == Vector3.Zero, "hold the endpoint");
        ExpectText(FormationReadout.EtaLine(held.RelativeTo(Vector3.UnitY * 100f, Vector3.UnitZ * 200f)), "ETA 0:25");
        Expect(motion.Read(known, 100, 106, default).Position == known, "a new sighting invalidates older motion");
        motion.Read(known, 110, 110, new Vector3(50f, -100f, 0f));
        var sea = motion.Read(known, 110, 116, default);
        Expect(sea.Stale && sea.Position == new Vector3(50f, 0f, 2000f) && sea.Velocity == Vector3.Zero, "hold at sea level");
        motion.Read(known, 120, 120, default);
        Expect(motion.Read(known, 120, 300, default).Position == known, "stationary");
    }

    private static void MissileClosure()
    {
        var fix = new TrackEstimate(Vector3.UnitZ * 1000f, Vector3.Zero, true);
        Expect(float.IsNaN(fix.MissileSeconds(default, default)), "stationary");
        Expect(float.IsNaN(fix.MissileSeconds(default, -Vector3.UnitZ)), "opening");
        Expect(float.IsNaN(fix.MissileSeconds(default, Vector3.UnitZ)), "beyond the flight model");
        Expect(fix.MissileSeconds(default, Vector3.UnitZ * 100) == 10f, "closing");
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
