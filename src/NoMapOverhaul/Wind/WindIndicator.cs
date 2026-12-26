using System.Reflection;
using HarmonyLib;
using NoMapOverhaul.Drawing;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.Relief;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NoMapOverhaul.Wind;

/// <summary>
/// A small compass in the full map's bottom-right corner, left of the game's grid square labels: a ring with a tick at
/// each cardinal point, the north one longer, an arrow pointing where the wind blows, and the wind's "from" bearing and
/// speed below it (<see cref="WindReadout"/>). A dot stands in for the arrow when the wind is calm. It reads the game's
/// mean wind, <c>LevelInfo.GetWind()</c>: the mission's heading and speed, synced to every player, which drifts when the
/// mission sets a random heading and can be changed by mission events. The gusts the game adds at each position are
/// left out, as they would only make the arrow twitch. The full map is always north up, so the arrow needs no turning
/// with the map. The compass uses the game's grid label size and colour.
/// </summary>
internal sealed class WindIndicator
{
    private const float RefreshSeconds = 0.25f;

    /// <summary>
    /// The compass centre, in the map background's units from the map's centre: the map is 900 units square and clips
    /// at its edge. The game's grid square lines end at x = 428 and fill the corner from 15 to 67.5 units above the
    /// bottom edge, so the ring and its label stand right-aligned to them, just above.
    /// </summary>
    private static readonly Vector2 Center = new(428f - Radius, -320f);

    private const float Radius = 16f;
    private const float Tick = 4f;
    private const float NorthTick = 6f;
    private const float LabelBelow = 28f;
    private const float HalfWidth = 0.75f;
    private const float RimWidth = 0.75f;
    private const float Feather = 0.75f;

    private static readonly Color32 Rim = new(0x03, 0x14, 0x0A, 150);
    private static readonly FieldInfo? GridLabelField = AccessTools.DeclaredField(typeof(GridLabels), "gridAircraft");

    private readonly ModSettings _settings;
    private DynamicMap? _map;
    private RectTransform? _root;
    private StrokeGraphic? _rose;
    private MapText? _label;
    private Text? _gridLabel;
    private float _nextRefreshTime;
    private int _drawnBearing = int.MinValue;
    private Color32 _drawnColor;
    private LightDial? _dial;
    private StrokeGraphic? _light;
    private MapText? _bearing;
    private int _lightAngle = -1;
    private bool _showLight;

    public WindIndicator(ModSettings settings) => _settings = settings;

    public (Vector3 Min, Vector3 Max)? Bounds
    {
        get
        {
            if (_root == null || !_root.gameObject.activeInHierarchy || _label == null) return null;
            var size = _label.PlacementSize;
            var lowerLeft = _label.Rect.TransformPoint(new Vector2(-size.x, -size.y / 2f));
            var min = Vector3.Min(lowerLeft, _root.TransformPoint(-Vector2.one * Radius));
            if (_dial == null) return (min, _root.TransformPoint(Vector2.one * Radius));
            var hit = (RectTransform)_dial.transform;
            var left = _bearing!.Rect.TransformPoint(Vector2.left * _bearing.PlacementSize.x);
            return (Vector3.Min(min, Vector3.Min(left, hit.TransformPoint(hit.rect.min))), hit.TransformPoint(hit.rect.max));
        }
    }

    public void Update(TextMeshProUGUI? hudStyle)
    {
        var map = SceneSingleton<DynamicMap>.i;
        var level = NetworkSceneSingleton<LevelInfo>.i;
        if (map == null || level == null || !DynamicMap.mapMaximized || GridLabelField is null)
        {
            SetShown(false);
            return;
        }

        if (!EnsureBuilt(map))
        {
            return;
        }

        SetShown(true);
        if (_showLight) UpdateLight(map, hudStyle);
        if (Time.unscaledTime < _nextRefreshTime)
        {
            return;
        }

        _nextRefreshTime = Time.unscaledTime + RefreshSeconds;
        var wind = level.GetWind();
        var readout = WindReadout.From(wind.x, wind.z);
        var unit = NavFormat.Resolve(_settings.MapToolUnits.Value, PlayerSettings.unitSystem == PlayerSettings.UnitSystem.Metric);
        var text = readout.Text(unit);
        Color32 color = _gridLabel!.color;
        _label!.Set(text, _gridLabel.fontSize, color, hudStyle);

        var bearing = readout.Calm ? -1 : NavFormat.RoundBearing(readout.DownwindDegrees);
        if (bearing != _drawnBearing || !color.Equals(_drawnColor))
        {
            _drawnBearing = bearing;
            _drawnColor = color;
            DrawRose(_rose!, bearing, color);
        }
    }

    /// <summary>Takes the compass down; the next update builds a new one.</summary>
    public void Reset()
    {
        if (_root != null)
        {
            Object.Destroy(_root.gameObject);
        }

        _map = null;
        _root = null;
        _rose = null;
        _label = null;
        _gridLabel = null;
        ClearLight();
        _drawnBearing = int.MinValue;
    }

    private void SetShown(bool shown)
    {
        if (_root != null && _root.gameObject.activeSelf != shown)
        {
            if (shown) _root.SetAsLastSibling();
            _root.gameObject.SetActive(shown);
        }
    }

