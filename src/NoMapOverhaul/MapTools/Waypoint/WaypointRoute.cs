using System.Collections.Generic;
using System.Globalization;
using System.Numerics;

namespace NoMapOverhaul.MapTools.Waypoint;

/// <summary>One stop on the route. <see cref="Elevation"/> is the ground height under a fixed point, for its 3D label; an anchored point uses its unit's altitude instead.</summary>
public readonly struct RouteWaypoint
{
    public RouteWaypoint(MapPoint point, float elevation)
    {
        Point = point;
        Elevation = elevation;
    }

    public MapPoint Point { get; }

    public float Elevation { get; }
}

/// <summary>
/// The planned route: numbered waypoints in flying order, joined by one line, each on the game's own waypoint marker.
/// A <see cref="Shared"/> route goes to the broadcast channel, where each teammate flies it as their own; any other
/// route never leaves this map.
/// The whole route is one shape, so adding a waypoint is a <see cref="ShapeStore.Replace"/> that undo takes back, and
/// the eraser takes the whole route. Which waypoints are already flown isn't stored here: <see cref="RouteProgress"/>
/// keeps that, since undo must not un-fly a waypoint.
/// </summary>
public sealed class WaypointRoute : MapShape
{
    /// <summary>
    /// The most waypoints the tool adds. The store's caps count the route as one shape of no points, and each added
    /// waypoint rebuilds every marker and label, so this bound is the route's own.
    /// </summary>
    public const int MaxWaypoints = 50;

    private static readonly List<string> NumberTexts = new();
    private static readonly List<string> LostTexts = new();

    private readonly RouteWaypoint[] _waypoints;
    private readonly List<Vector2> _line;
    private readonly bool[] _lost;

    public WaypointRoute(ShapeColor color, RouteWaypoint first, bool shared = false)
        : this(color, new[] { first }, shared)
    {
    }

    /// <summary>
    /// A teammate's route, every waypoint at once: adding them one by one copies the route each time. Shared, since only
    /// shared routes are sent.
    /// </summary>
    public static WaypointRoute Of(ShapeColor color, RouteWaypoint[] waypoints)
    {
        if (waypoints.Length is < 1 or > MaxWaypoints)
        {
            throw new System.ArgumentOutOfRangeException(nameof(waypoints));
        }

        return new WaypointRoute(color, waypoints, true);
    }

    private WaypointRoute(ShapeColor color, RouteWaypoint[] waypoints, bool shared)
        : base(color)
    {
        _waypoints = waypoints;
        Shared = shared;
        _line = new List<Vector2>(waypoints.Length);
        _lost = new bool[waypoints.Length];
    }

    /// <summary>
    /// Sent to the broadcast channel for teammates to fly. Not part of the wire format: a route only travels when shared,
    /// so every route a teammate sends reads back as shared.
    /// </summary>
    public bool Shared { get; }

    internal object? ReceivedIdentity { get; set; }

    public int Count => _waypoints.Length;

    public bool IsFull => Count >= MaxWaypoints;

    public RouteWaypoint this[int index] => _waypoints[index];

    /// <summary>
    /// A copy with one more waypoint at the end, in the same colour, shared if this route is or <paramref name="share"/>
    /// asks: a route never goes back to personal, so a teammate flying it doesn't lose it to a click without Shift.
    /// </summary>
    public WaypointRoute With(RouteWaypoint waypoint, bool share = false)
    {
        var waypoints = new RouteWaypoint[_waypoints.Length + 1];
        _waypoints.CopyTo(waypoints, 0);
        waypoints[_waypoints.Length] = waypoint;
        return new WaypointRoute(Color, waypoints, Shared || share);
    }

    /// <summary>
    /// A copy without the waypoints <paramref name="drop"/> picks, the rest joined up in order and numbered again; this
    /// route when it picks none, and null when it picks every one.
    /// </summary>
    public WaypointRoute? Without(System.Func<MapPoint, bool> drop)
    {
        var kept = System.Array.FindAll(_waypoints, waypoint => !drop(waypoint.Point));
        return kept.Length == _waypoints.Length ? this : kept.Length == 0 ? null : new WaypointRoute(Color, kept, Shared);
    }

    /// <summary>The same colour and the same waypoints in the same order.</summary>
    public bool SameWaypoints(WaypointRoute other)
    {
        if (other.Color != Color || other.Count != Count)
        {
            return false;
        }

        for (var i = 0; i < Count; i++)
        {
            if (!other._waypoints[i].Point.Equals(_waypoints[i].Point) || other._waypoints[i].Elevation != _waypoints[i].Elevation)
            {
                return false;
            }
        }

        return true;
    }

    public override MapShape WithColor(ShapeColor color) => new WaypointRoute(color, _waypoints, Shared);

    /// <summary>Each number sits diagonally off its marker; the layout picks which corner.</summary>
    public override void Draw(IMapCanvas canvas)
    {
        _line.Clear();
        for (var i = 0; i < _waypoints.Length; i++)
        {
            _lost[i] = !canvas.TryResolve(_waypoints[i].Point, out var position);
            _line.Add(position);
        }

        if (_line.Count > 1)
        {
            canvas.Polyline(_line, Color);
        }

        for (var i = 0; i < _line.Count; i++)
        {
            canvas.Marker(_line[i], Color);
            canvas.Label(LabelAnchor.Waypoint(_line[i]), Number(i, _lost[i]), Color);
        }
    }

    /// <summary>"3", or "3 lost" for a waypoint on a unit no longer tracked or gone without a kill. Built the first time a number is drawn, then shared by every route.</summary>
    private static string Number(int index, bool lost)
    {
        var texts = lost ? LostTexts : NumberTexts;
        while (texts.Count <= index)
        {
            var number = (texts.Count + 1).ToString(CultureInfo.InvariantCulture);
            texts.Add(lost ? number + " lost" : number);
        }

        return texts[index];
    }
}
