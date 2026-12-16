using System.Collections.Generic;
using BepInEx.Logging;
using HarmonyLib;

namespace NoMapOverhaul.Hud;

/// <summary>
/// Gives friendly ammo and fuel sources the supply glyphs on the map in place of their own icons. Each unit's map icon is
/// one <c>UnitMapIcon</c> whose image takes the unit's sprite once, in <c>SetIcon</c>, and the minimap is the same
/// map moved to the corner, so swapping the sprite there covers both, keeps the game's click, tooltip and colour, and
/// costs nothing per frame. The glyph keeps a fixed size and stays upright: a depot's icon otherwise stretches to the
/// building's footprint and a truck's turns with its heading, so both are switched off while the glyph shows and put
/// back with the unit's own sprite when it goes. A captured depot changes side through the icon's faction handler,
/// which is patched too.
/// </summary>
internal static class SupplyMapGlyphs
{
    /// <summary>The glyph's size as a percentage of a unit icon of size 1, before the game's icon size option: the Map / Supply Sources Icon size setting's default.</summary>
    public const int DefaultSizePercent = 60;

    private static readonly AccessTools.FieldRef<UnitMapIcon, bool>? ScaleRef = FieldRef<bool>("scale");
    private static readonly AccessTools.FieldRef<UnitMapIcon, bool>? OrientRef = FieldRef<bool>("orient");
    private static readonly AccessTools.FieldRef<UnitMapIcon, float>? SizeFactorRef = FieldRef<float>("unitSizeFactor");

    /// <summary>Each swapped icon's own footprint scaling, orientation and size factor, put back when it loses the glyph.</summary>
    private static readonly Dictionary<UnitMapIcon, (bool Scale, bool Orient, float SizeFactor)> Swapped = new();

    private static readonly Harmony Harmony = new(Plugin.PluginGuid + ".supply-glyphs");
    private static ManualLogSource? _logger;
    private static bool _on;
    private static float _size;

    public static void Apply(ManualLogSource logger)
    {
        var setIcon = AccessTools.Method(typeof(UnitMapIcon), nameof(UnitMapIcon.SetIcon));
        var factionChanged = AccessTools.Method(typeof(UnitMapIcon), "UnitMapIcon_OnFactionChanged");
        if (setIcon == null || factionChanged == null || ScaleRef == null || OrientRef == null || SizeFactorRef == null)
        {
            logger.LogWarning("UnitMapIcon has changed in this game version: no supply glyphs on the map.");
            return;
        }

        _logger = logger;
        var postfix = new HarmonyMethod(typeof(SupplyMapGlyphs), nameof(AfterIconChange));
        Harmony.Patch(setIcon, postfix: postfix);
        Harmony.Patch(factionChanged, postfix: postfix);
    }

    public static void Remove()
    {
        Sync(false, _size);
        Harmony.UnpatchSelf();
        _logger = null;
    }

    /// <summary>Called every frame with whether glyphs should show and their size against a unit icon of size 1; walks the map's icons only when either changes.</summary>
    public static void Sync(bool on, float size)
    {
        if ((on == _on && size == _size) || _logger == null)
        {
            return;
        }

        _on = on;
        _size = size;
        var map = SceneSingleton<DynamicMap>.i;
        if (map != null)
        {
            foreach (var icon in map.mapIcons)
            {
                if (icon is UnitMapIcon unitIcon && unitIcon != null)
                {
                    Refresh(unitIcon);
                }
            }
        }

        if (!on)
        {
            Swapped.Clear();
        }
    }

    private static void AfterIconChange(UnitMapIcon __instance)
    {
        try
        {
            Refresh(__instance);
        }
        catch (System.Exception exception)
        {
            _logger?.LogError($"Couldn't change a supply source's map icon. {exception}");
        }
    }

    private static void Refresh(UnitMapIcon icon)
    {
        var unit = icon.unit;
        var kind = _on && unit != null && !unit.disabled && unit.NetworkHQ != null &&
                   DynamicMap.GetFactionMode(unit.NetworkHQ) == FactionMode.Friendly
            ? SupplySources.MapKind(unit)
            : null;
        var swapped = Swapped.TryGetValue(icon, out var own);
        if (kind is { } glyph)
        {
            if (!swapped)
            {
                if (Swapped.Count >= MaxSwapped)
                {
                    PruneDestroyed();
                }

                Swapped[icon] = (ScaleRef!(icon), OrientRef!(icon), SizeFactorRef!(icon));
            }

            icon.iconImage.sprite = SupplyGlyphs.For(glyph, forMap: true);
            ScaleRef!(icon) = false;
            OrientRef!(icon) = false;
            SizeFactorRef!(icon) = _size / UnityEngine.Mathf.Max(unit!.definition.mapIconSize, 0.01f);
        }
        else if (swapped)
        {
            Swapped.Remove(icon);
            ScaleRef!(icon) = own.Scale;
            OrientRef!(icon) = own.Orient;
            SizeFactorRef!(icon) = own.SizeFactor;
            if (unit != null)
            {
                icon.iconImage.sprite = unit.definition.mapIcon;
            }
        }
    }

    /// <summary>A new mission destroys the old icons without telling the patch, so their entries go once this many pile up.</summary>
    private const int MaxSwapped = 512;

    private static readonly List<UnitMapIcon> Dead = new();

    private static void PruneDestroyed()
    {
        foreach (var icon in Swapped.Keys)
        {
            if (icon == null)
            {
                Dead.Add(icon!);
            }
        }

        foreach (var icon in Dead)
        {
            Swapped.Remove(icon);
        }

        Dead.Clear();
    }

    private static AccessTools.FieldRef<UnitMapIcon, T>? FieldRef<T>(string name) =>
        AccessTools.DeclaredField(typeof(UnitMapIcon), name) is { } field && field.FieldType == typeof(T)
            ? AccessTools.FieldRefAccess<UnitMapIcon, T>(field)
            : null;
}
