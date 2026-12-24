using System;
using System.Collections.Generic;
using System.Numerics;
using NoMapOverhaul.MapTools.Circle;

namespace NoMapOverhaul.MapTools;

internal enum PilotRole
{
    Tool,
    Painted,
    ActiveRunway,
    LandingOrder,
    Runway,
    Distance,
    Deviation,
    Airbase,
    NextWaypoint,
}

public sealed partial class LabelLayout
{
    private const float TextGap = 3f;
    private const float LineGap = 2f;
    private static readonly Vector2[] Sides =
    {
        Vector2.UnitY, -Vector2.UnitY, Vector2.UnitX, -Vector2.UnitX,
        new(1, 1), new(-1, 1), new(1, -1), new(-1, -1),
    };

    private readonly List<PlacedLabel> _visible = new();
    private List<(Vector2 From, Vector2 To)>? _lines;
    private readonly List<LabelAnchor> _rings = new();
    private static readonly Comparison<PlacedLabel> PilotOrder = ComparePilot;
    internal bool ToolsMoved { get; private set; }
    private int _resumeAt;
    internal bool MoreSearches => _resumeAt > 0;

    private void GatherInk(List<PlacedLabel> labels, List<(Vector2 From, Vector2 To)>? lines)
    {
        _lines = lines;
        _rings.Clear();
        foreach (var label in labels)
        {
            var anchor = label.Anchor;
            switch (anchor.Kind)
            {
                case LabelKind.Waypoint:
                    var radius = MapCanvasMetrics.MarkerRadius;
                    _grid.Add(LabelBox.Around(anchor.Point, new Vector2(radius, radius * 0.75f)));
                    _grid.Add(LabelBox.Around(anchor.Point, new Vector2(radius * 0.75f, radius)));
                    break;
                case LabelKind.Radius:
                    _rings.Add(anchor);
                    break;
            }
        }
    }

    private static int ComparePilot(PlacedLabel a, PlacedLabel b)
    {
        var tier = Priority(a).CompareTo(Priority(b));
        return tier != 0 ? tier : a.Order.CompareTo(b.Order);

        static int Priority(PlacedLabel label) => label switch
        {
            { Role: PilotRole.Deviation } => -1,
            { Role: PilotRole.Painted or PilotRole.ActiveRunway } => 0,
            { Anchor.Kind: LabelKind.Track or LabelKind.Cursor } => 1,
            { Role: PilotRole.NextWaypoint or PilotRole.LandingOrder } => 2,
            { Role: PilotRole.Tool, Anchor.Kind: LabelKind.Note or LabelKind.UnitNote } => 3,
            { Role: PilotRole.Distance } => 4,
            { Role: PilotRole.Runway } => 5,
            { Role: PilotRole.Airbase } => 6,
            { Anchor.Kind: LabelKind.Bearing } => 8,
            { Anchor.Kind: LabelKind.Radius } => 9,
            _ => 7,
        };
    }


    internal bool HasCaptionAreas => _visible.Count > 0;

    internal void IndexCaptionAreas(List<PlacedLabel> labels, LabelBox area)
    {
        _resumeAt = 0;
        _visible.Clear();
        foreach (var label in labels)
        {
            label.Icons.Clear();
            var anchor = label.Anchor;
            var reach = label.Role switch
            {
                PilotRole.Airbase => MathF.Max(22, label.Offset.Length()),
                PilotRole.Runway or PilotRole.ActiveRunway => 1.5f * label.Offset.Length(),
                PilotRole.LandingOrder => 1.7f * label.Offset.Length(),
                PilotRole.Distance => label.Offset.Length() + 16,
                PilotRole.Deviation => 30,
                PilotRole.Painted => 0,
                _ => anchor.Kind switch
                {
                    LabelKind.Radius => anchor.Radius + RingGap,
                    LabelKind.Bearing => LeaderReach,
                    LabelKind.Track => 2 * TrackReach,
                    _ => 32,
                },
            };
            var size = Vector2.Max(label.FullHalf, label.WrappedHalf) * 2f + new Vector2(reach + TextGap);
            var extent = anchor.Kind == LabelKind.Bearing
                ? new LabelBox(Vector2.Min(anchor.From, anchor.Point) - size, Vector2.Max(anchor.From, anchor.Point) + size)
                : LabelBox.Around(anchor.Point, size);
            label.Outside = !extent.Overlaps(area);
            if (label.Outside) continue;
            label.Reach = new LabelBox(Vector2.Max(extent.Min, area.Min), Vector2.Min(extent.Max, area.Max));
            _visible.Add(label);
        }
    }

