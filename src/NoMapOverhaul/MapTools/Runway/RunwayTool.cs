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

    /// <summary>True when the targeted end is a carrier's deck.</summary>
    bool TargetedOnShip { get; }

    /// <summary>On a targeted carrier deck, whether its orbit and turn in show instead of the circuit, and the way in leads onto the orbit. Targeting an end turns it off.</summary>
    bool Orbit { get; set; }

    /// <summary>The pilot's place in the landing queue, 1 to <see cref="ApproachPattern.SlotCount"/>, or past it while waiting for one (<see cref="LandingQueue"/>); later places turn base further out, or in the queue break later. Targeting an end goes back to 1.</summary>
    int Slot { get; set; }

    /// <summary>Targets one end of <see cref="Lines"/>, or with null clears the target, so the nearest runway shows again.</summary>
    void Target(ApproachChoice? end);

    /// <summary>Marks the end a click would target, under the cursor, on the map; null takes the mark away.</summary>
    void Hover(ApproachChoice? end);

    /// <summary>True in ATC mode, where a click sets its airbase's runway in use instead of the target.</summary>
    bool Atc { get; }

    /// <summary>Whether the end is the runway in use ATC set at its airbase.</summary>
    bool IsInUse(ApproachChoice end);

    /// <summary>Makes the end its airbase's runway in use, replacing the one before, or with false clears that airbase's.</summary>
    void SetInUse(ApproachChoice end, bool inUse);
}

/// <summary>
/// Click near a runway end to target its threshold: the approach line and the traffic pattern then show for that end
/// alone, at any range, on both maps, and the HUD callout names it. Clicking the targeted end again, or Clear, goes
/// back to the nearest runway's line, and so does a right click that would pick the targeted end. A click picks the
/// runway nearest the cursor and the end of it nearer the cursor, the rule the line uses for the aircraft, so a
/// one-way runway or a carrier deck always targets the end it's landed on from. The end a click would target is marked on the map while the cursor is over it. While an end is targeted,
/// Flip moves its pattern to the other side, and on a carrier's deck Orbit swaps the circuit for the ship's orbit and
/// leads the way in onto it, with Circuit swapping back. Slot steps through the places in line, each turning
/// base 10 s further out, so a flight lands in line. With Landing queue on, each breaks later instead. Only the circuit has a base turn to move, so Slot is hidden while
/// the orbit shows, and the place it held comes back with the circuit. The target isn't a drawing: undo, Clear in the
/// rail's actions, and sharing leave it alone, and a new mission drops it.
/// </summary>
public sealed class RunwayTool : MapTool
{
    /// <summary>How far from a runway strip a click still picks it, in map icon units. Strips are at least 6 wide.</summary>
    public const float Reach = 12f;

    private const string IdleStatus = "Click a runway end to target it and show its approaches.";
    private const string TargetedStatus = "Flip: other side. Slot: place in line, base 10 s later each. Clear: nearest runway.";
    private const string DeckStatus = "Flip: other side. Orbit: ship's orbit instead. Slot: place in line. Clear: nearest runway.";
    private const string AtcStatus = "ATC: click a runway end to put it in use at its airbase. Click it again or right click to clear.";
    private const string WaitingStatus = "Waiting in line for one of the 4 slots. Until you get one, hold at the circle.";
    private const string DeckOrbitStatus = "Flip: other side. Circuit: circuit instead. Clear: nearest runway.";
    private static readonly string[][] TargetedOptions = EachSlot(slot => new[] { "Flip", slot, "Clear" });
    private static readonly string[][] DeckOptions = EachSlot(slot => new[] { "Flip", "Orbit", slot, "Clear" });
    private static readonly string[] DeckOrbitOptions = { "Flip", "Circuit", "Clear" };
    private static readonly string[] PlacementOptions = { "Place", "Move" };
    private static readonly string[][] LandPlacement = EachSlot(slot => new[] { "Flip", slot, "Clear", "Place", "Move" });
    private static readonly string[][] DeckPlacement = EachSlot(slot => new[] { "Flip", "Orbit", slot, "Clear", "Place", "Move" });
    private static readonly string[] OrbitPlacement = { "Flip", "Circuit", "Clear", "Place", "Move" };
    private static readonly string[] SnapOn = { "Snap on", "Cancel" };
    private static readonly string[] SnapOff = { "Snap off", "Cancel" };
    private static readonly string[] Moving = { "Cancel" };

