using System;
using System.Collections.Generic;
using System.Numerics;

namespace NoMapOverhaul.MapTools;

/// <summary>An axis-aligned box in icon units, Y up: a label's bounds, or something on the map a label keeps clear of.</summary>
public readonly struct LabelBox
{
    public LabelBox(Vector2 min, Vector2 max)
    {
        Min = min;
        Max = max;
    }

    public Vector2 Min { get; }

    public Vector2 Max { get; }

    public static LabelBox Around(Vector2 center, Vector2 halfSize) => new(center - halfSize, center + halfSize);

    public LabelBox Grown(float by) => new(Min - new Vector2(by), Max + new Vector2(by));

    /// <summary>Touching edges don't count, so labels may sit side by side.</summary>
    public bool Overlaps(LabelBox other) => Min.X < other.Max.X && other.Min.X < Max.X && Min.Y < other.Max.Y && other.Min.Y < Max.Y;

    public Vector2 Nearest(Vector2 point) => Vector2.Clamp(point, Min, Max);

    /// <summary>Whether the segment passes through the box, clipping it against each pair of sides in turn.</summary>
    public bool Crosses(Vector2 from, Vector2 to)
    {
        var enter = 0f;
        var leave = 1f;
        return Clip(from.X, to.X - from.X, Min.X, Max.X, ref enter, ref leave) && Clip(from.Y, to.Y - from.Y, Min.Y, Max.Y, ref enter, ref leave);
    }

    private static bool Clip(float start, float delta, float min, float max, ref float enter, ref float leave)
    {
        if (MathF.Abs(delta) < 1e-6f)
        {
            return start > min && start < max;
        }

        var near = (min - start) / delta;
        var far = (max - start) / delta;
        if (near > far)
        {
            (near, far) = (far, near);
        }

        enter = MathF.Max(enter, near);
        leave = MathF.Min(leave, far);
        return enter < leave;
    }
}

/// <summary>One label for <see cref="LabelLayout.Place"/>: the caller fills in what it is, the layout where it goes. Icon units, Y up.</summary>
public sealed class PlacedLabel
{
    public LabelAnchor Anchor { get; set; }

    /// <summary>Half the label's width and height, including space around it.</summary>
    public Vector2 HalfSize
    {
        get => (Wrapped ? WrappedHalf : FullHalf) * TextScale;
        set => FullHalf = value;
    }

    internal Vector2 FullHalf { get; private set; }
    internal Vector2 WrappedHalf { get; set; }
    internal PilotRole Role { get; set; }
    internal PlacedLabel? OtherStripEnd { get; set; }
    internal Vector2 Offset { get; set; }
    internal bool Wrapped { get; set; }
    internal bool Small { get; set; }
    internal float TextScale => Small ? 0.9f : 1f;
    internal LabelBox Reach { get; set; }
    internal bool Outside { get; set; }
    internal List<LabelBox> Icons { get; } = new();

    /// <summary>Compared with other labels' text to find the same label drawn twice.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Drawn by a tool's overlay, such as a measurement still being picked, rather than a stored shape.</summary>
    public bool Overlay { get; set; }

    /// <summary>Higher is newer: the shape's id. For an overlay label, the id of the stored shape the overlay draws again, or 0.</summary>
    public int Order { get; set; }

    /// <summary>The part of the map on show, which a <see cref="LabelKind.Cursor"/> label keeps inside. Other labels ignore it.</summary>
    public LabelBox MapArea { get; set; } = new(new Vector2(float.NegativeInfinity), new Vector2(float.PositiveInfinity));

    /// <summary>
    /// The candidate slot it took, kept from pass to pass so a label stays put while its slot stays clear. -1 for a new
    /// label. <see cref="LabelLayout.Place"/> sets it; reset it to start over.
    /// </summary>
    public int Slot { get; set; } = -1;

    /// <summary>The point the label hangs from: the note's point, the marker, the arrow's head, the point on the ring, or the cursor.</summary>
    public Vector2 Origin { get; private set; }

    public Vector2 Center { get; private set; }

    /// <summary>The label sits away from the arrow's head, joined to it by a leader from <see cref="LeaderFrom"/> to <see cref="LeaderTo"/>.</summary>
    public bool Leader { get; private set; }

    public Vector2 LeaderFrom { get; private set; }

