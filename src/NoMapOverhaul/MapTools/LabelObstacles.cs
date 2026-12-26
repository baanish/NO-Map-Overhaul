using System.Collections.Generic;
using TMPro;
using UnityEngine;
using FlatVector = System.Numerics.Vector2;

namespace NoMapOverhaul.MapTools;

/// <summary>
/// Boxes in upright icon units around unit icons, grid labels and the map tools menu. In ATC mode the runway numbers
/// and airbase names are obstacles too. On the pilot's maps they take part in placement instead.
/// </summary>
internal sealed class LabelObstacles
{
    /// <summary>How the mod's other map layers are named. Their text is runway numbers and airbase names.</summary>
    private const string ModLayerPrefix = "Baanish";

    private readonly Vector3[] _corners = new Vector3[4];
    private readonly List<TextMeshProUGUI> _modTexts = new();
    private readonly List<UnityEngine.UI.Text> _gridTexts = new();
    private readonly List<AirbaseMapIcon> _bases = new();
    private Transform? _airbaseLayer;
    private int _baseCount = -1;
    private readonly List<MapIcon> _scan = new();
    private List<LabelBox> _shown = new(), _building = new();
    private Quaternion _scanRotation, _shownRotation;
    private int _read;
    public bool Reading => _read < _scan.Count;
    public bool Ready { get; private set; }

    public void BeginIcons(DynamicMap map, Quaternion rotation, bool visible)
    {
        _scan.Clear();
        if (visible) _scan.AddRange(map.mapIcons);
        _scanRotation = rotation;
        _building.Clear();
        _read = 0;
        Ready = !Reading;
    }

    public void ReadIcons(DynamicMap map, Transform layer, float inverseScale, LabelLayout layout, bool all = false)
    {
        var toLayer = new WorldToLayer(layer, _scanRotation);
        var scale = 1f / inverseScale;
        var unitScale = map.mapDisplayFactor * scale;
        var iconScale = 18f * Mathf.Max(1, SceneSingleton<MapOptions>.i.iconSize);
        var end = all ? _scan.Count : Mathf.Min(_read + 56, _scan.Count);
        for (; _read < end; _read++)
        {
            var icon = _scan[_read];
            if (icon == null || icon.iconImage == null) continue;
            var rect = icon.iconImage.rectTransform;
            var at = toLayer.Point(rect.position) * scale;
            if (icon is UnitMapIcon { unit: { definition: { } type } unit })
            {
                var reach = iconScale * Mathf.Max(1, type.mapIconSize);
                if (unit is Building) reach = Mathf.Max(reach, Mathf.Max(type.width, type.length) * unitScale);
                if (!layout.NearCaption(at.x, at.y, reach + LabelLayout.IconMargin)) continue;
            }
            if (!icon.iconImage.isActiveAndEnabled) continue;
            _building.Add(toLayer.Icon(rect, at, scale));
        }
        Ready = !Reading;
    }

    public void ApplyIcons(LabelLayout layout, Quaternion rotation)
    {
        if (Ready)
        {
            (_shown, _building) = (_building, _shown);
            _shownRotation = _scanRotation;
            Ready = false;
        }
        if (_shownRotation.Equals(rotation))
        {
            foreach (var box in _shown) layout.AddIcon(box);
            return;
        }

        var right = rotation * Quaternion.Inverse(_shownRotation) * Vector3.right;
        foreach (var box in _shown)
        {
            var center = (box.Min + box.Max) * 0.5f;
            var turned = new FlatVector(center.X * right.x - center.Y * right.y, center.X * right.y + center.Y * right.x);
            layout.AddIcon(LabelBox.Around(turned, (box.Max - box.Min) * 0.5f));
        }
    }

