using System.Collections.Generic;

namespace NoMapOverhaul.Hud;

/// <summary>
/// Which units supply ammunition or fuel. An ammo source carries a <c>Rearmer</c> on the unit itself, where the game
/// looks for one (<c>HUDUnitMarker</c>, <c>Unit.RpcUpdateRearmerCapacity</c>): munitions trucks, ammunition bunkers and
/// dumps, munitions containers and pallets, and warships. Its <c>Capacity</c> is the mass of ammunition it holds, sent
/// to every client when it changes. A fuel source carries a <c>Refueler</c>, often on a child such as a fuel truck's
/// cistern or a ship's resupply point: fuel trucks, fuel tanks, fuel containers, and warships. It refuels friendly
/// aircraft within its range every few seconds without limit, so fuel has no amount to show. The answer is kept per
/// unit, so each unit's components are looked up once.
/// </summary>
internal static class SupplySources
{
    /// <summary>Past this many units remembered, the oldest mission's are dropped by starting over.</summary>
    private const int MaxRemembered = 4096;

    private static readonly Dictionary<Unit, (Rearmer? Ammo, bool Fuel)> Known = new();

    public static (Rearmer? Ammo, bool Fuel) Of(Unit unit)
    {
        if (Known.TryGetValue(unit, out var source))
        {
            return source;
        }

        if (Known.Count >= MaxRemembered)
        {
            Known.Clear();
        }

        source = (unit.TryGetComponent<Rearmer>(out var rearmer) ? rearmer : null, unit.GetComponentInChildren<Refueler>(true) != null);
        Known[unit] = source;
        return source;
    }

    /// <summary>
    /// The glyph a unit's map icon takes: ammo for a unit that supplies both, since only ammo can run out. Ships keep
    /// their own icon: a carrier's marks its deck, and every warship with a resupply point is a source of both.
    /// </summary>
    public static SupplyKind? MapKind(Unit unit)
    {
        if (unit is Ship)
        {
            return null;
        }

        var (ammo, fuel) = Of(unit);
        return ammo != null ? SupplyKind.Ammo : fuel ? SupplyKind.Fuel : null;
    }
}