    public Vector2 LeaderTo { get; private set; }

    public LabelBox Box => LabelBox.Around(Center, HalfSize);

    internal PlacedLabel? MirrorOf { get; set; }

    internal void Take(int slot, bool pilot = false)
    {
        Slot = slot;
        var origin = Anchor.Point;
        Vector2 center;
        if (pilot)
        {
            center = LabelLayout.PilotCenter(this, slot);
        }
        else
        {
            LabelLayout.Candidate(Anchor, HalfSize, slot, out origin, out center);
        }
        Origin = origin;
        Center = Anchor.Kind == LabelKind.Cursor ? LabelLayout.PreviewCenter(Anchor, center, HalfSize, MapArea) : center;
        Leader = LabelLayout.IsLeaderSlot(Anchor.Kind, slot);
        if (Leader)
        {
            LeaderTo = Box.Nearest(Anchor.Point);
            var toward = LeaderTo - Anchor.Point;
            var length = toward.Length();
            var start = Anchor.Kind == LabelKind.Track ? MapCanvasMetrics.TrackRingRadius : LabelLayout.LeaderStart;
            LeaderFrom = length > start ? Anchor.Point + toward * (start / length) : Anchor.Point;
        }
    }

    /// <summary>
    /// Above the cursor (0), or below it (1) where the map's top edge leaves no room above. Once below, it goes back up
    /// only with a gap to spare, so a cursor resting where the room runs out doesn't flip it back and forth.
    /// </summary>
    internal int CursorSlot()
    {
        var top = Anchor.Point.Y + LabelLayout.Gap + 2f * HalfSize.Y;
        return top + (Slot == 1 ? LabelLayout.Gap : 0f) > MapArea.Max.Y ? 1 : 0;
    }

    internal void CopyFrom(PlacedLabel other)
    {
        Small = other.Small;
        Wrapped = other.Wrapped;
        Slot = other.Slot;
        Origin = other.Origin;
        Center = other.Center;
        Leader = other.Leader;
        LeaderFrom = other.LeaderFrom;
        LeaderTo = other.LeaderTo;
    }
}

/// <summary>
/// Places map labels clear of each other and of what the game draws. Pilots lay out runway and airbase text with the
/// tool labels (see <see cref="PlacePilot"/>). ATC mode places tool labels around the runway and airbase text:
/// notes and waypoint numbers first (the pilot put them there), then labels being drawn right now, then bearings newest
/// first, then circle radii newest first. Each kind tries its candidate slots in order and takes the first clear one,
/// keeping the slot it had while that stays clear, so nothing jumps while the map pans; with no clear slot it takes its
/// first. A bearing tries past its arrowhead, beside the head, then slid back along its shaft, and last the nearest
/// free slot within <see cref="LeaderReach"/>, joined to the head by a leader. A radius tries its ring at 12, 2, 10, 6,
/// 4, and 8 o'clock; a waypoint number tries upper right, upper left, lower right, lower left. A note on a unit tries
/// right, left, above, and below the unit's icon, then the same further out for a bigger icon. A track's data block
/// tries upper right, upper left, lower right, then lower left of its ring, on a leader, then the same further out.
/// Other notes never move. A label at the cursor goes above it, or below near the map's top edge, whatever is there.
/// Unity-free and allocation-free once its lists have grown. Sizes are icon units: about a screen pixel at 1080p, three
/// quarters of one at 1440p, where the design's sizes are measured.
/// </summary>
public sealed partial class LabelLayout
{
    /// <summary>Between a label and what it names: 8 px at 1440p.</summary>
    public const float Gap = MapCanvasMetrics.LabelGap;

    /// <summary>How far from the arrow's head a leader may reach: 48 px at 1440p.</summary>
    public const float LeaderReach = 36f;

    /// <summary>A leader starts this far from the head, clear of the arrowhead's point.</summary>
    public const float LeaderStart = 3f;

    /// <summary>From the cursor's tip down to a label below it, clear of the pointer's arrow, which hangs down from the tip.</summary>
    public const float CursorDrop = 24f;

    /// <summary>How far back along the shaft a bearing slides before trying a leader, as a fraction of its length.</summary>
    public const float SlideLimit = (float)SlideSteps / FullSlideSteps;

    /// <summary>How far a unit icon's box grows before labels keep clear of it: 6 px at 1440p.</summary>
    public const float IconMargin = 4.5f;

