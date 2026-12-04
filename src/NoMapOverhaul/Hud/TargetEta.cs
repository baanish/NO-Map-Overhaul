using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace NoMapOverhaul.Hud;

/// <summary>
/// Shows a rough time to reach the target right of its HUD marker, beside the game's own target readout
/// (<c>CombatHUD.targetInfo</c>: the type above the marker and the range below it). Like that readout it sits on the first
/// target in the target list. It shows only while the game's readout does and only for a target not on the player's
/// side. The ETA follows formation info's rule (<see cref="FormationReadout.EtaSeconds"/>) and uses only what the game
/// already shows about the target: the cockpit target screen gives its closure (REL) for a single aircraft or missile
/// target whose tracked position is within 20 m (<c>TargetScreenUI</c>, <c>FactionHQ.IsTargetPositionAccurate</c>), and
/// the ETA asks that and that the side is spotting it now (<c>FactionHQ.IsTargetBeingTracked</c>). Otherwise, a ground
/// target, a stale or lost track, or several targets, it reads a dash. The text is a child of the game's readout, so it
/// moves with it, in its font, size and colour.
/// <para>
/// An enemy aircraft near the aim gets the same ETA right of its marker, in the marker's colour, while it isn't
/// targeted. It is picked as the game picks a hovered friendly (<c>AllyInfo.UpdateAllyInfoOnHover</c>): the one closest
/// to the camera's forward, while its marker is within 200 HUD units of the centre. Only enemies the side has a live,
/// accurate track on, as above, are picked, so an enemy the side has lost or never tracked gets nothing, and its real
/// position is never read.
/// </para>
/// </summary>
internal sealed class TargetEta
{
    private const float RefreshSeconds = 0.25f;

    /// <summary>From the marker's centre to the text's left edge, in the HUD canvas's units: clear of the target box.</summary>
    private const float BesideMarker = 40f;

    /// <summary>The accuracy the target screen asks of a tracked position before it shows the target's closure.</summary>
    private const float AccurateWithinMeters = 20f;

    /// <summary>The game names a hovered friendly only while its marker is this close to the HUD's centre, squared.</summary>
    private const float NearAimSquared = 200f * 200f;

    private static readonly FieldInfo? LabelField = AccessTools.DeclaredField(typeof(CombatHUD), "targetInfo");

    private readonly ModSettings _settings;
    private CombatHUD? _hud;
    private TextMeshProUGUI? _label;
    private TextMeshProUGUI? _eta;
    private Unit? _shownTarget;
    private float _nextRefreshTime;
    private RectTransform? _lookedHolder;
    private TextMeshProUGUI? _lookedEta;
    private Aircraft? _looked;
    private float _nextPickTime;

    public TargetEta(ModSettings settings) => _settings = settings;

    /// <summary>False when this game version renamed the target readout's field: no target ETA.</summary>
    public static bool FieldFound => LabelField is not null;

    public void Update()
    {
        if (!_settings.TargetEta.Value || !FieldFound)
        {
            Reset();
            return;
        }

        var hud = SceneSingleton<CombatHUD>.i;
        if (hud == null || !EnsureText(hud))
        {
            return;
        }

        var own = hud.aircraft;
        var targets = hud.GetTargetList();
        UpdateTarget(own, targets);
        UpdateLooked(hud, own, targets);
    }

    private void UpdateTarget(Aircraft? own, List<Unit> targets)
    {
        var target = _label!.enabled && own != null && targets.Count > 0 ? targets[0] : null;
        if (target == null || target.NetworkHQ == own!.NetworkHQ)
        {
            SetShown(false);
            return;
        }

        if (target == _shownTarget && Time.unscaledTime < _nextRefreshTime)
        {
            return;
        }

        _nextRefreshTime = Time.unscaledTime + RefreshSeconds;
        _shownTarget = target;
        var line = "ETA " + FormationReadout.NoEta;
        if (targets.Count == 1 && target is Aircraft or Missile && own.NetworkHQ != null && LiveTrack(own.NetworkHQ, target))
        {
            line = EtaLine(own, target);
        }

        if (_eta!.text != line)
        {
            _eta.text = line;
        }

        _eta.fontSize = _label.fontSize;
        _eta.color = _label.color;
        SetShown(true);
    }

