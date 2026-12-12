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
}