    /// <summary>From a tracked aircraft to the near corner of its data block, the first time out: 32 px at 1440p.</summary>
    public const float TrackReach = 24f;

    private const int SlideSteps = 4;
    private const int FullSlideSteps = 10;
    private const int LeaderRings = 3;
    private const int LeaderDirections = 16;
    private const int FirstSlide = 3;
    private const int FirstLeader = FirstSlide + 2 * SlideSteps;
    private const int FirstTail = FirstLeader + LeaderRings * LeaderDirections;

    /// <summary>A track's data block's corners of the ring: upper right, upper left, lower right, lower left.</summary>
    private static readonly Vector2[] TrackSides = { new(1f, 1f), new(-1f, 1f), new(1f, -1f), new(-1f, -1f) };

    /// <summary>A note on a unit's sides of the icon: right, left, above, below.</summary>
    private static readonly Vector2[] UnitNoteSides = { Vector2.UnitX, -Vector2.UnitX, Vector2.UnitY, -Vector2.UnitY };

    /// <summary>Clock positions of a radius on its ring, in degrees clockwise from north: 12, 2, 10, 6, 4, 8.</summary>
    private static readonly float[] RingDegrees = { 0f, 60f, -60f, 180f, 120f, -120f };
    private const float RingGap = 4f;

    private readonly List<PlacedLabel> _order = new();
    private readonly LabelGrid _grid = new();

    /// <summary>The obstacles and placed labels that reach the label being placed, which only they can block.</summary>
    private readonly List<LabelBox> _near = new();

    public static int SlotCount(LabelKind kind) => kind switch
    {
        LabelKind.Waypoint => 4,
        LabelKind.Bearing => FirstTail,
        LabelKind.Radius => RingDegrees.Length,
        LabelKind.UnitNote => 2 * UnitNoteSides.Length,
        LabelKind.Track => 2 * TrackSides.Length,
        LabelKind.Cursor => 2,
        _ => 1,
    };

    /// <summary>A track's data block always hangs from a leader, a bearing only in the slots around the head.</summary>
    public static bool IsLeaderSlot(LabelKind kind, int slot) =>
        kind == LabelKind.Bearing && slot is >= FirstLeader and < FirstTail || kind == LabelKind.Track;

    /// <summary>Typed text, fixed or on a unit.</summary>
    public static bool IsNote(LabelKind kind) => kind is LabelKind.Note or LabelKind.UnitNote;

    /// <summary>
    /// A label's half size for text of <paramref name="textSize"/>, measured or estimated, at <paramref name="fontSize"/>:
    /// half an em of padding either side and a little above and below.
    /// A note gets one unit of padding on each side.
    /// </summary>
    public static Vector2 HalfSize(LabelKind kind, Vector2 textSize, float fontSize) =>
        IsNote(kind) ? textSize * 0.5f + Vector2.One : textSize * 0.5f + new Vector2(0.5f, 0.15f) * fontSize;

    /// <summary>
    /// Where a label of <paramref name="halfSize"/> sits in a candidate slot: <paramref name="origin"/> is the point it
    /// hangs from and <paramref name="center"/> the middle of the label.
    /// </summary>
    public static void Candidate(LabelAnchor anchor, Vector2 halfSize, int slot, out Vector2 origin, out Vector2 center)
    {
        origin = anchor.Point;
        switch (anchor.Kind)
        {
            case LabelKind.Waypoint:
                // Past the corner of the game's round, 20-unit marker in any of the four diagonal directions.
                var corner = MapCanvasMetrics.MarkerRadius * 0.75f;
                var side = new Vector2(slot % 2 == 0 ? 1f : -1f, slot < 2 ? 1f : -1f);
                center = origin + side * (new Vector2(corner) + halfSize);
                break;
            case LabelKind.Radius:
                var angle = RingDegrees[slot] * MathF.PI / 180f;
                var outward = new Vector2(MathF.Sin(angle), MathF.Cos(angle));
                origin = anchor.Point + outward * anchor.Radius;
                center = Beside(origin, outward, halfSize, RingGap);
                break;
            case LabelKind.Bearing:
                center = BearingCandidate(anchor, halfSize, slot);
                break;
            case LabelKind.UnitNote:
                // Clear of an icon the size of the game's waypoint marker, or of one twice that.
                var clearance = (slot < UnitNoteSides.Length ? 1f : 2f) * MapCanvasMetrics.MarkerRadius + Gap;
                center = Beside(origin, UnitNoteSides[slot % UnitNoteSides.Length], halfSize, clearance);
                break;
            case LabelKind.Track:
                // The block's near corner on the diagonal, as far out again for the second four.
                var diagonal = TrackSides[slot % TrackSides.Length];
                var reach = (slot < TrackSides.Length ? 1f : 2f) * TrackReach * MathF.Sqrt(0.5f);
                center = origin + diagonal * reach + diagonal * halfSize;
                break;
            case LabelKind.Cursor:
                center = slot == 0 ? Beside(origin, Vector2.UnitY, halfSize, Gap) : Beside(origin, -Vector2.UnitY, halfSize, CursorDrop);
                break;
            default:
                center = origin;
                break;
        }
    }