    internal bool NearCaption(float x, float y, float radius)
    {
        for (var i = 0; i < _visible.Count; i++)
        {
            var bounds = _visible[i].Reach;
            if (x + radius > bounds.Min.X && x - radius < bounds.Max.X &&
                y + radius > bounds.Min.Y && y - radius < bounds.Max.Y) return true;
        }
        return false;
    }

    internal void AddIcon(LabelBox box)
    {
        for (var i = 0; i < _visible.Count; i++)
        {
            var label = _visible[i];
            if (label.Reach.Overlaps(box)) label.Icons.Add(box);
        }
    }

    internal static string? WrapText(string text)
    {
        if (text.IndexOf('\n') >= 0 || text.IndexOf('\r') >= 0) return null;
        var split = -1;
        for (var i = 1; i < text.Length - 1; i++)
        {
            if (text[i] != ' ' || char.IsWhiteSpace(text[i - 1]) || char.IsWhiteSpace(text[i + 1])) continue;
            if (split < 0 || Math.Abs(2 * i - text.Length) < Math.Abs(2 * split - text.Length)) split = i;
        }
        return split < 0 ? null : text.Substring(0, split) + "\n" + text.Substring(split + 1);
    }

    private static int PilotSlots(PlacedLabel label) => label.Role switch
    {
        PilotRole.Painted => 1,
        PilotRole.ActiveRunway or PilotRole.Runway => label.OtherStripEnd == null ? 6 : 2,
        PilotRole.Distance or PilotRole.LandingOrder => 6,
        PilotRole.Deviation => 2,
        PilotRole.Airbase => 9,
        _ => label.Anchor.Kind switch
        {
            LabelKind.Note => 1,
            LabelKind.Radius => 8,
            LabelKind.Waypoint => Sides.Length,
            LabelKind.Bearing => FirstTail + 2 * (FullSlideSteps - SlideSteps),
            _ => SlotCount(label.Anchor.Kind),
        },
    };

    internal static (Vector2 Inset, Vector2 Side) StripOffsets(Vector2 axis, float length, float width, Vector2 half, bool patternLeft)
    {
        var radius = (half + new Vector2(TextGap)).Length();
        var inset = Math.Clamp(length * 0.5f - radius, 0f, radius);
        var side = new Vector2(axis.Y, -axis.X) * Math.Max(14f, width * 0.5f + half.Length() + LineGap);
        return (axis * inset, patternLeft ? side : -side);
    }

    internal static Vector2 PilotCenter(PlacedLabel label, int slot)
    {
        var anchor = label.Anchor;
        var point = anchor.Point;
        var half = label.HalfSize;
        var offset = label.Offset;
        switch (label.Role)
        {
            case PilotRole.Painted:
                return point;
            case PilotRole.ActiveRunway:
            case PilotRole.Runway:
                if (label.OtherStripEnd != null) return point + (slot == 0 ? offset : -offset);
                var beside = new Vector2(-offset.Y, offset.X);
                return point + (slot switch
                {
                    0 => offset,
                    1 => offset + beside * 0.7f,
                    2 => offset - beside * 0.7f,
                    3 => offset * 1.45f,
                    4 => beside,
                    _ => -beside,
                });
            case PilotRole.LandingOrder:
                var across = new Vector2(-offset.Y, offset.X);
                return point + (slot switch
                {
                    0 => offset,
                    1 => offset * 1.3f,
                    2 => offset * 1.7f,
                    3 => across,
                    4 => -across,
                    _ => -offset,
                });
            case PilotRole.Distance:
                var step = offset.Length() > 0 ? 8f / offset.Length() : 0f;
                return point + offset * ((slot % 2 == 0 ? 1 : -1) * (1 + slot / 2 * step));
            case PilotRole.Deviation:
                return point + Vector2.UnitX * ((slot == 0 ? 1 : -1) * (half.X + offset.Length()));
            case PilotRole.Airbase:
                if (slot == 0) return point + offset - Vector2.UnitY * half.Y;
                return point + Sides[slot - 1] * (half + new Vector2(22));
        }

        switch (anchor.Kind)
        {
            case LabelKind.Note:
                return point;
            case LabelKind.Radius:
                var reach = anchor.Radius + RingGap;
                return point + Sides[slot] * (half + new Vector2(slot < 4 ? reach : reach * MathF.Sqrt(0.5f)));
            case LabelKind.Waypoint:
                var side = slot % Sides.Length;
                var gap = MapCanvasMetrics.MarkerRadius * (side < 4 ? 1.05f : 0.8f);
                if (slot >= Sides.Length) gap += side < 4 ? 6f : 4.5f;
                return point + Sides[side] * (half + new Vector2(gap));
            default:
                Candidate(anchor, half, slot, out _, out var center);
                return center;
        }
    }

