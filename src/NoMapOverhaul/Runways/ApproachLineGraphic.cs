using System.Collections.Generic;
using NoMapOverhaul.Drawing;
using NoMapOverhaul.MapTools;
using TMPro;
using UnityEngine;
using FlatVector = System.Numerics.Vector2;

namespace NoMapOverhaul.Runways;

/// <summary>
/// The approaches to one runway end on the map. The straight-in line is dashes out from the threshold, crossed by a
/// mark at every whole distance unit, and the marks numbered beside it (<see cref="ApproachLineLayout"/>). A targeted
/// end adds its traffic pattern (<see cref="ApproachPattern"/>), a thin solid circuit with a chevron on each leg
/// pointing the way it's flown. Its final leg is left to the straight-in line unless that's off. All of it is one
/// <see cref="FeatheredRectBatch"/>, rebuilt only when the runway moves or a setting changes, which off a carrier is
/// every refresh. Lengths are in meters, so they grow as you zoom in; widths and chevrons are in map icon units, so
/// they stay the same size on screen. The numbers sit on the right of a pilot landing there, outside a left-hand
/// pattern, and stand upright on the turning minimap.
/// <para>
/// A targeted end also gets the way in from the aircraft (<see cref="ApproachGuidance"/>): short dashes from the
/// aircraft to the entry and on to where it joins, ending in a chevron. It moves with the aircraft, so it's a second
/// batch of its own, rebuilt on each refresh while the aircraft or runway moves and leaving the first alone. A third
/// marks the runway end the Runway tool would target, under the cursor: a bar across the threshold and a short stub of
/// centre line off it, in the line's colour at full strength.
/// </para>
/// </summary>
internal sealed class ApproachLineGraphic
{
    /// <summary>How far a mark reaches each side of the line, past the line's own half width, in map icon units.</summary>
    private const float MarkReach = 4f;

    /// <summary>The gap between a mark's end and its number, in map icon units.</summary>
    private const float NumberGap = 2f;

    /// <summary>A leg's chevron, in map icon units: how far its arms reach back from its tip, and out to each side.</summary>
    private const float ChevronBack = 5f;
    private const float ChevronSide = 4f;

    /// <summary>The guidance's dashes and gaps, in map icon units, and how far from the aircraft's icon it starts.</summary>
    private const float GuidanceDash = 6f;
    private const float GuidanceGap = 5f;
    private const float GuidanceClearance = 14f;

    /// <summary>A guidance leg zoomed far in would need thousands of dashes; past this many they spread out instead.</summary>
    private const int MaxGuidanceDashes = 60;

    /// <summary>The hover mark, in map icon units: how far the bar reaches past the strip's edge, its stub's dashes and gaps.</summary>
    private const float HoverBarReach = 5f;
    private const float HoverDash = 6f;
    private const float HoverGap = 4f;
    private const int HoverDashes = 3;

    private readonly RectTransform _layer;
    private readonly FeatheredRectBatch _line;
    private readonly FeatheredRectBatch _guidance;
    private readonly FeatheredRectBatch _hover;
    private readonly List<OutlinedText> _numbers = new();
    private readonly FlatVector[] _corners = new FlatVector[ApproachPattern.CornerCount];
    private ((Vector2 Threshold, Vector2 FarEnd, float Factor, float InverseScale, float Width, Color Color, float Rim, Color RimColor) Where,
        (bool Line, float Length, DistanceUnit Unit, int Marks) Line,
        (bool Shown, bool Left, float Offset, float Upwind) Pattern) _drawnFor;
    private (Vector2 Aircraft, Vector2 Waypoint, Vector2 Join, float InverseScale, float Width, Color Color, float Rim, Color RimColor) _guidanceFor;
    private (Vector2 Threshold, Vector2 FarEnd, float InverseScale, float StripWidth, float Width, Color Color, float Rim, Color RimColor) _hoverFor;

    public ApproachLineGraphic(RectTransform layer)
    {
        _layer = layer;
        _line = NewBatch("ApproachLine", layer);
        _guidance = NewBatch("ApproachGuidance", layer);
        _hover = NewBatch("RunwayHover", layer);
    }