    /// <summary>
    /// Places every label, as described on the class. With <paramref name="obstacles"/> null nothing is avoided: each
    /// label keeps the slot it had, or takes its first, which is what the full map does while it moves. The minimap,
    /// where the game's labels aren't known, passes none, so its labels avoid only each other.
    /// A label drawn twice, such as the eraser's highlight redrawing a drawing, takes the slot of the first: of the
    /// drawing with its <see cref="PlacedLabel.Order"/> when it names one, so of two identical drawings it takes its own.
    /// </summary>
    public void Place(List<PlacedLabel> labels, IReadOnlyList<LabelBox>? obstacles) =>
        Place(labels, obstacles, null);

    internal void Place(List<PlacedLabel> labels, IReadOnlyList<LabelBox>? obstacles, LabelBox? area,
        List<(Vector2 From, Vector2 To)>? lines = null, int searches = int.MaxValue)
    {
        _order.Clear();
        foreach (var label in labels)
        {
            if (area == null) label.Wrapped = label.Small = false;
            label.MirrorOf = label.Overlay ? FindOriginal(labels, label) : null;
            if (label.MirrorOf == null)
            {
                _order.Add(label);
            }
        }

        if (obstacles != null) _order.Sort(area == null ? PriorityOrder.Comparison : PilotOrder);
        _grid.Clear();
        var obstacleCount = obstacles?.Count ?? 0;
        for (var i = 0; i < obstacleCount; i++)
        {
            _grid.Add(obstacles![i]);
        }

        if (area is { } view)
        {
            if (obstacles != null) GatherInk(labels, lines);
            PlacePilot(view, obstacles != null, searches);
        }
        else
        {
            foreach (var label in _order)
            {
                var count = SlotCount(label.Anchor.Kind);
                var kept = label.Slot >= 0 && label.Slot < count ? label.Slot : 0;
                label.Take(label.Anchor.Kind == LabelKind.Cursor ? label.CursorSlot() : obstacles == null ? kept : Choose(label, kept, count));
                if (obstacles != null)
                {
                    _grid.Add(label.Box);
                }
            }
        }

        foreach (var label in labels)
        {
            if (label.MirrorOf is { } original)
            {
                label.CopyFrom(original);
            }
        }
    }

    private static PlacedLabel? FindOriginal(List<PlacedLabel> labels, PlacedLabel copy)
    {
        foreach (var label in labels)
        {
            if (!label.Overlay && (copy.Order == 0 || label.Order == copy.Order) && label.Anchor.Equals(copy.Anchor) &&
                string.Equals(label.Text, copy.Text, StringComparison.Ordinal))
            {
                return label;
            }
        }

        return null;
    }