    /// <param name="layer">The drawings layer; its parent holds the other map layers first, then the icons.</param>
    /// <param name="screenAreas">Rects fixed on screen, such as the rail. Inactive ones are skipped.</param>
    public void Collect(DynamicMap map, Transform layer, float inverseScale, IReadOnlyList<RectTransform> screenAreas, List<LabelBox> into,
        Quaternion? pilotRotation = null, (Vector3 Min, Vector3 Max)? wind = null)
    {
        into.Clear();
        var toLayer = new WorldToLayer(layer, pilotRotation ?? Quaternion.identity);
        if (wind is { } compass && DynamicMap.mapMaximized)
            into.Add(ToIconUnits(toLayer.Point(compass.Min), toLayer.Point(compass.Max), inverseScale).Grown(LabelLayout.IconMargin));
        var icons = map.mapIcons;
        for (var i = 0; pilotRotation == null && i < icons.Count; i++)
        {
            var icon = icons[i];
            if (icon != null && icon.isActiveAndEnabled && icon.iconImage != null && icon.iconImage.enabled)
            {
                into.Add(Corners(icon.iconImage.rectTransform, toLayer, inverseScale).Grown(LabelLayout.IconMargin));
            }
        }

        if (pilotRotation != null && DynamicMap.mapMaximized && SceneSingleton<MapOptions>.i is { showAirbaseIcon: true })
        {
            if (_airbaseLayer == null && map.GetComponentInChildren<AirbaseMapIcon>() is { } first)
                _airbaseLayer = first.transform.parent;
            if (_airbaseLayer != null)
            {
                if (_baseCount != _airbaseLayer.childCount || _bases.Count > 0 && _bases[0] == null)
                {
                    _baseCount = _airbaseLayer.childCount;
                    _airbaseLayer.GetComponentsInChildren(true, _bases);
                }
                foreach (var icon in _bases)
                {
                    if (icon != null && icon.isActiveAndEnabled && icon.iconImage != null && icon.iconImage.enabled)
                        into.Add(Corners(icon.iconImage.rectTransform, toLayer, inverseScale));
                }
            }
        }

        var parent = layer.parent;
        for (var i = 0; pilotRotation == null && i < parent.childCount; i++)
        {
            var child = parent.GetChild(i);
            if (child == layer)
            {
                continue;
            }

            // The mod's layers keep the first slots, before the game's icons. Stopping at the first icon matters: reading
            // a name allocates a new string, and the busiest maps hold hundreds of icons.
            if (!child.name.StartsWith(ModLayerPrefix, System.StringComparison.Ordinal))
            {
                break;
            }

            if (!child.gameObject.activeInHierarchy)
            {
                continue;
            }

            child.GetComponentsInChildren(false, _modTexts);
            foreach (var text in _modTexts)
            {
                if (text.enabled)
                {
                    var bounds = text.textBounds;
                    if (bounds.size.x > 0f)
                    {
                        into.Add(Box(text.transform, bounds.min, bounds.max, toLayer, inverseScale));
                    }
                }
            }
        }

        if (map.gridLabels != null)
        {
            map.gridLabels.GetComponentsInChildren(false, _gridTexts);
            foreach (var text in _gridTexts)
            {
                // The game sizes each grid label's rect at the default 100 units, far wider than its one or two letters.
                var center = text.rectTransform.rect.center;
                var half = new Vector2((text.text.Length * 0.6f + 0.4f) * text.fontSize, 1.2f * text.fontSize) * 0.5f;
                into.Add(Box(text.transform, center - half, center + half, toLayer, inverseScale));
            }
        }

        for (var i = 0; i < screenAreas.Count; i++)
        {
            var area = screenAreas[i];
            if (area != null && area.gameObject.activeInHierarchy)
            {
                into.Add(Corners(area, toLayer, inverseScale));
            }
        }
    }

    private LabelBox Corners(RectTransform rect, in WorldToLayer toLayer, float inverseScale)
    {
        rect.GetWorldCorners(_corners);
        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);
        foreach (var corner in _corners)
        {
            var local = toLayer.Point(corner);
            min = Vector2.Min(min, local);
            max = Vector2.Max(max, local);
        }

        return ToIconUnits(min, max, inverseScale);
    }

    private static LabelBox Box(Transform space, Vector2 min, Vector2 max, in WorldToLayer toLayer, float inverseScale)
    {
        var a = toLayer.Point(space.TransformPoint(min));
        var b = toLayer.Point(space.TransformPoint(max));
        return ToIconUnits(Vector2.Min(a, b), Vector2.Max(a, b), inverseScale);
    }

    private static LabelBox ToIconUnits(Vector2 min, Vector2 max, float inverseScale) =>
        new(new FlatVector(min.x, min.y) / inverseScale, new FlatVector(max.x, max.y) / inverseScale);

    private readonly struct WorldToLayer
    {
        private readonly Vector3 _x, _y, _z, _origin;

        public WorldToLayer(Transform layer, Quaternion rotation)
        {
            _x = rotation * layer.InverseTransformVector(Vector3.right);
            _y = rotation * layer.InverseTransformVector(Vector3.up);
            _z = rotation * layer.InverseTransformVector(Vector3.forward);
            _origin = rotation * layer.InverseTransformPoint(Vector3.zero);
        }

        public Vector2 Point(Vector3 point) => new(
            _x.x * point.x + _y.x * point.y + _z.x * point.z + _origin.x,
            _x.y * point.x + _y.y * point.y + _z.y * point.z + _origin.y);

        public LabelBox Icon(RectTransform rect, Vector2 at, float scale)
        {
            var m = rect.localToWorldMatrix;
            var size = rect.rect;
            var xx = (_x.x * m.m00 + _y.x * m.m10 + _z.x * m.m20) * scale;
            var xy = (_x.y * m.m00 + _y.y * m.m10 + _z.y * m.m20) * scale;
            var yx = (_x.x * m.m01 + _y.x * m.m11 + _z.x * m.m21) * scale;
            var yy = (_x.y * m.m01 + _y.y * m.m11 + _z.y * m.m21) * scale;
            var pivot = size.center;
            var center = new FlatVector(at.x + xx * pivot.x + yx * pivot.y, at.y + xy * pivot.x + yy * pivot.y);
            var half = new FlatVector(Mathf.Abs(xx) * size.width + Mathf.Abs(yx) * size.height,
                Mathf.Abs(xy) * size.width + Mathf.Abs(yy) * size.height) * 0.5f;
            return LabelBox.Around(center, half).Grown(LabelLayout.IconMargin);
        }
    }
}