    public void ShowLight(bool visible)
    {
        _showLight = visible;
        if (visible) return;
        if (_dial != null) Object.Destroy(_dial.gameObject);
        ClearLight();
    }

    private void ClearLight()
    {
        _dial = null;
        _light = null;
        _bearing = null;
        _lightAngle = -1;
    }

    private void UpdateLight(DynamicMap map, TextMeshProUGUI? hudStyle)
    {
        if (_dial == null)
        {
            var hit = NewRect("Light", _root!);
            hit.anchoredPosition = new Vector2(0f, 64f);
            hit.sizeDelta = new Vector2(68f, 42f);
            hit.gameObject.AddComponent<Image>().color = Color.clear;
            _dial = hit.gameObject.AddComponent<LightDial>();
            _light = NewRect("Compass", hit).gameObject.AddComponent<StrokeGraphic>();
            _light.raycastTarget = false;
            _bearing = new MapText("Bearing", hit, new Vector2(1f, 0.5f), TextAlignmentOptions.Right);
            _bearing.Rect.localPosition = new Vector3(Radius, -LabelBelow, 0f);
            _bearing.Rect.localScale = _gridLabel!.transform.localScale;
        }

        var angle = MapLight.Bearing(_settings.LightBearing.Value);
        int step = _dial.TakeStep();
        if (step != 0)
        {
            MapToolInput.CancelPan(map);
            angle = MapLight.Bearing(angle + step * MapLight.Step);
            _settings.LightBearing.Value = angle;
        }

        Color32 color = _gridLabel!.color;
        if (_lightAngle == angle && color.Equals(_drawnColor)) return;
        _lightAngle = angle;
        DrawRose(_light!, angle, color, light: true);
        _bearing!.Set($"LIGHT {angle:000}°", _gridLabel.fontSize, color, hudStyle);
    }

    /// <summary>A new mission brings a new map and destroys the old one with the compass on it.</summary>
    private bool EnsureBuilt(DynamicMap map)
    {
        if (map == _map && _root != null)
        {
            return true;
        }

        Reset();
        if (map.gridLabels == null || GridLabelField!.GetValue(map.gridLabels) is not Text gridLabel)
        {
            return false;
        }

        _map = map;
        _gridLabel = gridLabel;
        _root = NewRect("BaanishWindIndicator", map.mapBackground.transform);
        _root.localPosition = Center;
        _root.SetAsLastSibling();

        _rose = NewRect("Rose", _root).gameObject.AddComponent<StrokeGraphic>();
        _rose.raycastTarget = false;

        _label = new MapText("Speed", _root, new Vector2(1f, 0.5f), TextAlignmentOptions.Right);
        _label.Rect.localPosition = new Vector3(Radius, -LabelBelow, 0f);
        _label.Rect.localScale = gridLabel.transform.localScale;
        _nextRefreshTime = 0f;
        return true;
    }

    /// <summary>The ring, the cardinal ticks, and the downwind arrow, or a dot for a calm, around the root's origin.</summary>
    private static void DrawRose(StrokeGraphic rose, int downwind, Color32 color, bool light = false)
    {
        rose.Clear();
        const int segments = 48;
        for (var i = 0; i < segments; i++)
        {
            var angle = i * Mathf.PI * 2f / segments;
            rose.AddPoint(new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * Radius);
        }

        rose.EndStroke(true, HalfWidth, color, RimWidth, Rim, Feather);
        for (var i = 0; i < 4; i++)
        {
            var direction = Direction(i * 90f);
            rose.AddPoint(direction * Radius);
            rose.AddPoint(direction * (Radius - (i == 0 ? NorthTick : Tick)));
            rose.EndStroke(false, HalfWidth, color, RimWidth, Rim, Feather);
        }

        if (light)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                rose.AddPoint(new Vector2(23f * side, -5f));
                rose.AddPoint(new Vector2(28f * side, 0f));
                rose.AddPoint(new Vector2(23f * side, 5f));
                rose.EndStroke(false, HalfWidth, color, RimWidth, Rim, Feather);
            }
            var sun = Direction(downwind);
            rose.AddPoint(-sun * 5f);
            rose.AddPoint(sun * 7f);
            rose.EndStroke(false, HalfWidth, color, RimWidth, Rim, Feather);
            rose.AddPoint(sun * 10f);
            rose.EndStroke(false, 3f, color, RimWidth, Rim, Feather);
        }
        else if (downwind < 0)
        {
            rose.AddPoint(Vector2.zero);
            rose.EndStroke(false, HalfWidth * 2.5f, color, RimWidth, Rim, Feather);
        }
        else
        {
            var along = Direction(downwind);
            var across = new Vector2(along.y, -along.x);
            var tip = along * (Radius - 5f);
            rose.AddPoint(-along * (Radius - 5f));
            rose.AddPoint(tip);
            rose.EndStroke(false, HalfWidth, color, RimWidth, Rim, Feather);
            rose.AddPoint(tip - along * 5f + across * 3.5f);
            rose.AddPoint(tip);
            rose.AddPoint(tip - along * 5f - across * 3.5f);
            rose.EndStroke(false, HalfWidth, color, RimWidth, Rim, Feather);
        }

        rose.Apply();
    }

    /// <summary>A unit vector for a bearing, clockwise from up.</summary>
    private static Vector2 Direction(float degrees) =>
        new(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad));

    private static RectTransform NewRect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }
}
