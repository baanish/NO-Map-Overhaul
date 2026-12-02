using System.Collections.Generic;
using System.Globalization;

namespace NoMapOverhaul.MapTools.Track;

/// <summary>The game side of the Track tool: which aircraft may be tracked, what is known about them, and the settings.</summary>
public interface ITrackSource
{
    /// <summary>Seconds of game time, for the data blocks' refresh and the climb trend.</summary>
    float Time { get; }

    /// <summary>The most tracks at once: the MaxTracks setting.</summary>
    int MaxTracks { get; }

    /// <summary>Whether tracks show on the map being shown: always on the full map, on the minimap per its setting.</summary>
    bool Shown { get; }

    /// <summary>
    /// The aircraft while it may be tracked: in the game, an aircraft, and on the player's side, or any aircraft while
    /// the player has no side, as the game's map shows every unit then. False for anything else.
    /// </summary>
    bool TryRead(uint unitId, out AircraftReading reading);

    /// <summary>The player's side's airbases that tracks give their range from. Rebuilt on each call.</summary>
    IReadOnlyList<AirbaseFix> Airbases();
}

/// <summary>
/// Air traffic control tracks: click a friendly aircraft to put a track on it, a ring round its icon and a data block
/// beside it on a leader, and click it again to drop the track. The block follows the aircraft and refreshes once a
/// second, like a radar sweep (see <see cref="TrackBlock"/>). A track goes when its aircraft dies, lands and despawns,
/// or leaves the player's side, and every track goes on a new mission or a change of team. Tracks are the player's
/// own: not shared, erased, or undone, and drawn in the colour picked when they were placed.
/// </summary>
public sealed class TrackTool : MapTool
{
    /// <summary>How often a data block is rebuilt, in seconds.</summary>
    public const float RefreshSeconds = 1f;

    private const string IdleStatus = "Click a friendly aircraft to track it. Click it again to drop it.";
    private const string NotAircraftStatus = "Only friendly aircraft can be tracked.";
    private const string FullStatus = "Track limit reached. Click a tracked aircraft to drop it.";

    private readonly ITrackSource _source;
    private readonly TrackStore _tracks = new();
    private string _status = IdleStatus;
    private bool _warning;
    private bool _shown = true;
    private string _counter = string.Empty;
    private (int Count, int Max) _counterKey = (-1, -1);

    public TrackTool(IMapToolContext context, ITrackSource source)
        : base(context)
    {
        _source = source;
    }

    public override string Name => "Track";

    public override string Status => _status;

    public override bool Warning => _warning;

    /// <summary>"3/10": aircraft tracked out of the most allowed.</summary>
    public override string Counter
    {
        get
        {
            var key = (_tracks.Count, _source.MaxTracks);
            if (key != _counterKey)
            {
                _counterKey = key;
                _counter = key.Count.ToString(CultureInfo.InvariantCulture) + "/" + key.MaxTracks.ToString(CultureInfo.InvariantCulture);
            }

            return _counter;
        }
    }

    public TrackStore Tracks => _tracks;

    public override void OnActivate() => SetStatus(IdleStatus, warning: false);

    public override void OnMissionStart() => ClearTracks();

    public override void OnTeamChange() => ClearTracks();

    public override void OnClick(MapPointer pointer)
    {
        if (pointer.Unit is not { } unit)
        {
            SetStatus(IdleStatus, warning: false);
            return;
        }

        if (_tracks.Remove(unit.UnitId))
        {
            SetStatus(IdleStatus, warning: false);
            InvalidateOverlay();
            return;
        }

        if (!_source.TryRead(unit.UnitId, out var reading))
        {
            SetStatus(NotAircraftStatus, warning: true);
            return;
        }

        var entry = new TrackEntry(unit.UnitId, Context.Color, unit.Position);
        if (!_tracks.TryAdd(entry, _source.MaxTracks))
        {
            SetStatus(FullStatus, warning: true);
            return;
        }

        entry.Refresh(reading, _source.Time, Context.Units, _source.Airbases());
        SetStatus(IdleStatus, warning: false);
        InvalidateOverlay();
    }

    /// <summary>
    /// Every frame, map open or not: drops tracks whose aircraft can no longer be tracked, and rebuilds each data block
    /// once <see cref="RefreshSeconds"/> have passed or the units changed. No allocations unless a block is rebuilt.
    /// </summary>
    public override void OnFrame(IWorldLabels labels)
    {
        var shown = _source.Shown;
        if (shown != _shown)
        {
            _shown = shown;
            InvalidateOverlay();
        }

        if (_tracks.Count == 0)
        {
            return;
        }

        var now = _source.Time;
        var units = Context.Units;
        IReadOnlyList<AirbaseFix>? airbases = null;
        for (var i = _tracks.Count - 1; i >= 0; i--)
        {
            var entry = _tracks.Entries[i];
            if (!_source.TryRead(entry.UnitId, out var reading))
            {
                _tracks.RemoveAt(i);
                InvalidateOverlay();
                continue;
            }

            if (now - entry.RefreshedAt >= RefreshSeconds || now < entry.RefreshedAt || units != entry.Units)
            {
                entry.Refresh(reading, now, units, airbases ??= _source.Airbases());
                InvalidateOverlay();
            }
        }
    }

    /// <summary>Each track's ring and data block. The block sits beside the ring on a leader (<see cref="LabelKind.Track"/>).</summary>
    public override void DrawOverlay(IMapCanvas canvas)
    {
        if (!_shown)
        {
            return;
        }

        var radius = MapCanvasMetrics.TrackRingRadius * canvas.MetersPerIconUnit;
        var entries = _tracks.Entries;
        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            canvas.TryResolve(new MapPoint(entry.Position, entry.UnitId), out var at);
            canvas.Circle(at, radius, entry.Color);
            canvas.Label(LabelAnchor.Track(at), entry.Text, entry.Color);
        }
    }

    private void ClearTracks()
    {
        _tracks.Clear();
        SetStatus(IdleStatus, warning: false);
        InvalidateOverlay();
    }

    private void SetStatus(string status, bool warning)
    {
        _status = status;
        _warning = warning;
    }
}