    internal static Vector2 PreviewCenter(LabelAnchor anchor, Vector2 preferred, Vector2 half, LabelBox area)
    {
        var min = area.Min + half;
        var max = area.Max - half;
        if (anchor.Radius == 0f && anchor.From != anchor.Point)
        {
            var normal = Above(Vector2.Normalize(anchor.Point - anchor.From));
            var reach = Vector2.Dot(Vector2.Abs(normal), half) + CursorDrop;
            var above = Vector2.Clamp(anchor.Point + normal * reach, min, max);
            var below = Vector2.Clamp(anchor.Point - normal * reach, min, max);
            if (Vector2.Dot(above - anchor.Point, normal) >= reach - 1f) return above;
            if (Vector2.Dot(anchor.Point - below, normal) >= reach - 1f) return below;
            var middle = (anchor.Point + anchor.From) * 0.5f;
            var side = Vector2.Dot((area.Min + area.Max) * 0.5f - middle, normal) >= 0f ? normal : -normal;
            return Vector2.Clamp(middle + side * reach, min, max);
        }
        var clamped = Vector2.Clamp(preferred, min, max);
        if (anchor.Radius <= 0 || Clear(clamped)) return clamped;

        var outward = Vector2.Normalize(anchor.Point - anchor.From);
        var rim = anchor.From + anchor.Radius * outward;
        var beside = Vector2.Clamp(Beside(rim, outward, half, RingGap), min, max);
        if (Clear(beside)) return beside;

        var nearest = float.PositiveInfinity;
        foreach (var side in Sides)
        {
            var candidate = Vector2.Clamp(anchor.From + side * (half + new Vector2(anchor.Radius + RingGap)), min, max);
            var distance = Vector2.DistanceSquared(candidate, preferred);
            if (distance >= nearest || !Clear(candidate)) continue;
            nearest = distance;
            clamped = candidate;
        }
        return clamped;

        bool Clear(Vector2 at) => Vector2.Distance(LabelBox.Around(at, half).Nearest(anchor.From), anchor.From) >= anchor.Radius + LineGap;
    }

    /// <summary>A bearing's slots: past the head, beside it, slid back along the shaft, then leader slots nearest first.</summary>
    private static Vector2 BearingCandidate(LabelAnchor anchor, Vector2 halfSize, int slot)
    {
        var head = anchor.Point;
        var shaft = head - anchor.From;
        var length = shaft.Length();
        var along = length > 1e-4f ? shaft / length : Vector2.UnitX;
        if (slot == 0)
        {
            return Beside(head, along, halfSize, Gap);
        }

        if (slot < FirstSlide)
        {
            var away = AwayFromShaft(along, anchor.From - head);
            return Beside(head, slot == 1 ? away : -away, halfSize, Gap);
        }

        if (slot < FirstLeader || slot >= FirstTail)
        {
            var step = slot < FirstLeader ? slot - FirstSlide : 2 * SlideSteps + slot - FirstTail;
            var above = Above(along);
            var back = head - along * (length * SlideLimit * (step / 2 + 1) / SlideSteps);
            return Beside(back, step % 2 == 0 ? above : -above, halfSize, Gap);
        }

        var leader = slot - FirstLeader;
        var reach = LeaderReach * (leader / LeaderDirections + 1) / LeaderRings;
        var turn = leader % LeaderDirections;
        var steps = (turn + 1) / 2 * (turn % 2 == 1 ? 1 : -1); // 0, +1, -1, +2, -2 ... around from past the head
        return Beside(head, Rotate(along, steps * 2f * MathF.PI / LeaderDirections), halfSize, reach);
    }

    /// <summary>A box whose nearest side is <paramref name="gap"/> from the point in <paramref name="direction"/>.</summary>
    private static Vector2 Beside(Vector2 point, Vector2 direction, Vector2 halfSize, float gap) =>
        point + direction * (gap + MathF.Abs(direction.X) * halfSize.X + MathF.Abs(direction.Y) * halfSize.Y);

    /// <summary>
    /// Of the head's two sides, the one the shaft leans away from: a shaft rising to the right from the head puts the
    /// label on the head's left. Judged across whichever screen axis the normal mostly points along.
    /// </summary>
    private static Vector2 AwayFromShaft(Vector2 along, Vector2 towardTail)
    {
        var normal = new Vector2(-along.Y, along.X);
        var lean = MathF.Abs(normal.X) >= MathF.Abs(normal.Y) ? normal.X * towardTail.X : normal.Y * towardTail.Y;
        return lean > 0f ? -normal : normal;
    }

    /// <summary>The shaft's normal that points up the screen, or right for an upright shaft.</summary>
    private static Vector2 Above(Vector2 along)
    {
        var normal = new Vector2(-along.Y, along.X);
        return normal.Y < 0f || (normal.Y == 0f && normal.X < 0f) ? -normal : normal;
    }

    private static Vector2 Rotate(Vector2 direction, float radians)
    {
        var (sin, cos) = (MathF.Sin(radians), MathF.Cos(radians));
        return new Vector2(direction.X * cos - direction.Y * sin, direction.X * sin + direction.Y * cos);
    }

