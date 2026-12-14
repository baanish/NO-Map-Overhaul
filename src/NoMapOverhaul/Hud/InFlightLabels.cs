using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace NoMapOverhaul.Hud;

/// <summary>
/// Puts a fired missile's time to its target (<c>TTI 18s</c>) beside its HUD icon, whatever weapon is selected now: on
/// the newest of each type of missile at each target, at most four, the soonest to hit
/// (<see cref="WeaponReadout.PickLabelled"/>), so a mixed salvo can be timed to land together. The time is the
/// estimate the missile was fired on, counted down (<see cref="WeaponReadout.InFlightSeconds"/>), or the map tooltip's
/// time (<c>MapToolTip.RefreshMissileUnitTooltip</c>) where there is none. A missile whose target the side isn't tracking
/// live gets no label, since the time counts down to where the target is now. The icon is the game's own marker for the
/// missile (<c>CombatHUD.TryGetMarker</c>); the label is a sibling on the same layer, moved to it every frame and shown
/// only while the icon is, stacked a line down where missiles close together would put labels on top of each other
/// (<see cref="WeaponReadout.StackLabels"/>), in the target readout's font, colour and on-screen size (that layer is scaled differently, so
/// the font size is scaled to match).
/// </summary>
internal sealed class InFlightLabels
{
    private const float RefreshSeconds = 0.25f;

    /// <summary>From the icon's centre to the label's left edge, in the HUD canvas's units.</summary>
    private const float BesideIcon = 12f;

    private static readonly Comparison<Flying> NewestFirst = (a, b) => b.LaunchedAt.CompareTo(a.LaunchedAt);

    private readonly MissileEta _missileEta;
    private readonly List<TextMeshProUGUI?> _texts = new();
    private readonly List<Missile?> _missiles = new();
    private readonly List<Flying> _flying = new();
    private readonly List<(WeaponInfo Type, Unit Target, float Seconds)> _pairs = new();
    private readonly List<int> _picked = new();
    private readonly List<System.Numerics.Vector2> _textSizes = new();
    private readonly List<TextMeshProUGUI> _shown = new();
    private readonly List<System.Numerics.Vector2> _anchors = new();
    private readonly List<System.Numerics.Vector2> _sizes = new();
    private readonly List<System.Numerics.Vector2> _placed = new();
    private float _nextRefreshTime;

    public InFlightLabels(MissileEta missileEta) => _missileEta = missileEta;

    private readonly struct Flying
    {
        public Flying(Missile missile, WeaponInfo info, Unit target, Transform layer, float launchedAt, float seconds)
        {
            Missile = missile;
            Target = target;
            Layer = layer;
            Info = info;
            LaunchedAt = launchedAt;
            Seconds = seconds;
        }

        public Missile Missile { get; }
        public WeaponInfo Info { get; }
        public Unit Target { get; }
        public Transform Layer { get; }
        public float LaunchedAt { get; }
        public float Seconds { get; }
    }

    public void Update(CombatHUD hud, TextMeshProUGUI style)
    {
        if (Time.unscaledTime >= _nextRefreshTime)
        {
            _nextRefreshTime = Time.unscaledTime + RefreshSeconds;
            Refresh(hud, style);
        }

        _shown.Clear();
        _anchors.Clear();
        _sizes.Clear();
        for (var i = 0; i < _texts.Count; i++)
        {
            var text = _texts[i];
            var missile = i < _missiles.Count ? _missiles[i] : null;
            if (text == null)
            {
                continue;
            }

            if (missile == null || missile.disabled || !hud.TryGetMarker(missile, out var marker) || marker.image == null || !marker.image.enabled)
            {
                text.enabled = false;
                continue;
            }

            var icon = marker.image.rectTransform;
            var rect = text.rectTransform;
            if (rect.parent != icon.parent)
            {
                rect.SetParent(icon.parent, false);
            }

            var anchor = icon.localPosition;
            _shown.Add(text);
            _anchors.Add(new System.Numerics.Vector2(anchor.x + BesideIcon, anchor.y));
            _sizes.Add(_textSizes[i]);
        }

        WeaponReadout.StackLabels(_anchors, _sizes, _placed);
        for (var i = 0; i < _shown.Count; i++)
        {
            _shown[i].rectTransform.localPosition = new Vector3(_placed[i].X, _placed[i].Y, 0f);
            _shown[i].enabled = true;
        }
    }