    private void PlacePilot(LabelBox area, bool search, int searches)
    {
        ToolsMoved = false;
        var first = _resumeAt;
        if (search) _resumeAt = 0;
        for (var i = 0; i < _order.Count; i++)
        {
            var label = _order[i];
            var previous = (label.Slot, label.Wrapped, label.Small);
            var count = PilotSlots(label);
            var slots = label.Anchor.Kind == LabelKind.Waypoint ? 2 * count : count;
            var kept = label.Slot >= 0 && label.Slot < slots ? label.Slot : 0;
            label.Wrapped &= label.WrappedHalf != default;
            label.Small &= CanShrink(label);
            if (label.Anchor.Kind == LabelKind.Cursor)
            {
                label.Take(label.CursorSlot());
            }
            else if (!search || label.Outside || i < first || MoreSearches)
            {
                label.Take(kept, pilot: true);
            }
            else if (label.Role == PilotRole.Deviation)
            {
                PlaceGlide(label, area, kept);
            }
            else if (!ChoosePilot(label, area, kept, count, ref searches))
            {
                _resumeAt = i;
                label.Take(kept, pilot: true);
            }

            if (search && !label.Outside) _grid.Add(label.Box.Grown(TextGap));
            if (label.Role is PilotRole.Tool or PilotRole.NextWaypoint)
                ToolsMoved |= previous != (label.Slot, label.Wrapped, label.Small);
        }
    }

    private void PlaceGlide(PlacedLabel label, LabelBox area, int kept)
    {
        var right = LabelBox.Around(PilotCenter(label, 0), label.HalfSize);
        var left = LabelBox.Around(PilotCenter(label, 1), label.HalfSize);
        var side = kept;
        if (right.Max.X > area.Max.X) side = 1;
        else if (left.Min.X < area.Min.X) side = 0;
        else if (CrossesLine(kept == 0 ? right : left) && !CrossesLine((kept == 0 ? left : right).Grown(LineGap)))
            side = 1 - kept;
        label.Take(side, pilot: true);
    }

    private static bool CanShrink(PlacedLabel label) =>
        label.Anchor.Kind is LabelKind.Waypoint or LabelKind.Bearing or LabelKind.Radius;

    private bool ChoosePilot(PlacedLabel label, LabelBox area, int kept, int count, ref int searches)
    {
        if (label.OtherStripEnd is { Outside: false } other && ComparePilot(label, other) < 0)
        {
            for (var i = 0; i < 2; i++)
            {
                var side = i == 0 ? kept : 1 - kept;
                if (!ClearSlot(label, side, area, 0, false) || !ClearSlot(other, side, area, 0, false)) continue;
                label.Take(side, pilot: true);
                other.Slot = side;
                return true;
            }
        }
        var wrapped = label.Wrapped;
        var small = label.Small;
        label.Wrapped = label.Small = false;
        if (TryPlace(label, area, kept, 0, wrapped || small ? 2 : 0)) return true;
        if (small && wrapped)
        {
            label.Wrapped = true;
            if (TryPlace(label, area, kept, 0, 2)) return true;
        }
        label.Wrapped = wrapped;
        label.Small = small;
        if ((wrapped || small) && TryPlace(label, area, kept, 0, 0)) return true;
        if (searches == 0) return false;
        searches--;

        var waypoint = label.Anchor.Kind == LabelKind.Waypoint;
        var canWrap = label.WrappedHalf != default;
        label.Small = false;
        while (true)
        {
            label.Wrapped = false;
            if (TryPlace(label, area, kept, count, small || wrapped ? 2 : 0)) return true;
            if (waypoint && !label.Small && TryPlace(label, area, kept, 2 * count, 0, imageOnly: true)) return true;
            label.Wrapped = canWrap;
            if (canWrap && TryPlace(label, area, kept, count, small ? 2 : 0)) return true;
            if (label.Small || !CanShrink(label)) break;
            label.Small = true;
            small = wrapped = false;
        }
        PlaceCrowded(label, area, kept % count, waypoint ? 2 * count : count);
        return true;
    }

