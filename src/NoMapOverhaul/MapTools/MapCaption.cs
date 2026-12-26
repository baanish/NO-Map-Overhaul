using System.Collections.Generic;
using NoMapOverhaul.Drawing;
using TMPro;
using UnityEngine;
using FlatVector = System.Numerics.Vector2;

namespace NoMapOverhaul.MapTools;

internal sealed class PilotCaptions
{
    public List<MapCaption> Labels { get; } = new();
    public List<FeatheredRectBatch> Paths { get; } = new();
    public (Vector3 Min, Vector3 Max)? Wind { get; set; }
    private int _lastCount;
    public bool Changed { get; set; }
    public bool NeedsPlacement => Changed || _lastCount != Labels.Count;

    public void Placed()
    {
        Changed = false;
        _lastCount = Labels.Count;
    }

    public void Clear()
    {
        Labels.Clear();
        Paths.Clear();
        Wind = null;
    }
}

internal sealed class MapCaption : MapText
{
    private Vector2 _anchor;
    private Vector2 _offset;
    private bool _placed;
    private Vector3 _lastPosition;
    private Vector2 _pivotOffset;

    public MapCaption(string name, Transform parent, Vector2 pivot, TextAlignmentOptions alignment)
        : base(name, parent, pivot, alignment) { }

    public PlacedLabel Placement { get; } = new();

    public void Position(PilotCaptions? captions, PilotRole role, Vector2 anchor, Vector2 offset, float inverseScale,
        Vector2 symbols = default)
    {
        if (captions == null)
        {
            _placed = false;
            TransformWrites.SetLocalPosition(Rect, anchor + offset * inverseScale);
            return;
        }

        var text = PlacementSize;
        var size = new Vector2(text.x + symbols.x, Mathf.Max(text.y, symbols.y)) * 0.5f;
        if (role == PilotRole.Painted)
        {
            var right = Rect.rotation * Vector3.right;
            var x = Mathf.Abs(right.x);
            var y = Mathf.Abs(right.y);
            size = new Vector2(x * size.x + y * size.y, y * size.x + x * size.y) * (Rect.localScale.x / inverseScale);
        }
        var half = new FlatVector(size.x, size.y);
        var point = anchor / inverseScale;
        captions.Changed |= !_placed || _anchor != point || _offset != offset || Placement.Role != role ||
                            Placement.Order != captions.Labels.Count || Placement.FullHalf != half;
        _anchor = point;
        _offset = offset;
        Placement.Role = role;
        Placement.Order = captions.Labels.Count;
        Placement.HalfSize = half;
        _pivotOffset = role == PilotRole.Airbase ? new Vector2(-symbols.x / 2f, PreferredSize.y / 2f) : default;
        captions.Labels.Add(this);
    }

    public void TurnUpright(Quaternion rotation)
    {
        var point = rotation * _anchor;
        var offset = rotation * _offset;
        Placement.Anchor = LabelAnchor.Note(new FlatVector(point.x, point.y));
        Placement.Offset = new FlatVector(offset.x, offset.y);
    }

    public void Apply(Quaternion toMap, float inverseScale)
    {
        var center = Placement.Center;
        var position = toMap * ((new Vector2(center.X, center.Y) + _pivotOffset) * inverseScale);
        if (_placed && _lastPosition == position) return;
        _placed = true;
        _lastPosition = position;
        TransformWrites.SetLocalPosition(Rect, position);
    }
}