    private void Refresh(CombatHUD hud, TextMeshProUGUI style)
    {
        var own = hud.aircraft;
        var hq = own != null ? own.NetworkHQ : null;
        _flying.Clear();
        var units = UnitRegistry.allUnits;
        for (var i = 0; hq != null && i < units.Count; i++)
        {
            if (units[i] is not Missile missile || missile.owner != own || missile.disabled || missile.GetWeaponInfo() is not { } info ||
                !UnitRegistry.TryGetUnit(missile.targetID, out var target) ||
                WeaponReadout.NeedsLiveTrack(WeaponTimer.Missile, missileInFlight: true) && !hq.IsTargetBeingTracked(target) ||
                !hq.TryGetKnownPosition(target, out var known) || !hud.TryGetMarker(missile, out var marker) || marker.image == null)
            {
                continue;
            }

            var now = Time.timeSinceLevelLoad;
            var launchedAt = _missileEta.TryGetLaunch(missile, out var predicted, out var at) ? at : now - missile.timeSinceSpawn;
            var position = missile.GlobalPosition();
            var speed = Vector3.Dot(missile.rb.velocity, FastMath.NormalizedDirection(position, known));
            var mapSeconds = FastMath.Distance(position, known) / Mathf.Max(speed, 0.1f);
            _flying.Add(new Flying(missile, info, target, marker.image.rectTransform.parent, launchedAt, WeaponReadout.InFlightSeconds(predicted, now - launchedAt, mapSeconds)));
        }

        _flying.Sort(NewestFirst);
        _pairs.Clear();
        foreach (var flying in _flying)
        {
            _pairs.Add((flying.Info, flying.Target, flying.Seconds));
        }

        WeaponReadout.PickLabelled(_pairs, _picked);
        _missiles.Clear();
        _textSizes.Clear();
        foreach (var index in _picked)
        {
            var flying = _flying[index];
            var line = WeaponReadout.TimeToImpact(flying.Seconds);
            if (line.Length == 0)
            {
                continue;
            }

            var slot = _missiles.Count;
            if (slot == _texts.Count)
            {
                _texts.Add(null);
            }

            if (_texts[slot] == null)
            {
                _texts[slot] = NewText(flying.Layer, style);
            }

            var text = _texts[slot]!;
            if (text.text != line)
            {
                text.text = line;
            }

            text.fontSize = style.fontSize * style.rectTransform.lossyScale.y / Mathf.Max(text.rectTransform.lossyScale.y, 1e-6f);
            text.color = style.color;
            _missiles.Add(flying.Missile);
            _textSizes.Add(new System.Numerics.Vector2(text.preferredWidth, text.fontSize));
        }
    }

    /// <summary>Takes the labels down; the next update builds new ones.</summary>
    public void Reset()
    {
        foreach (var text in _texts)
        {
            if (text != null)
            {
                UnityEngine.Object.Destroy(text.gameObject);
            }
        }

        _texts.Clear();
        _missiles.Clear();
        _textSizes.Clear();
        _flying.Clear();
        _nextRefreshTime = 0f;
    }

    private static TextMeshProUGUI NewText(Transform layer, TextMeshProUGUI style)
    {
        var rect = new GameObject("BaanishMissileTti", typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(layer, false);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.sizeDelta = new Vector2(200f, 60f);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = style.font;
        text.fontSharedMaterial = style.fontSharedMaterial;
        text.fontStyle = style.fontStyle;
        text.raycastTarget = false;
        text.richText = false;
        text.enableWordWrapping = false;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.enabled = false;
        return text;
    }
}