    /// <summary>The looked-at enemy is picked four times a second; its text follows its marker every frame.</summary>
    private void UpdateLooked(CombatHUD hud, Aircraft? own, List<Unit> targets)
    {
        if (Time.unscaledTime >= _nextPickTime)
        {
            _nextPickTime = Time.unscaledTime + RefreshSeconds;
            _looked = own != null && own.NetworkHQ != null ? PickLooked(hud, own.NetworkHQ) : null;
            var line = _looked != null ? EtaLine(own!, _looked) : string.Empty;
            if (_lookedEta!.text != line)
            {
                _lookedEta.text = line;
            }
        }

        HUDUnitMarker? marker = null;
        var shown = _looked != null && hud.jamAccumulation == 0f && !targets.Contains(_looked) && hud.TryGetMarker(_looked, out marker) &&
            marker!.image != null && marker.image.enabled;
        if (shown)
        {
            var image = marker!.image!;
            _lookedHolder!.position = image.transform.position;
            var color = image.color;
            color.a = 1f;
            _lookedEta!.color = color;
            _lookedEta.fontSize = _label!.fontSize;
        }

        if (_lookedEta!.enabled != shown)
        {
            _lookedEta.enabled = shown;
        }
    }

    /// <summary>The game's hover pick over enemy aircraft the side has a live, accurate track on, if its marker is near the centre.</summary>
    private static Aircraft? PickLooked(CombatHUD hud, FactionHQ hq)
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
            if (aircraft.NetworkHQ == null || aircraft.NetworkHQ == hq || aircraft.disabled || !LiveTrack(hq, aircraft))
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

        return best != null && hud.TryGetMarker(best, out var marker) && marker.GetLocalPosition().sqrMagnitude < NearAimSquared ? best : null;
    }

    /// <summary>The side spotted the unit in the last 4 s and tracks it within 20 m: when the target screen shows its closure.</summary>
    private static bool LiveTrack(FactionHQ hq, Unit unit) => hq.IsTargetBeingTracked(unit) && hq.IsTargetPositionAccurate(unit, AccurateWithinMeters);

    private static string EtaLine(Aircraft own, Unit unit) =>
        FormationReadout.EtaLine(FormationReadout.Measure(Numerics(unit.GlobalPosition() - own.GlobalPosition()), Numerics(own.rb.velocity), Numerics(unit.rb.velocity)));

    /// <summary>Takes the texts down; the next update builds new ones.</summary>
    public void Reset()
    {
        if (_eta != null)
        {
            Object.Destroy(_eta.gameObject);
        }

        if (_lookedHolder != null)
        {
            Object.Destroy(_lookedHolder.gameObject);
        }

        _hud = null;
        _label = null;
        _eta = null;
        _shownTarget = null;
        _lookedHolder = null;
        _lookedEta = null;
        _looked = null;
    }

    private void SetShown(bool shown)
    {
        if (!shown)
        {
            _shownTarget = null;
        }

        if (_eta!.enabled != shown)
        {
            _eta.enabled = shown;
        }
    }

    /// <summary>A new mission brings a new HUD and destroys the old one with the text on it.</summary>
    private bool EnsureText(CombatHUD hud)
    {
        if (hud == _hud && _label != null && _eta != null && _lookedEta != null)
        {
            return true;
        }

        Reset();
        if (LabelField!.GetValue(hud) is not TextMeshProUGUI label)
        {
            return false;
        }

        var holder = new GameObject("BaanishLookedEtaHolder", typeof(RectTransform)).GetComponent<RectTransform>();
        holder.SetParent(label.transform.parent, false);
        holder.localScale = label.transform.localScale;
        _hud = hud;
        _label = label;
        _eta = BesideMarkerText("BaanishTargetEta", label.transform, label);
        _lookedHolder = holder;
        _lookedEta = BesideMarkerText("BaanishLookedEta", holder, label);
        return true;
    }

    private static TextMeshProUGUI BesideMarkerText(string name, Transform parent, TextMeshProUGUI label)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.sizeDelta = new Vector2(300f, 100f);
        rect.localPosition = new Vector3(BesideMarker, 0f, 0f);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = label.font;
        text.fontSharedMaterial = label.fontSharedMaterial;
        text.fontStyle = label.fontStyle;
        text.raycastTarget = false;
        text.richText = false;
        text.enableWordWrapping = false;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.enabled = false;
        return text;
    }

    private static System.Numerics.Vector3 Numerics(Vector3 vector) => new(vector.x, vector.y, vector.z);
}