    private void PlaceCrowded(PlacedLabel label, LabelBox area, int kept, int count)
    {
        var best = kept;
        var bestWrap = label.Wrapped;
        var leastIcons = float.PositiveInfinity;
        var leastOther = float.PositiveInfinity;
        var leastInk = int.MaxValue;
        for (var lines = label.WrappedHalf == default ? 1 : 2; lines > 0; lines--)
        {
            label.Wrapped = lines == 2;
            for (var i = -1; i < count; i++)
            {
                if (i == kept) continue;
                var slot = i == -1 ? kept : i;
                if (!PilotBox(label, slot, area, 0, out var box)) continue;
                var icons = 0f;
                foreach (var icon in label.Icons) icons += Overlap(box, icon.Grown(-IconMargin));
                if (icons > leastIcons) continue;
                _near.Clear();
                _grid.Gather(box, _near);
                var other = 0f;
                foreach (var obstacle in _near) other += Overlap(box, obstacle);
                if (icons == leastIcons && other > leastOther) continue;
                var ink = !CrossesInk(label, box.Grown(LineGap)) ? 0 : CrossesInk(label, box.Grown(-LineGap)) ? 2 : 1;
                if (icons == leastIcons && other == leastOther && ink >= leastInk) continue;
                best = slot;
                bestWrap = label.Wrapped;
                leastIcons = icons;
                leastOther = other;
                leastInk = ink;
                if (icons == 0 && other == 0 && ink == 0)
                {
                    label.Take(slot, pilot: true);
                    return;
                }
            }
        }
        label.Wrapped = bestWrap;
        label.Take(best, pilot: true);

        static float Overlap(LabelBox a, LabelBox b)
        {
            var size = Vector2.Min(a.Max, b.Max) - Vector2.Max(a.Min, b.Min);
            return size.X > 0 && size.Y > 0 ? size.X * size.Y : 0;
        }
    }

    private static bool PilotBox(PlacedLabel label, int slot, LabelBox area, float margin, out LabelBox box)
    {
        if (label.Anchor.Kind == LabelKind.Bearing)
        {
            if (!Fits(label, slot, out box)) return false;
            box = box.Grown(margin);
        }
        else box = LabelBox.Around(PilotCenter(label, slot), label.HalfSize + new Vector2(margin));
        return area.Nearest(box.Min) == box.Min && area.Nearest(box.Max) == box.Max;
    }

    private bool TryPlace(PlacedLabel label, LabelBox area, int kept, int count, float margin, bool imageOnly = false)
    {
        for (var i = -1; i < count; i++)
        {
            if (i == kept) continue;
            var slot = i == -1 ? kept : i;
            if (!ClearSlot(label, slot, area, margin, imageOnly)) continue;
            label.Take(slot, pilot: true);
            return true;
        }
        return false;
    }

    private bool ClearSlot(PlacedLabel label, int slot, LabelBox area, float margin, bool imageOnly) =>
        PilotBox(label, slot, area, margin, out var box) && !_grid.OverlapsAny(box) &&
        !OverlapsAny(imageOnly ? box.Grown(-IconMargin) : box, label.Icons) && !CrossesInk(label, box.Grown(LineGap - margin));

    private bool CrossesLine(LabelBox box)
    {
        if (_lines != null)
        {
            foreach (var (a, b) in _lines)
            {
                if (a.X < box.Min.X && b.X < box.Min.X || a.X > box.Max.X && b.X > box.Max.X ||
                    a.Y < box.Min.Y && b.Y < box.Min.Y || a.Y > box.Max.Y && b.Y > box.Max.Y) continue;
                if (box.Crosses(a, b)) return true;
            }
        }
        return false;
    }

    private bool CrossesInk(PlacedLabel label, LabelBox box)
    {
        if (CrossesLine(box)) return true;
        foreach (var ring in _rings)
        {
            var pinnedHere = label.Role == PilotRole.Tool && label.Anchor.Kind == LabelKind.Note && label.Anchor.Point == ring.Point;
            if (!pinnedHere && box.Overlaps(LabelBox.Around(ring.Point, new Vector2(CircleShape.CrossArm)))) return true;
            var radius = ring.Radius * ring.Radius;
            if (Vector2.DistanceSquared(ring.Point, box.Nearest(ring.Point)) > radius) continue;
            var far = Vector2.Max(Vector2.Abs(box.Min - ring.Point), Vector2.Abs(box.Max - ring.Point));
            if (far.LengthSquared() >= radius) return true;
        }
        return false;
    }
}