    /// <param name="patternLeft">For the end the player targeted, the side its traffic pattern is on; null for the nearest runway's line.</param>
    /// <param name="aircraft">The flying aircraft, in meters, which a targeted end draws the way in from; null while not flying.</param>
    public void Update(Airbase.Runway.RunwayUsage? approach, bool? patternLeft, FlatVector? aircraft, ModSettings settings, float factor,
        float inverseScale, TextMeshProUGUI? hudStyle)
    {
        if (approach is not { } usage)
        {
            Rebuild(default);
            RebuildGuidance(default);
            HideNumbersFrom(0);
            return;
        }

        var unit = NavFormat.Resolve(settings.MapToolUnits.Value, PlayerSettings.unitSystem == PlayerSettings.UnitSystem.Metric);
        var length = settings.ApproachLineLengthKm.Value * 1000f;
        var metersPerIconUnit = inverseScale / factor;
        var line = settings.ApproachLine.Value;
        var marks = line && settings.ApproachDistanceMarks.Value ? ApproachLineLayout.MarkCount(length, unit, metersPerIconUnit) : 0;
        var numbered = marks > 0 && ApproachLineLayout.NumbersShown(unit, metersPerIconUnit) ? marks : 0;
        var threshold = MapPoint(usage.GetStart(), factor);
        var farEnd = MapPoint(usage.GetEnd(), factor);
        var width = settings.ApproachLineWidth.Value * inverseScale;
        var patternOffset = settings.ApproachPatternOffsetNm.Value * NavFormat.MetersPerNauticalMile;
        var upwind = settings.ApproachPatternUpwindNm.Value * NavFormat.MetersPerNauticalMile;
        var lineColor = settings.ApproachLineColor.Value;
        var rim = settings.OutlineWidth.Value * inverseScale;
        var rimColor = settings.OutlineColor.Value;
        Rebuild(((threshold, farEnd, factor, inverseScale, width, lineColor, rim, rimColor), (line, length, unit, marks),
            (patternLeft is not null && settings.ApproachPattern.Value, patternLeft ?? true, patternOffset, upwind)));

        var route = patternLeft is { } left && aircraft is { } flying && settings.ApproachJoinGuidance.Value
            ? ApproachGuidance.Choose(flying, Flat(threshold / factor), Flat(farEnd / factor), left, patternOffset, upwind)
            : default;
        RebuildGuidance(route.Kind == JoinKind.None
            ? default
            : (Map(aircraft!.Value, factor), Map(route.Waypoint, factor), Map(route.Join, factor), inverseScale, width, lineColor, rim, rimColor));

        var outward = (threshold - farEnd).normalized;
        var right = new Vector2(-outward.y, outward.x);
        var labelSize = DynamicMap.mapMaximized ? settings.RunwayLabelSize.Value : settings.MinimapRunwayLabelSize.Value;
        var color = settings.ApproachLineColor.Value;
        color.a = 1f;
        for (var mark = 1; mark <= numbered; mark++)
        {
            if (_numbers.Count < mark)
            {
                var created = new OutlinedText("ApproachNumber", _layer, new Vector2(0.5f, 0.5f), TextAlignmentOptions.Center);
                created.Rect.rotation = Quaternion.identity;
                _numbers.Add(created);
            }

            var label = _numbers[mark - 1];
            label.Visible = true;
            TransformWrites.SetLocalScale(label.Rect, Vector3.one * inverseScale);
            label.Set(ApproachLineLayout.MarkNumber(mark, unit), labelSize, color, settings.OutlineColor.Value, hudStyle, settings.TextOutlineWidth.Value);

            // The upright text's box measured across the line, in the layer's frame, so its near edge clears the mark.
            var size = label.PreferredSize;
            var upright = Quaternion.Inverse(_layer.rotation);
            var across = Mathf.Abs(Vector2.Dot(upright * Vector3.right, right)) * size.x + Mathf.Abs(Vector2.Dot(upright * Vector3.up, right)) * size.y;
            var offset = width * 0.5f + (MarkReach + NumberGap + across * 0.5f) * inverseScale;
            TransformWrites.SetLocalPosition(label.Rect,
                threshold + outward * (ApproachLineLayout.MarkMeters(mark, unit) * factor) + right * offset);
        }

        HideNumbersFrom(numbered);
    }

    /// <summary>Called as the heading-up minimap turns, like the runway numbers.</summary>
    public void KeepLabelsUpright()
    {
        foreach (var label in _numbers)
        {
            label.Rect.rotation = Quaternion.identity;
        }
    }

    private void HideNumbersFrom(int first)
    {
        for (var i = first; i < _numbers.Count; i++)
        {
            _numbers[i].Visible = false;
        }
    }

