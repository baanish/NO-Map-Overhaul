using System.Collections.Generic;

namespace NoMapOverhaul.MapTools.Waypoint;

/// <summary>
/// Which teammate's shared route the Waypoint tool flies while the player has none of their own: the one sent or
/// changed last, so a lead who replans takes the flight with them. A route that only repeats in a heartbeat keeps its
/// object (<see cref="NoMapOverhaul.Sharing.ReceivedDrawings"/>), so it doesn't count as changed. Blocked teammates'
/// drawings never reach the received list, so their routes are never picked.
/// </summary>
public sealed class TeammateRoutes
{
    /// <summary>Numbers each route in the order sent or changed; the received list stays in the order its senders first sent.</summary>
    private Dictionary<WaypointRoute, int> _seen = new();
    private Dictionary<WaypointRoute, int> _next = new();
    private int _changes;

    public WaypointRoute? Current { get; private set; }

    /// <summary>Call when the received drawings on the map change; they hold every teammate's route.</summary>
    public void Update(IReadOnlyList<MapShape> received)
    {
        Current = null;
        var latest = 0;
        _next.Clear();
        for (var i = 0; i < received.Count; i++)
        {
            if (received[i] is not WaypointRoute route)
            {
                continue;
            }

            if (!_seen.TryGetValue(route, out var change))
            {
                change = ++_changes;
            }

            _next[route] = change;
            if (change > latest)
            {
                (Current, latest) = (route, change);
            }
        }

        (_seen, _next) = (_next, _seen);
    }
}
