using System;
using System.Collections.Generic;
using System.Numerics;
using NoMapOverhaul.Runways;

namespace NoMapOverhaul.MapTools.Runway;

/// <summary>The runway ends the Runway tool can target, and the target, kept by the plugin beside the game's runways.</summary>
public interface IRunwayTarget
{
    /// <summary>Every friendly landing runway, carrier decks included, as of the last map refresh.</summary>
    IReadOnlyList<RunwayLine> Lines { get; }

    /// <summary>The targeted end, as an index into <see cref="Lines"/>, or null.</summary>
    ApproachChoice? Targeted { get; }

    /// <summary>The side of the targeted end's traffic pattern: true for left. Targeting an end sets its usual side.</summary>
    bool PatternLeft { get; set; }

    /// <summary>Targets one end of <see cref="Lines"/>, or with null clears the target, so the nearest runway shows again.</summary>
    void Target(ApproachChoice? end);

    /// <summary>Marks the end a click would target, under the cursor, on the map; null takes the mark away.</summary>
    void Hover(ApproachChoice? end);
}

/// <summary>
/// Click near a runway end to target its threshold: the approach line and the traffic pattern then show for that end
/// alone, at any range, on both maps, and the HUD callout names it. Clicking the targeted end again, or Clear, goes
/// back to the nearest runway's line. A click picks the runway nearest the cursor and the end of it nearer the cursor,
/// the rule the line uses for the aircraft, so a one-way runway or a carrier deck always targets the end it's landed
/// on from. The end a click would target is marked on the map while the cursor is over it. While an end is targeted,
/// Left and Right put its pattern on that side. The target isn't a drawing: undo, Clear in the rail's actions, and
/// sharing leave it alone, and a new mission drops it.
/// </summary>
public sealed class RunwayTool : MapTool
{
    /// <summary>How far from a runway strip a click still picks it, in map icon units. Strips are at least 6 wide.</summary>
    public const float Reach = 12f;

    private const string IdleStatus = "Click a runway end to target it and show its approaches.";
    private const string TargetedStatus = "Left or Right sets the pattern side. Click the targeted end again, or Clear, to show the nearest runway.";
    private static readonly string[] TargetedOptions = { "Left", "Right", "Clear" };

    private readonly IRunwayTarget _target;
    private Vector2? _cursor;
    private ApproachChoice? _hovered;

    public RunwayTool(IMapToolContext context, IRunwayTarget target)
        : base(context) =>
        _target = target;

    public override string Name => "Runway";

    public override string Status => _target.Targeted is null ? IdleStatus : TargetedStatus;

    public override IReadOnlyList<string> Options => _target.Targeted is null ? Array.Empty<string>() : TargetedOptions;

    public override int PickedOption => _target.Targeted is null ? -1 : _target.PatternLeft ? 0 : 1;

    public override void OnOption(int index)
    {
        if (index == 2)
        {
            _target.Target(null);
            return;
        }

        _target.PatternLeft = index == 0;
    }

    public override void OnClick(MapPointer pointer)
    {
        if (EndAt(pointer.Position) is not { } end)
        {
            return;
        }

        _target.Target(Nullable.Equals(end, _target.Targeted) ? null : end);
    }

    public override void OnPointerMove(MapPointer pointer) => _cursor = pointer.Position;

    public override void OnPointerLeave() => _cursor = null;

    public override void OnDeactivate() => _cursor = null;

    public override void OnMissionStart() => _target.Target(null);

    /// <summary>Finds the end under the cursor every frame, since a carrier moves under a still cursor.</summary>
    public override void OnFrame(IWorldLabels labels)
    {
        var hovered = _cursor is { } cursor ? EndAt(cursor) : null;
        if (!Nullable.Equals(hovered, _hovered))
        {
            _hovered = hovered;
            _target.Hover(hovered);
        }
    }

    private ApproachChoice? EndAt(Vector2 position) => ApproachSelector.Select(_target.Lines, position, Reach * Context.MetersPerIconUnit);
}