    /// <summary>
    /// The kept slot if it's still clear, else the first clear one, else the first. A bearing whose kept slot is blocked
    /// may try all its slots, dozens of them, so it first gathers the boxes that overlap any of them
    /// (<see cref="GatherNear"/>): no other box can block one, so each slot checks a few boxes rather than every icon on
    /// the map. The choice is the same either way.
    /// </summary>
    private int Choose(PlacedLabel label, int kept, int count)
    {
        if (label.Slot >= 0 && IsClear(label, kept, near: false))
        {
            return kept;
        }

        var near = label.Anchor.Kind == LabelKind.Bearing;
        if (near)
        {
            GatherNear(label);
        }

        for (var slot = 0; slot < count; slot++)
        {
            if (IsClear(label, slot, near))
            {
                return slot;
            }
        }

        return 0;
    }

    /// <summary>
    /// Clear of every obstacle, every label placed so far, and, for a bearing, its own shaft. With <paramref name="near"/>
    /// it checks only the boxes <see cref="GatherNear"/> gathered for this label.
    /// </summary>
    private bool IsClear(PlacedLabel label, int slot, bool near) =>
        Fits(label, slot, out var box) &&
        (near ? !OverlapsAny(box, _near) : !_grid.OverlapsAny(box));

    /// <summary>The label's box in the slot, and false where a bearing's box would cross its own shaft or a leader would reach too far.</summary>
    private static bool Fits(PlacedLabel label, int slot, out LabelBox box)
    {
        var anchor = label.Anchor;
        box = SlotBox(label, slot);
        if (anchor.Kind == LabelKind.Bearing && box.Crosses(anchor.From, anchor.Point))
        {
            return false;
        }

        // A leader slot sets its box's side, not its corner, at the ring's distance; a corner past the reach is too far.
        return anchor.Kind != LabelKind.Bearing || !IsLeaderSlot(anchor.Kind, slot) ||
               Vector2.Distance(box.Nearest(anchor.Point), anchor.Point) <= LeaderReach;
    }

    private static LabelBox SlotBox(PlacedLabel label, int slot)
    {
        Candidate(label.Anchor, label.HalfSize, slot, out _, out var center);
        return LabelBox.Around(center, label.HalfSize);
    }

    /// <summary>
    /// Fills <see cref="_near"/> with the obstacles and placed labels that overlap the ground a bearing's slots cover.
    /// A leader slot only fits with its box's nearest point within <see cref="LeaderReach"/> of the head, so the leader
    /// slots together cover no more than that reach plus the box's size around the head, and a unit more for rounding.
    /// </summary>
    private void GatherNear(PlacedLabel label)
    {
        var reach = LabelBox.Around(label.Anchor.Point, new Vector2(LeaderReach + 1f) + 2f * label.HalfSize);
        for (var slot = 0; slot < FirstLeader; slot++)
        {
            var box = SlotBox(label, slot);
            reach = new LabelBox(Vector2.Min(reach.Min, box.Min), Vector2.Max(reach.Max, box.Max));
        }

        _near.Clear();
        _grid.Gather(reach, _near);
    }

