using System;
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
    public static WeaponTimer Select(int targets, bool bomb, bool missile, int ammo)
    {
        if (targets != 1)
        {
            return WeaponTimer.None;
        }

        if (bomb)
        {
            return ammo > 0 ? WeaponTimer.Bomb : WeaponTimer.None;
        }

        return missile ? WeaponTimer.Missile : WeaponTimer.None;
    }

    public static string Line(WeaponTimer timer, float seconds)
    {
        if (timer == WeaponTimer.None || !float.IsFinite(seconds) || seconds < 0f)
        {
            return "";
        }

        return (timer == WeaponTimer.Bomb ? "BOMB " : "MSL ") + seconds.ToString("F1", CultureInfo.InvariantCulture) + "s";
    }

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

    /// <summary>The estimate for a missile not yet fired, whole seconds after a "~": <c>MSL ~23s</c>.</summary>
    public static string Estimate(float seconds) =>
        !float.IsFinite(seconds) || seconds < 0f ? "" : "MSL ~" + ((int)MathF.Round(seconds)).ToString(CultureInfo.InvariantCulture) + "s";
}
