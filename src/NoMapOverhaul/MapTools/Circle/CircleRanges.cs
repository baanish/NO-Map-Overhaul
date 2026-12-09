using System;
using NoMapOverhaul.MapTools.Text;

namespace NoMapOverhaul.MapTools.Circle;

public readonly struct CircleRanges
{
    public CircleRanges(string unitName, float weapon, float detection)
    {
        UnitName = ShortUnitName(unitName);
        Weapon = weapon;
        Detection = detection;
    }

    public string? UnitName { get; }

    internal float Weapon { get; }

    private float Detection { get; }

    // Match the authored outer rim at half the ring rect's width, not the configured range.
    internal static float GradientEdgeRadius(float iconDiameter, float mapUnitsPerMeter) =>
        iconDiameter / (2f * mapUnitsPerMeter);

    internal static string ShortUnitName(string name)
    {
        var classAt = name.IndexOf(" Class ", StringComparison.Ordinal);
        var space = name.IndexOf(' ');
        if (classAt > 0)
        {
            name = name.Substring(0, classAt);
        }
        else if (name == "AeroSentry SPAAG")
        {
            name = "SPAAG";
        }
        else if (space > 0 && name[0] is >= 'A' and <= 'Z')
        {
            var designation = true;
            for (var i = 1; i < space; i++)
            {
                designation &= name[i] is >= 'A' and <= 'Z' or >= '0' and <= '9' or '-' or '/';
            }

            if (designation)
            {
                var suffix = name.Substring(space + 1);
                name = suffix switch
                {
                    "Emplacement" => name.Substring(0, space),
                    "AA" or "AT" or "APC" or "IFV" or "Fire Control" or "Flatbed" or "Fuel Tanker" or "Tractor" => name,
                    _ => suffix
                };
            }
        }

        return TextTool.IsPlaceable(name) ? name : "Unit";
    }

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