    private static bool OverlapsAny(LabelBox box, List<LabelBox> boxes)
    {
        for (var i = 0; i < boxes.Count; i++)
        {
            if (box.Overlaps(boxes[i]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Only filters candidates: LabelBox.Overlaps still decides every collision, including touching edges.</summary>
    private sealed class LabelGrid
    {
        private const int CellSize = 64;
        private const int MaxCells = 64;
        private readonly Dictionary<(int X, int Y), List<int>> _cells = new();
        private readonly List<List<int>> _cellLists = new();
        private readonly List<int> _large = new();
        private LabelBox[] _boxes = Array.Empty<LabelBox>();
        private int[] _seen = Array.Empty<int>();
        private int _count;
        private int _cellCount;
        private int _query;

        public void Clear()
        {
            for (var i = 0; i < _cellCount; i++)
            {
                _cellLists[i].Clear();
            }

            _cells.Clear();
            _large.Clear();
            _count = 0;
            _cellCount = 0;
        }

        public void Add(LabelBox box)
        {
            if (_count == _boxes.Length)
            {
                var capacity = Math.Max(16, 2 * _count);
                Array.Resize(ref _boxes, capacity);
                Array.Resize(ref _seen, capacity);
            }

            var id = _count++;
            _boxes[id] = box;
            if (!CellRange(box, out var minX, out var minY, out var maxX, out var maxY))
            {
                _large.Add(id);
                return;
            }

            for (var x = minX; x <= maxX; x++)
            {
                for (var y = minY; y <= maxY; y++)
                {
                    if (!_cells.TryGetValue((x, y), out var cell))
                    {
                        if (_cellCount == _cellLists.Count)
                        {
                            _cellLists.Add(new List<int>());
                        }

                        cell = _cellLists[_cellCount++];
                        _cells.Add((x, y), cell);
                    }

                    cell.Add(id);
                }
            }
        }

        public bool OverlapsAny(LabelBox box) => Query(box, null);

        public void Gather(LabelBox box, List<LabelBox> matches) => Query(box, matches);

        private bool Query(LabelBox box, List<LabelBox>? matches)
        {
            _query = unchecked(_query + 1);
            if (_query == 0)
            {
                Array.Clear(_seen, 0, _seen.Length);
                _query = 1;
            }

            // Huge or unindexable queries scan once rather than enumerating an unbounded number of cells.
            if (!CellRange(box, out var minX, out var minY, out var maxX, out var maxY))
            {
                for (var i = 0; i < _count; i++)
                {
                    if (Match(box, i, matches))
                    {
                        return true;
                    }
                }

                return false;
            }

            foreach (var id in _large)
            {
                if (Match(box, id, matches))
                {
                    return true;
                }
            }

            for (var x = minX; x <= maxX; x++)
            {
                for (var y = minY; y <= maxY; y++)
                {
                    if (!_cells.TryGetValue((x, y), out var cell))
                    {
                        continue;
                    }

                    foreach (var id in cell)
                    {
                        if (Match(box, id, matches))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private bool Match(LabelBox box, int id, List<LabelBox>? matches)
        {
            if (_seen[id] == _query)
            {
                return false;
            }

            _seen[id] = _query;
            if (!box.Overlaps(_boxes[id]))
            {
                return false;
            }

            if (matches == null)
            {
                return true;
            }

            matches.Add(_boxes[id]);
            return false;
        }

        private static bool CellRange(LabelBox box, out int minX, out int minY, out int maxX, out int maxY)
        {
            minX = minY = maxX = maxY = 0;
            var x0 = Math.Floor((double)box.Min.X / CellSize);
            var y0 = Math.Floor((double)box.Min.Y / CellSize);
            var x1 = Math.Floor((double)box.Max.X / CellSize);
            var y1 = Math.Floor((double)box.Max.Y / CellSize);
            // Floor handles negatives; inclusive maxima retain edge candidates. Unordered, non-finite and
            // extreme coordinates take the exact linear path, without overflowing a cell coordinate or loop.
            if (!(x0 >= int.MinValue && y0 >= int.MinValue && x1 < int.MaxValue && y1 < int.MaxValue &&
                  x0 <= x1 && y0 <= y1 && (x1 - x0 + 1) * (y1 - y0 + 1) <= MaxCells))
            {
                return false;
            }

            minX = (int)x0;
            minY = (int)y0;
            maxX = (int)x1;
            maxY = (int)y1;
            return true;
        }
    }

    /// <summary>Notes, fixed or on units, and waypoint numbers in drawing order, then labels being drawn now, then bearings and radii newest first.</summary>
    private sealed class PriorityOrder : IComparer<PlacedLabel>
    {
        public static readonly PriorityOrder Instance = new();
        public static readonly Comparison<PlacedLabel> Comparison = Instance.Compare;

        public int Compare(PlacedLabel? x, PlacedLabel? y)
        {
            var tier = Tier(x!).CompareTo(Tier(y!));
            if (tier != 0)
            {
                return tier;
            }

            return Tier(x!) == 0 ? x!.Order.CompareTo(y!.Order) : y!.Order.CompareTo(x!.Order);
        }

        private static int Tier(PlacedLabel label) => label.Anchor.Kind switch
        {
            LabelKind.Note or LabelKind.UnitNote or LabelKind.Waypoint => 0,
            _ when label.Overlay => 1,
            LabelKind.Bearing => 2,
            _ => 3,
        };
    }
}