    /// <summary>Per frame: marks the end the Runway tool would target, or with null takes the mark away.</summary>
    public void UpdateHover(Airbase.Runway.RunwayUsage? hovered, ModSettings settings, float factor, float inverseScale)
    {
        var key = default((Vector2 Threshold, Vector2 FarEnd, float InverseScale, float StripWidth, float Width, Color Color, float Rim, Color RimColor));
        if (hovered is { } usage)
        {
            var color = settings.ApproachLineColor.Value;
            color.a = 1f;
            key = (MapPoint(usage.GetStart(), factor), MapPoint(usage.GetEnd(), factor), inverseScale,
                Mathf.Max(usage.Runway.GetWidth() * factor, settings.RunwayMinWidth.Value * inverseScale),
                settings.ApproachLineWidth.Value * 2f * inverseScale, color, settings.OutlineWidth.Value * inverseScale, settings.OutlineColor.Value);
        }

        if (key == _hoverFor)
        {
            return;
        }

        _hoverFor = key;
        _hover.Clear();
        if (key.InverseScale > 0f && key.Threshold != key.FarEnd)
        {
            var where = (key.Threshold, key.FarEnd, 1f, key.InverseScale, key.Width, key.Color, key.Rim, key.RimColor);
            var outward = (key.Threshold - key.FarEnd).normalized;
            var across = new Vector2(-outward.y, outward.x) * (key.StripWidth * 0.5f + HoverBarReach * key.InverseScale);
            AddSegment(_hover, where, key.Threshold - across, key.Threshold + across);
            for (var i = 0; i < HoverDashes; i++)
            {
                var from = key.Threshold + outward * ((HoverGap + i * (HoverDash + HoverGap)) * key.InverseScale);
                AddSegment(_hover, where, from, from + outward * (HoverDash * key.InverseScale));
            }
        }

        _hover.Apply();
    }

    private void Rebuild(((Vector2 Threshold, Vector2 FarEnd, float Factor, float InverseScale, float Width, Color Color, float Rim, Color RimColor) Where,
        (bool Line, float Length, DistanceUnit Unit, int Marks) Line,
        (bool Shown, bool Left, float Offset, float Upwind) Pattern) key)
    {
        if (key == _drawnFor)
        {
            return;
        }

        _drawnFor = key;
        _line.Clear();
        var where = key.Where;
        if (where.Factor > 0f && where.Threshold != where.FarEnd)
        {
            var outward = (where.Threshold - where.FarEnd).normalized;
            if (key.Line.Line)
            {
                AddLine(where, outward, key.Line.Length, key.Line.Unit, key.Line.Marks);
            }

            if (key.Pattern.Shown)
            {
                AddPattern(where, key.Pattern, withFinal: !key.Line.Line);
            }
        }

        _line.Apply();
    }

    /// <summary>Dashes from just clear of the aircraft's icon to the waypoint and on to the join, with a chevron there.</summary>
    private void RebuildGuidance((Vector2 Aircraft, Vector2 Waypoint, Vector2 Join, float InverseScale, float Width, Color Color, float Rim, Color RimColor) key)
    {
        if (key == _guidanceFor)
        {
            return;
        }

        _guidanceFor = key;
        _guidance.Clear();
        if (key.InverseScale > 0f)
        {
            var where = (key.Aircraft, key.Join, 1f, key.InverseScale, key.Width, key.Color, key.Rim, key.RimColor);
            var start = key.Aircraft;
            var clearance = GuidanceClearance * key.InverseScale;
            if (Vector2.Distance(start, key.Waypoint) > clearance)
            {
                start += (key.Waypoint - start).normalized * clearance;
                AddDashes(where, start, key.Waypoint);
            }

            AddDashes(where, key.Waypoint, key.Join);
            var along = key.Join != key.Waypoint ? key.Join - key.Waypoint : key.Waypoint - start;
            if (along.sqrMagnitude > 1e-6f)
            {
                AddChevron(_guidance, where, key.Join, along.normalized);
            }
        }

        _guidance.Apply();
    }