    private readonly IRunwayTarget _target;
    private Vector2? _cursor;
    private ApproachChoice? _hovered;
    private bool _enabled;
    private readonly Action<RunwayPlacement>? _roads;
    private bool _place, _move, _snap = true;
    private ForwardRunway? _moving;
    private RunwayPlacement? _placement;
    private Vector2 _down;
    private RunwayLine _preview;
    private float _startHeight;
    private string? _readout;

    public RunwayTool(IMapToolContext context, IRunwayTarget target)
        : base(context) =>
        _target = target;

    internal RunwayTool(IMapToolContext context, IRunwayTarget target, bool enabled, Action<RunwayPlacement> roads)
        : this(context, target)
    {
        _enabled = enabled;
        _roads = roads;
    }

    internal void AllowPlacement(bool enabled)
    {
        _enabled = enabled;
        if (!enabled && CapturesDrag) OnDeactivate();
    }

    public override string Name => "Runway";
    public override bool CapturesDrag => _place || _move;
    public override bool InProgress => CapturesDrag;
    public override MapShape? RedrawnShape => _moving;

    public override string Status =>
        _place ? "Drag from one threshold to the other. Grade is in the direction of the arrow." :
        _move ? "Drag one of your marked runways to move it." :
        _target.Atc ? AtcStatus : _target.Targeted is null ? IdleStatus : _target.Slot > ApproachPattern.SlotCount ? WaitingStatus : !_target.TargetedOnShip ? TargetedStatus : _target.Orbit ? DeckOrbitStatus : DeckStatus;

    /// <summary>
    /// Orbit and Circuit are one button whose label says what it does next, and Slot one that names the current place
    /// and steps to the next, so neither needs a picked state. Each combination is built once, since the strip compares
    /// its labels by reference every frame.
    /// </summary>
    public override IReadOnlyList<string> Options
    {
        get
        {
            if (_place) return _snap ? SnapOn : SnapOff;
            if (_move) return Moving;
            if (_target.Atc || _target.Targeted is null) return _enabled ? PlacementOptions : Array.Empty<string>();
            var place = Math.Min(_target.Slot, ApproachPattern.SlotCount + 1) - 1;
            if (!_target.TargetedOnShip) return (_enabled ? LandPlacement : TargetedOptions)[place];
            if (_target.Orbit) return _enabled ? OrbitPlacement : DeckOrbitOptions;
            return (_enabled ? DeckPlacement : DeckOptions)[place];
        }
    }

    private static string[][] EachSlot(Func<string, string[]> options)
    {
        var all = new string[ApproachPattern.SlotCount + 1][];
        for (var slot = 1; slot < all.Length; slot++)
        {
            all[slot - 1] = options($"Slot {slot}");
        }

        all[ApproachPattern.SlotCount] = options("Waiting");

        return all;
    }

    public override void OnOption(int index)
    {
        switch (Options[index])
        {
            case "Place":
                _place = true;
                _cursor = null;
                break;
            case "Move":
                _move = true;
                _cursor = null;
                break;
            case "Snap on":
            case "Snap off":
                _snap = !_snap;
                break;
            case "Cancel":
                OnDeactivate();
                break;
            case "Clear":
                _target.Target(null);
                break;
            case "Flip":
                _target.PatternLeft = !_target.PatternLeft;
                break;
            case "Orbit":
            case "Circuit":
                _target.Orbit = !_target.Orbit;
                break;
            case "Waiting":
                break;
            default:
                _target.Slot = _target.Slot % ApproachPattern.SlotCount + 1;
                break;
        }
    }

