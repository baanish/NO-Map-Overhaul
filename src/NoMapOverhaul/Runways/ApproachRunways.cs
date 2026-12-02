using System.Collections.Generic;
using NoMapOverhaul.MapTools.Runway;
using FlatVector = System.Numerics.Vector2;

namespace NoMapOverhaul.Runways;

/// <summary>
/// The runways the approach line can come off, re-read on every map refresh: every friendly landing runway, carrier
/// decks included, and the end the player targeted with the Runway tool. The target holds the game's runway rather
/// than a place in the list, so it outlives the list being rebuilt. It goes for good once its runway is missing from a
/// refresh, which is when its airbase is lost or the mission ends, so recapturing the airbase doesn't bring it back.
/// Its pattern side starts at <see cref="ApproachPattern.DefaultLeft"/> each time an end is targeted, and the tool
/// can flip it.
/// <para>
/// With Show map tools off, the target and the hover mark are held back rather than dropped: the nearest runway shows
/// as if nothing were targeted, since the tool that clears the target is hidden, and the target comes back with it.
/// </para>
/// </summary>
internal sealed class ApproachRunways : IRunwayTarget
{
    private readonly List<Airbase.Runway> _runways = new();
    private readonly List<RunwayLine> _lines = new();
    private Airbase.Runway? _targeted;
    private bool _targetedReverse;
    private ApproachChoice? _hovered;
    private bool _targetedOnShip;

    public IReadOnlyList<Airbase.Runway> Runways => _runways;

    public IReadOnlyList<RunwayLine> Lines => _lines;

    /// <summary>False while Show map tools is off, which holds the target and the hover mark back.</summary>
    public bool ToolsShown { get; set; } = true;

    public ApproachChoice? Targeted
    {
        get
        {
            var index = _targeted == null || !ToolsShown ? -1 : _runways.IndexOf(_targeted);
            return index < 0 ? null : new ApproachChoice(index, _targetedReverse);
        }
    }

    public bool PatternLeft { get; set; } = true;

    /// <summary>True when the targeted end is a carrier's deck.</summary>
    public bool TargetedOnShip => _targetedOnShip && Targeted is not null;

    /// <summary>The end under the Runway tool's cursor, as of this frame's list.</summary>
    public Airbase.Runway.RunwayUsage? Hovered =>
        ToolsShown && _hovered is { } end && end.RunwayIndex < _runways.Count ? new Airbase.Runway.RunwayUsage(_runways[end.RunwayIndex], end.Reverse) : null;

    public void Target(ApproachChoice? end)
    {
        _targeted = end is { } targeted ? _runways[targeted.RunwayIndex] : null;
        _targetedReverse = end is { Reverse: true };
        if (_targeted != null)
        {
            var ship = _targeted.airbase != null && _targeted.airbase.TryGetAttachedUnit(out var unit) && unit != null ? unit.definition?.jsonKey : null;
            _targetedOnShip = ship != null;
            var side = ship == null ? RunwayMapOverlay.ParallelSide(_targeted) : string.Empty;
            PatternLeft = ApproachPattern.DefaultLeft(ship, _targetedReverse ? RunwayNames.Mirrored(side) : side);
        }
    }

    public void Hover(ApproachChoice? end) => _hovered = end;

    public void Clear()
    {
        _runways.Clear();
        _lines.Clear();
    }

    public void Add(Airbase.Runway runway)
    {
        _runways.Add(runway);
        _lines.Add(new RunwayLine(Flat(runway.Start), Flat(runway.End), runway.Reversable));
    }

    /// <summary>Once every runway of this refresh is added: drops a target whose runway isn't among them.</summary>
    public void DropMissingTarget()
    {
        if (_targeted != null && !_runways.Contains(_targeted))
        {
            _targeted = null;
        }
    }

    private static FlatVector Flat(UnityEngine.Transform transform)
    {
        var global = transform.GlobalPosition();
        return new FlatVector(global.x, global.z);
    }
}
