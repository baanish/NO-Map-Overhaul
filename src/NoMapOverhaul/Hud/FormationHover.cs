using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using NoMapOverhaul.Drawing;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;

namespace NoMapOverhaul.Hud;

/// <summary>
/// Shows range and relative altitude left of the triangle of the friendly aircraft the game names near the HUD's aim
/// (<see cref="AllyInfo"/>), and closure and a rough ETA right of it. The two readout texts sit on a holder that is a
/// child of the game's label, so they move with it, in its font and size and the theme's friendly colour, and they show
/// while the label does and the friendly is within range. The game's label itself is left as the game wrote it. Vanilla Icons Plus can stop the
/// game naming friendlies (its Disable Vanilla Friendly Hover Names skips <c>AllyInfo.UpdateAllyInfoOnHover</c>); while
/// it does, the readout makes the game's pick itself, by the game's rule, and puts the holder on the friendly's marker as
/// the game would put its label. The game only ever hovers its own faction's aircraft, and the readout checks the faction
/// again, so an enemy or neutral never gets one.
/// </summary>
internal sealed class FormationHover
{
    private const float RefreshSeconds = 0.25f;

    /// <summary>From the marker's centre to each readout text's near edge, in the HUD canvas's units: clear of the triangle.</summary>
    private const float BesideMarker = 40f;

    /// <summary>The game names a hovered friendly only while its marker is within 200 units of the HUD's centre (<c>AllyInfo.UpdateAllyInfoOnHover</c>).</summary>
    private const float NameRadiusSquared = 40000f;

    private const string VanillaIconsPlusGuid = "com.hellcat92.vanillaiconsplus";

    private static readonly FieldInfo? LabelField = AccessTools.DeclaredField(typeof(AllyInfo), "hoveredAllyInfo");
    private static readonly FieldInfo? AllyField = AccessTools.DeclaredField(typeof(AllyInfo), "hoveredAlly");
    private static readonly AccessTools.FieldRef<AllyInfo, Aircraft>? AllyRef =
        AllyField is { FieldType: var type } && type == typeof(Aircraft)
            ? AccessTools.FieldRefAccess<AllyInfo, Aircraft>(AllyField)
            : null;

    private readonly ModSettings _settings;
    private AllyInfo? _allyInfo;
    private TextMeshProUGUI? _label;
    private RectTransform? _holder;
    private TextMeshProUGUI? _left;
    private TextMeshProUGUI? _right;
    private Aircraft? _refreshedAlly;
    private Aircraft? _pickedAlly;
    private float _nextRefreshTime;
    private float _nextPickTime;
    private float _nextSearchTime;
    private bool _hoverNameSettingLooked;
    private ConfigEntry<bool>? _hoverNameOff;

    public FormationHover(ModSettings settings) => _settings = settings;

    /// <summary>The aircraft the readout is showing on under the game's own name label, or 0, so a track's HUD block can leave out what the two already show.</summary>
    public static uint ShownUnitId { get; private set; }

    /// <summary>False when this game version renamed the hover label's fields: no readout.</summary>
    public static bool FieldsFound => LabelField is not null && AllyField is not null;

