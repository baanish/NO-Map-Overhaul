using NoMapOverhaul.Hud;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class WeaponReadoutTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("weapon ETA needs one target and a bomb or missile station", Selection),
        ("the last bomb leaves no fall time, but the last missile can still be in flight", EmptyStation),
        ("weapon ETA labels distinguish fall time from time remaining and show tenths of a second", Labels),
        ("the missile estimate needs the target inside the HUD's MIN to MAX range", LaunchRange),
        ("the missile estimate uses a stale track's last known position; fall and flight times need a live track", LiveTrack),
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
        Expect(WeaponReadout.Select(1, false, true, 0) == WeaponTimer.Missile, "last missile in flight");
    }

    private static void Labels()
    {
        ExpectText(WeaponReadout.Line(WeaponTimer.Bomb, 12.34f), "BOMB 12.3s");
        ExpectText(WeaponReadout.Line(WeaponTimer.Missile, 8.36f), "MSL 8.4s");
        ExpectText(WeaponReadout.Line(WeaponTimer.Missile, 60f), "MSL 60.0s");
        ExpectText(WeaponReadout.Line(WeaponTimer.Bomb, -1f), "");
        ExpectText(WeaponReadout.Line(WeaponTimer.None, 0f), "");
        ExpectText(WeaponReadout.Estimate(22.6f), "MSL ~23s");
        ExpectText(WeaponReadout.Estimate(float.NaN), "");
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
}