    public override void OnClick(MapPointer pointer)
    {
        if (EndAt(pointer.Position) is not { } end)
        {
            return;
        }

        if (_target.Atc)
        {
            _target.SetInUse(end, !_target.IsInUse(end));
            return;
        }

        _target.Target(Nullable.Equals(end, _target.Targeted) ? null : end);
    }

    public override bool HasMarkAt(Vector2 position) => _target.Atc
        ? EndAt(position) is { } end && _target.IsInUse(end)
        : _target.Targeted is { } targeted && Nullable.Equals(EndAt(position), targeted);

    public override void OnRightClick(MapPointer pointer)
    {
        if (!_target.Atc)
        {
            _target.Target(null);
        }
        else if (EndAt(pointer.Position) is { } end)
        {
            _target.SetInUse(end, false);
        }
    }

    public override void OnPointerDown(MapPointer pointer)
    {
        _down = pointer.Position;
        if (_place)
        {
            _placement = new RunwayPlacement(_down, Context.MetersPerIconUnit);
            if (_snap) _roads?.Invoke(_placement);
        }
        else if (_move)
        {
            var best = Reach * Context.MetersPerIconUnit;
            foreach (var shape in Context.Shapes.Shapes)
            {
                if (shape is not ForwardRunway strip) continue;
                var distance = new RunwayLine(strip.Points[0], strip.Points[1]).DistanceTo(_down);
                if (distance <= best)
                {
                    best = distance;
                    _moving = strip;
                }
            }
        }
    }

    public override void OnPointerDrag(MapPointer pointer)
    {
        if (_placement == null && _moving == null) return;
        InvalidateOverlay();
        var delta = pointer.Position - _down;
        if (delta.LengthSquared() < 1f)
        {
            _readout = null;
            return;
        }
        var oldStart = _preview.Start;
        var snapped = false;
        if (_moving != null)
            _preview = new RunwayLine(_moving.Points[0] + delta, _moving.Points[1] + delta);
        else
            snapped = _placement!.Snap(pointer.Position, out _preview);
        if (_readout == null || oldStart != _preview.Start) _startHeight = Context.GroundElevation(_preview.Start);
        _readout = RunwayPlacement.Readout(_preview, Context.GroundElevation(_preview.End) - _startHeight, Context.Units, snapped);
    }

    public override void OnPointerUp(MapPointer pointer)
    {
        OnPointerDrag(pointer);
        if (_readout != null)
        {
            var strip = new ForwardRunway(_preview.Start, _preview.End, _moving?.Color ?? Context.Color,
                _moving?.Id ?? ForwardRunway.NewId(Context.Shapes));
            if (_moving == null) Context.Shapes.Add(strip);
            else Context.Shapes.Replace(_moving, strip);
        }
        OnDeactivate();
    }

    public override void DrawOverlay(IMapCanvas canvas)
    {
        if (_readout == null) return;
        var color = _moving?.Color ?? Context.Color;
        canvas.Arrow(_preview.Start, _preview.End, color);
        canvas.Label(LabelAnchor.RunwayPreview(_preview.Start, _preview.End), _readout,
            new ShapeColor(0xC8, 0xF5, 0xCD), textScale: 1.3f);
    }

    public override void OnPointerMove(MapPointer pointer) => _cursor = CapturesDrag ? null : pointer.Position;

    public override void OnPointerLeave() => _cursor = null;

    public override void OnDeactivate()
    {
        _cursor = null;
        _moving = null;
        _placement = null;
        _readout = null;
        _move = _place = false;
        InvalidateOverlay();
    }

    public override void OnMissionStart() => _target.Target(null);

    /// <summary>Finds the end under the cursor every frame, since a carrier moves under a still cursor.</summary>
    public override void OnFrame(IWorldLabels? labels)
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