    public void Update()
    {
        if (!_settings.FormationInfo.Value || !FieldsFound)
        {
            Reset();
            return;
        }

        var hud = SceneSingleton<CombatHUD>.i;
        var own = hud != null ? hud.aircraft : null;
        if (!EnsureReadout(hud))
        {
            return;
        }

        Aircraft? ally = null;
        if (hud != null && own != null && own.NetworkHQ != null)
        {
            if (HoverNameOff())
            {
                ally = PlaceOnOwnPick(hud, own);
            }
            else
            {
                if (_holder!.localPosition != Vector3.zero)
                {
                    _holder.localPosition = Vector3.zero;
                }

                ally = _label!.enabled
                    ? AllyRef != null ? AllyRef(_allyInfo!) : AllyField!.GetValue(_allyInfo) as Aircraft
                    : null;
            }
        }

        if (ally == null)
        {
            _refreshedAlly = null;
            SetShown(null);
            return;
        }

        if (ally == _refreshedAlly && Time.unscaledTime < _nextRefreshTime)
        {
            return;
        }

        if (ally.disabled || ally.NetworkHQ == null || ally.NetworkHQ != own!.NetworkHQ || hud!.jamAccumulation != 0f || hud.GetTargetList().Contains(ally))
        {
            _refreshedAlly = null;
            SetShown(null);
            return;
        }

        _nextRefreshTime = Time.unscaledTime + RefreshSeconds;
        _refreshedAlly = ally;
        var state = FormationReadout.Measure(Numerics(ally.GlobalPosition() - own.GlobalPosition()), Numerics(own.rb.linearVelocity), Numerics(ally.rb.linearVelocity));
        if (!FormationRange.Includes(state.RangeMeters, _settings.FormationRangeNm.Value))
        {
            SetShown(null);
            return;
        }

        var units = PlayerSettings.unitSystem == PlayerSettings.UnitSystem.Metric ? FormationUnits.Metric : FormationUnits.Imperial;
        var color = ThemeManager.Active?.ColorTheme.HudUnitFriendly ?? _label!.color;
        color.a = 1f;
        Refresh(_left!, FormationReadout.PositionLines(state, units), color);
        Refresh(_right!, FormationReadout.RateLines(state, units), color);
        SetShown(ally);
    }

    /// <summary>
    /// While the game's hover name is off, stands in for it: the game's pick every half second, made here four times a
    /// second, and its label's place on the marker, set every frame. Null while the game would hide its label.
    /// </summary>
    private Aircraft? PlaceOnOwnPick(CombatHUD hud, Aircraft own)
    {
        if (Time.unscaledTime >= _nextPickTime)
        {
            _nextPickTime = Time.unscaledTime + RefreshSeconds;
            var pick = PickAlly(own);
            _pickedAlly = pick != null && hud.TryGetMarker(pick, out var pickMarker) && pickMarker.GetLocalPosition().sqrMagnitude < NameRadiusSquared ? pick : null;
        }

        if (_pickedAlly == null || !hud.TryGetMarker(_pickedAlly, out var marker) || marker.image == null || hud.jamAccumulation != 0f || hud.GetTargetList().Contains(_pickedAlly))
        {
            return null;
        }

        TransformWrites.SetPosition(_holder!, marker.image.transform.position);
        return _pickedAlly;
    }

    /// <summary>The game's hover pick (<c>AllyInfo.UpdateAllyInfoOnHover</c>): the faction's aircraft closest to the camera's forward, if any is ahead of it.</summary>
    private static Aircraft? PickAlly(Aircraft own)
    {
        var camera = SceneSingleton<CameraStateManager>.i;
        if (camera == null)
        {
            return null;
        }

        var forward = camera.transform.forward;
        var eye = camera.transform.GlobalPosition();
        Aircraft? best = null;
        var bestDot = 0f;
        foreach (var aircraft in UnitRegistry.allAircraft)
        {
            if (aircraft == own || aircraft.NetworkHQ != own.NetworkHQ)
            {
                continue;
            }

            var dot = Vector3.Dot(forward, FastMath.NormalizedDirection(eye, aircraft.GlobalPosition()));
            if (dot > bestDot)
            {
                bestDot = dot;
                best = aircraft;
            }
        }

        return best;
    }

    /// <summary>Vanilla Icons Plus's Disable Vanilla Friendly Hover Names, read live; false without that mod.</summary>
    private bool HoverNameOff()
    {
        if (!_hoverNameSettingLooked)
        {
            _hoverNameSettingLooked = true;
            if (Chainloader.PluginInfos.TryGetValue(VanillaIconsPlusGuid, out var info) && info.Instance != null)
            {
                info.Instance.Config.TryGetEntry("Settings", "Disable Vanilla Friendly Hover Names", out _hoverNameOff);
            }
        }

        return _hoverNameOff?.Value == true;
    }

