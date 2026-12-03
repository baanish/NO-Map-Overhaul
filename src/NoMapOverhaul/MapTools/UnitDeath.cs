using System;
using NoMapOverhaul.MapTools.BearingRange;
using NoMapOverhaul.MapTools.Circle;
using NoMapOverhaul.MapTools.Text;

namespace NoMapOverhaul.MapTools;

/// <summary>
/// What a destroyed unit takes with it: every bearing and range arrow with either end on it, every circle centred on
/// it, and every note on it. A waypoint route isn't on one unit, so it keeps a destroyed unit's waypoint, reading
/// <c>lost</c>, and the rest of the route stays flyable. A unit that only leaves (a returned sortie, a player who
/// disconnects) or drops out of sight takes nothing, and its drawings read <c>lost</c> as before.
/// </summary>
public static class UnitDeath
{
    /// <summary>Forgets the unit's drawings from the store and its undo history (<see cref="ShapeStore.ForgetAll"/>).</summary>
    public static int ForgetDrawings(ShapeStore store, uint unitId) => store.ForgetAll(shape => TakesShape(shape, id => id == unitId));

    public static bool TakesShape(MapShape shape, Func<uint, bool> killed)
    {
        bool On(MapPoint point) => point.IsAnchored && killed(point.UnitId);
        return shape switch
        {
            BearingRangeShape bearing => On(bearing.From) || On(bearing.To),
            CircleShape circle => On(circle.Center),
            TextNote note => On(note.At),
            _ => false,
        };
    }
}
