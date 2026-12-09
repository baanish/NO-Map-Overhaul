using System;

namespace NoMapOverhaul.MapTools.Circle;

public readonly struct CircleRanges
{
    public CircleRanges(string unitName, float weapon, float detection)
    {
        UnitName = unitName;
        Weapon = weapon;
        Detection = detection;
    }

    public string? UnitName { get; }

    private float Weapon { get; }

    private float Detection { get; }

    internal float Largest => Math.Max(Weapon, Detection);

    internal float? Snap(float radius, bool free)
    {
        if (free)
        {
            return null;
        }

        var weaponGap = Math.Abs(radius - Weapon);
        var detectionGap = Math.Abs(radius - Detection);
        var nearWeapon = Weapon > 0f && weaponGap <= Weapon * 0.1f;
        var nearDetection = Detection > 0f && detectionGap <= Detection * 0.1f;
        return nearWeapon && (!nearDetection || weaponGap <= detectionGap) ? Weapon
            : nearDetection ? Detection : null;
    }
}
