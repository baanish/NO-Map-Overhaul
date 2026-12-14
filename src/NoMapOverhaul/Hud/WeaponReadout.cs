using System;
using System.Collections.Generic;
using System.Globalization;

namespace NoMapOverhaul.Hud;

internal enum WeaponTimer
{
    None,
    Bomb,
    Missile,
}

internal static class WeaponReadout
{
    /// <summary>The pre-launch estimate's label, beside the target: <c>TOF ~23s</c>.</summary>
    public const string EstimateLabel = "TOF";

    /// <summary>The label beside a fired missile's HUD icon: <c>TTI 18s</c>.</summary>
    public const string InFlightLabel = "TTI";

    /// <summary>The timer beside one target: a loaded bomb's fall time, or a loaded missile's estimate. An empty station shows none.</summary>
    public static WeaponTimer Select(int targets, bool bomb, bool missile, int ammo)
    {
        if (targets != 1 || ammo <= 0)
        {
            return WeaponTimer.None;
        }

        return bomb ? WeaponTimer.Bomb : missile ? WeaponTimer.Missile : WeaponTimer.None;
    }

    /// <summary>The bombing HUD's fall time to one decimal place: <c>BOMB 12.3s</c>.</summary>
    public static string FallTime(float seconds) =>
        !float.IsFinite(seconds) || seconds < 0f ? "" : "BOMB " + seconds.ToString("F1", CultureInfo.InvariantCulture) + "s";

    /// <summary>
    /// Whether a target this far away is inside the missile HUD's launch range: from its MIN, inside which it reads TOO
    /// CLOSE, to its MAX, past which it reads OUT OF RANGE. The estimate stays blank outside it, so it never times a shot
    /// the game itself calls off.
    /// </summary>
    public static bool InLaunchRange(float range, float minRange, float maxRange) => range >= minRange && range <= maxRange;

    /// <summary>
    /// Whether the line needs the target tracked live. A bomb's fall time and a fired missile's time count down to where
    /// the target is now, so they blank once the track goes stale. The estimate for a missile not yet fired times a shot at
    /// the target's last known position, live or not, taking it as stationary: a ship or a building is still about there.
    /// </summary>
    public static bool NeedsLiveTrack(WeaponTimer timer, bool missileInFlight) => timer == WeaponTimer.Bomb || missileInFlight;

    /// <summary>
    /// A fired missile's time to its target: the estimate it was fired on, counted down by the time it has flown, so the
    /// label starts at the TOF the shot was taken on and runs down a second a second. The map's time, the distance over the
    /// speed toward the target, reads about twice the real time while a lofting missile climbs and is still accelerating,
    /// so it stands in only for a launch the estimate left blank, or once the estimate has run out with the missile still
    /// flying (a target that turned away).
    /// </summary>
    public static float InFlightSeconds(float? predictedAtLaunch, float flown, float mapSeconds) =>
        predictedAtLaunch is { } predicted && predicted - flown > 0f ? predicted - flown : mapSeconds;

    /// <summary>
    /// Which of the player's missiles in flight get a TTI label, given their types newest first: with one type in the air,
    /// its two newest; with several, the newest of each type, so a salvo of mixed missiles shows one time per type to line
    /// them up. Fills <paramref name="picked"/> with indices into <paramref name="typesNewestFirst"/>.
    /// </summary>
    public static void PickLabelled<T>(IReadOnlyList<T> typesNewestFirst, List<int> picked) where T : class
    {
        picked.Clear();
        var oneType = true;
        for (var i = 1; i < typesNewestFirst.Count && oneType; i++)
        {
            oneType = ReferenceEquals(typesNewestFirst[i], typesNewestFirst[0]);
        }

        for (var i = 0; i < typesNewestFirst.Count; i++)
        {
            if (oneType ? i < SameTypeLabels : FirstOfType(typesNewestFirst, i))
            {
                picked.Add(i);
            }
        }
    }

    /// <summary>How many missiles get a label while they are all of one type.</summary>
    public const int SameTypeLabels = 2;

    private static bool FirstOfType<T>(IReadOnlyList<T> types, int index) where T : class
    {
        for (var i = 0; i < index; i++)
        {
            if (ReferenceEquals(types[i], types[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The estimate for a missile not yet fired, whole seconds after a "~": <c>TOF ~23s</c>.</summary>
    public static string Estimate(float seconds) => Seconds(EstimateLabel + " ~", seconds);

    /// <summary>A fired missile's time to its target in whole seconds, small enough to sit by its HUD icon: <c>TTI 18s</c>.</summary>
    public static string TimeToImpact(float seconds) => Seconds(InFlightLabel + " ", seconds);

    private static string Seconds(string prefix, float seconds) =>
        !float.IsFinite(seconds) || seconds < 0f ? "" : prefix + ((int)MathF.Round(seconds)).ToString(CultureInfo.InvariantCulture) + "s";
}