    private void AddDashes((Vector2 Threshold, Vector2 FarEnd, float Factor, float InverseScale, float Width, Color Color, float Rim, Color RimColor) where,
        Vector2 from, Vector2 to)
    {
        var length = Vector2.Distance(from, to);
        var cycle = Mathf.Max((GuidanceDash + GuidanceGap) * where.InverseScale, length / MaxGuidanceDashes);
        var dash = cycle * GuidanceDash / (GuidanceDash + GuidanceGap);
        var along = length > 1e-6f ? (to - from) / length : Vector2.zero;
        for (var at = 0f; at < length; at += cycle)
        {
            AddSegment(_guidance, where, from + along * at, from + along * Mathf.Min(at + dash, length));
        }
    }

    private void AddLine((Vector2 Threshold, Vector2 FarEnd, float Factor, float InverseScale, float Width, Color Color, float Rim, Color RimColor) where,
        Vector2 outward, float length, DistanceUnit unit, int marks)
    {
        var dashes = ApproachLineLayout.DashCount(length, unit);
        for (var i = 0; i < dashes; i++)
        {
            var (from, to) = ApproachLineLayout.Dash(i, length, unit);
            AddSegment(_line, where, where.Threshold + outward * (from * where.Factor), where.Threshold + outward * (to * where.Factor));
        }

        var across = new Vector2(-outward.y, outward.x) * (where.Width * 0.5f + MarkReach * where.InverseScale);
        for (var mark = 1; mark <= marks; mark++)
        {
            var center = where.Threshold + outward * (ApproachLineLayout.MarkMeters(mark, unit) * where.Factor);
            AddSegment(_line, where, center - across, center + across);
        }
    }

    /// <summary>The legs from the far end round to the final turn, or on to the threshold <paramref name="withFinal"/>, each with a chevron at its middle.</summary>
    private void AddPattern((Vector2 Threshold, Vector2 FarEnd, float Factor, float InverseScale, float Width, Color Color, float Rim, Color RimColor) where,
        (bool Shown, bool Left, float Offset, float Upwind) pattern, bool withFinal)
    {
        ApproachPattern.Corners(Flat(where.Threshold / where.Factor), Flat(where.FarEnd / where.Factor), pattern.Left, pattern.Offset, pattern.Upwind,
            _corners);
        var legs = withFinal ? ApproachPattern.CornerCount - 1 : ApproachPattern.CornerCount - 2;
        for (var leg = 0; leg < legs; leg++)
        {
            var from = Map(_corners[leg], where.Factor);
            var to = Map(_corners[leg + 1], where.Factor);
            if ((to - from).sqrMagnitude < 1e-6f)
            {
                continue; // a zero upwind leg
            }

            AddSegment(_line, where, from, to);
            var along = (to - from).normalized;
            AddChevron(_line, where, (from + to) * 0.5f + along * (ChevronBack * 0.5f * where.InverseScale), along);
        }
    }

    private static void AddChevron(FeatheredRectBatch batch,
        (Vector2 Threshold, Vector2 FarEnd, float Factor, float InverseScale, float Width, Color Color, float Rim, Color RimColor) where, Vector2 tip,
        Vector2 along)
    {
        var back = tip - along * (ChevronBack * where.InverseScale);
        var side = new Vector2(-along.y, along.x) * (ChevronSide * where.InverseScale);
        AddSegment(batch, where, back + side, tip);
        AddSegment(batch, where, back - side, tip);
    }

    private static void AddSegment(FeatheredRectBatch batch,
        (Vector2 Threshold, Vector2 FarEnd, float Factor, float InverseScale, float Width, Color Color, float Rim, Color RimColor) where, Vector2 from,
        Vector2 to)
    {
        var along = to - from;
        var length = along.magnitude;
        if (length > 1e-5f)
        {
            batch.Add((from + to) * 0.5f, along / length, new Vector2(length * 0.5f, where.Width * 0.5f), where.Color, where.Rim, where.RimColor,
                EdgeProfile.AntiAliasWidth * where.InverseScale);
        }
    }

    private static FeatheredRectBatch NewBatch(string name, RectTransform layer)
    {
        var batch = new GameObject(name, typeof(RectTransform)).AddComponent<FeatheredRectBatch>();
        batch.rectTransform.SetParent(layer, false);
        batch.raycastTarget = false;
        return batch;
    }

    private static FlatVector Flat(Vector2 point) => new(point.x, point.y);

    private static Vector2 Map(FlatVector meters, float factor) => new Vector2(meters.X, meters.Y) * factor;

    private static Vector2 MapPoint(Transform transform, float factor)
    {
        var global = transform.GlobalPosition();
        return new Vector2(global.x, global.z) * factor;
    }
}