    /// <summary>Takes the readout down; the next update finds the HUD again and builds a new one.</summary>
    public void Reset()
    {
        if (_holder != null)
        {
            Object.Destroy(_holder.gameObject);
        }

        _allyInfo = null;
        _label = null;
        _holder = null;
        _left = null;
        _right = null;
        _refreshedAlly = null;
        _pickedAlly = null;
        ShownUnitId = 0;
    }

    private void Refresh(TextMeshProUGUI text, string value, Color color)
    {
        if (text.text != value)
        {
            text.text = value;
        }

        var fontSize = _label!.fontSize;
        if (text.fontSize != fontSize)
        {
            text.fontSize = fontSize;
        }

        if (text.color != color)
        {
            text.color = color;
        }
    }

    private void SetShown(Aircraft? ally)
    {
        var shown = ally != null;
        ShownUnitId = ally != null && !HoverNameOff() ? ally.persistentID.Id : 0;

        if (_left!.enabled != shown)
        {
            _left.enabled = shown;
            _right!.enabled = shown;
        }
    }

    /// <summary>
    /// Only look for the readout while in an aircraft, and then on the HUD's icon layer, where the game keeps it, rather
    /// than across the whole scene, which costs milliseconds in a busy mission. Retry at most once a second until
    /// leaving the aircraft.
    /// </summary>
    private bool EnsureReadout(CombatHUD? hud)
    {
        var inAircraft = hud != null && hud.aircraft != null;
        if (!inAircraft)
        {
            _nextSearchTime = 0f;
        }

        if (_allyInfo != null && _label != null && _holder != null && _left != null && _right != null)
        {
            return true;
        }

        Reset();
        if (!inAircraft || Time.unscaledTime < _nextSearchTime)
        {
            return false;
        }

        _nextSearchTime = Time.unscaledTime + 1f;
        var allyInfo = FindAllyInfo(hud!);
        if (allyInfo == null || LabelField!.GetValue(allyInfo) is not TextMeshProUGUI label)
        {
            return false;
        }

        _allyInfo = allyInfo;
        _label = label;
        _holder = new GameObject("BaanishFormation", typeof(RectTransform)).GetComponent<RectTransform>();
        _holder.SetParent(label.transform, false);
        _left = CreateText(_holder, label, "BaanishFormationLeft", 1f, -BesideMarker, TextAlignmentOptions.MidlineRight);
        _right = CreateText(_holder, label, "BaanishFormationRight", 0f, BesideMarker, TextAlignmentOptions.MidlineLeft);
        return true;
    }

    /// <summary>
    /// The game's hover label, which sits on the HUD's icon layer among the markers: looked for there and among the HUD's
    /// own children rather than through every object in the scene.
    /// </summary>
    private static AllyInfo? FindAllyInfo(CombatHUD hud) =>
        (hud.iconLayer != null ? hud.iconLayer.GetComponentInChildren<AllyInfo>() : null) ?? hud.GetComponentInChildren<AllyInfo>();

    /// <summary>A hidden text in the label's font, its near edge <paramref name="x"/> units from the holder's centre.</summary>
    private static TextMeshProUGUI CreateText(RectTransform holder, TextMeshProUGUI label, string name, float pivotX, float x, TextAlignmentOptions alignment)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(holder, false);
        rect.pivot = new Vector2(pivotX, 0.5f);
        rect.sizeDelta = new Vector2(300f, 100f);
        rect.localPosition = new Vector3(x, 0f, 0f);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = label.font;
        text.fontSharedMaterial = label.fontSharedMaterial;
        text.fontStyle = label.fontStyle;
        text.raycastTarget = false;
        text.richText = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.alignment = alignment;
        text.enabled = false;
        return text;
    }

    private static System.Numerics.Vector3 Numerics(Vector3 vector) => new(vector.x, vector.y, vector.z);
}
