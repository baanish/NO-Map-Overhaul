using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace NoMapOverhaul.Hud;

/// <summary>
/// Shows range and relative altitude left of the triangle of the friendly aircraft the game names near the HUD's aim
/// (<see cref="AllyInfo"/>), and closure and a rough ETA right of it. The game centres its own label, the name and type
/// padded with blank lines, on the friendly's marker and moves it there every frame. The two readout texts are children of
/// that label, so they move with it, and copy its font, material, size and colour, and they show exactly while the game's
/// label does. The game's label itself is left as the game wrote it. The game only ever hovers its own faction's
/// aircraft, and the readout checks the faction again, so an enemy or neutral never gets one.
/// </summary>
internal sealed class FormationHover
{
    private const float RefreshSeconds = 0.25f;

    /// <summary>From the marker's centre to each readout text's near edge, in the HUD canvas's units: clear of the triangle.</summary>
    private const float BesideMarker = 40f;

    private static readonly FieldInfo? LabelField = AccessTools.DeclaredField(typeof(AllyInfo), "hoveredAllyInfo");
    private static readonly FieldInfo? AllyField = AccessTools.DeclaredField(typeof(AllyInfo), "hoveredAlly");

    private readonly ModSettings _settings;
    private AllyInfo? _allyInfo;
    private TextMeshProUGUI? _label;
    private TextMeshProUGUI? _left;
    private TextMeshProUGUI? _right;
    private Aircraft? _shownAlly;
    private float _nextRefreshTime;
    private float _nextSearchTime;

    public FormationHover(ModSettings settings) => _settings = settings;

    /// <summary>False when this game version renamed the hover label's fields: no readout.</summary>
    public static bool FieldsFound => LabelField is not null && AllyField is not null;

    public void Update()
    {
        if (!_settings.FormationInfo.Value || !FieldsFound)
        {
            Reset();
            return;
        }

        if (!EnsureReadout())
        {
            return;
        }

        var ally = _label!.enabled ? AllyField!.GetValue(_allyInfo) as Aircraft : null;
        if (ally == null)
        {
            SetShown(false);
            return;
        }

        if (ally == _shownAlly && Time.unscaledTime < _nextRefreshTime)
        {
            return;
        }

        _nextRefreshTime = Time.unscaledTime + RefreshSeconds;
        _shownAlly = ally;
        var hud = SceneSingleton<CombatHUD>.i;
        var own = hud != null ? hud.aircraft : null;
        if (hud == null || own == null || ally.disabled || ally.NetworkHQ == null || ally.NetworkHQ != own.NetworkHQ || hud.jamAccumulation != 0f || hud.GetTargetList().Contains(ally))
        {
            SetShown(false);
            return;
        }

        var state = FormationReadout.Measure(Numerics(ally.GlobalPosition() - own.GlobalPosition()), Numerics(own.rb.velocity), Numerics(ally.rb.velocity));
        var units = PlayerSettings.unitSystem == PlayerSettings.UnitSystem.Metric ? FormationUnits.Metric : FormationUnits.Imperial;
        Refresh(_left!, FormationReadout.PositionLines(state, units));
        Refresh(_right!, FormationReadout.RateLines(state, units));
        SetShown(true);
    }

    /// <summary>Takes the readout down; the next update finds the HUD again and builds a new one.</summary>
    public void Reset()
    {
        if (_left != null)
        {
            Object.Destroy(_left.gameObject);
        }

        if (_right != null)
        {
            Object.Destroy(_right.gameObject);
        }

        _allyInfo = null;
        _label = null;
        _left = null;
        _right = null;
        _shownAlly = null;
    }

    private void Refresh(TextMeshProUGUI text, string value)
    {
        if (text.text != value)
        {
            text.text = value;
        }

        text.fontSize = _label!.fontSize;
        text.color = _label.color;
    }

    private void SetShown(bool shown)
    {
        if (!shown)
        {
            _shownAlly = null;
        }

        if (_left!.enabled != shown)
        {
            _left.enabled = shown;
            _right!.enabled = shown;
        }
    }

    /// <summary>A new mission destroys the HUD, and the <see cref="AllyInfo"/> on it, taking the readout with it, so a lost one is looked for again at most once a second.</summary>
    private bool EnsureReadout()
    {
        if (_allyInfo != null && _label != null && _left != null && _right != null)
        {
            return true;
        }

        Reset();
        if (Time.unscaledTime < _nextSearchTime)
        {
            return false;
        }

        _nextSearchTime = Time.unscaledTime + 1f;
        var allyInfo = Object.FindObjectOfType<AllyInfo>();
        if (allyInfo == null || LabelField!.GetValue(allyInfo) is not TextMeshProUGUI label)
        {
            return false;
        }

        _allyInfo = allyInfo;
        _label = label;
        _left = CreateText(label, "BaanishFormationLeft", 1f, -BesideMarker, TextAlignmentOptions.MidlineRight);
        _right = CreateText(label, "BaanishFormationRight", 0f, BesideMarker, TextAlignmentOptions.MidlineLeft);
        return true;
    }

    /// <summary>A hidden text in the label's font, its near edge <paramref name="x"/> units from the label's centre.</summary>
    private static TextMeshProUGUI CreateText(TextMeshProUGUI label, string name, float pivotX, float x, TextAlignmentOptions alignment)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(label.transform, false);
        rect.pivot = new Vector2(pivotX, 0.5f);
        rect.sizeDelta = new Vector2(300f, 100f);
        rect.localPosition = new Vector3(x, 0f, 0f);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = label.font;
        text.fontSharedMaterial = label.fontSharedMaterial;
        text.fontStyle = label.fontStyle;
        text.raycastTarget = false;
        text.richText = false;
        text.enableWordWrapping = false;
        text.alignment = alignment;
        text.enabled = false;
        return text;
    }

    private static System.Numerics.Vector3 Numerics(Vector3 vector) => new(vector.x, vector.y, vector.z);
}
