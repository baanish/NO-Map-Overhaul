using TMPro;
using UnityEngine;

namespace NoMapOverhaul.Hud;

/// <summary>
/// Puts a fired missile's time to its target (<c>TTI 18s</c>) beside its HUD icon, for the player's two most recently
/// fired missiles still in flight, so two shots at once each show their own time (<see cref="WeaponReadout.InFlightSeconds"/>):
/// the estimate the shot was fired on, counted down, or the map tooltip's time (<c>MapToolTip.RefreshMissileUnitTooltip</c>)
/// where there is none. A missile whose target the side isn't tracking live gets no label, since the time counts down to where the
/// target is now. The icon is the game's own marker for the missile (<c>CombatHUD.TryGetMarker</c>); the label is a
/// sibling on the same layer, moved to it every frame and shown only while the icon is, in the target readout's font,
/// colour and on-screen size (that layer is scaled differently, so the font size is scaled to match).
/// </summary>
internal sealed class InFlightLabels
{
    private const int MaxLabels = 2;
    private const float RefreshSeconds = 0.25f;

    /// <summary>From the icon's centre to the label's left edge, in the HUD canvas's units.</summary>
    private const float BesideIcon = 12f;

    private readonly TextMeshProUGUI?[] _texts = new TextMeshProUGUI?[MaxLabels];
    private readonly Missile?[] _missiles = new Missile?[MaxLabels];
    private float _nextRefreshTime;
    private readonly MissileEta _missileEta;

    public InFlightLabels(MissileEta missileEta) => _missileEta = missileEta;

    public void Update(CombatHUD hud, TextMeshProUGUI style)
    {
        var own = hud.aircraft;
        if (Time.unscaledTime >= _nextRefreshTime)
        {
            _nextRefreshTime = Time.unscaledTime + RefreshSeconds;
            Refresh(hud, own, style);
        }

        for (var i = 0; i < MaxLabels; i++)
        {
            var text = _texts[i];
            var missile = _missiles[i];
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

            rect.localPosition = icon.localPosition + new Vector3(BesideIcon, 0f, 0f);
            text.enabled = true;
        }
    }

    private void Refresh(CombatHUD hud, Aircraft? own, TextMeshProUGUI style)
    {
        var hq = own != null ? own.NetworkHQ : null;
        var shown = 0;
        var units = UnitRegistry.allUnits;
        for (var i = units.Count - 1; hq != null && shown < MaxLabels && i >= 0; i--)
        {
            if (units[i] is not Missile missile || missile.owner != own || missile.disabled ||
                !UnitRegistry.TryGetUnit(missile.targetID, out var target) ||
                WeaponReadout.NeedsLiveTrack(WeaponTimer.Missile, missileInFlight: true) && !hq.IsTargetBeingTracked(target) ||
                !hq.TryGetKnownPosition(target, out var known) || !hud.TryGetMarker(missile, out var marker) || marker.image == null)
            {
                continue;
            }

            var position = missile.GlobalPosition();
            var speed = Vector3.Dot(missile.rb.velocity, FastMath.NormalizedDirection(position, known));
            var mapSeconds = FastMath.Distance(position, known) / Mathf.Max(speed, 0.1f);
            var line = WeaponReadout.TimeToImpact(WeaponReadout.InFlightSeconds(_missileEta.PredictedAtLaunch(missile), missile.timeSinceSpawn, mapSeconds));
            if (line.Length == 0)
            {
                continue;
            }

            if (_texts[shown] == null)
            {
                _texts[shown] = NewText(marker.image.rectTransform.parent, style);
            }

            var text = _texts[shown]!;
            if (text.text != line)
            {
                text.text = line;
            }

            text.fontSize = style.fontSize * style.rectTransform.lossyScale.y / Mathf.Max(text.rectTransform.lossyScale.y, 1e-6f);
            text.color = style.color;
            _missiles[shown++] = missile;
        }

        for (var i = shown; i < MaxLabels; i++)
        {
            _missiles[i] = null;
        }
    }

    /// <summary>Takes the labels down; the next update builds new ones.</summary>
    public void Reset()
    {
        for (var i = 0; i < MaxLabels; i++)
        {
            if (_texts[i] != null)
            {
                Object.Destroy(_texts[i]!.gameObject);
            }

            _texts[i] = null;
            _missiles[i] = null;
        }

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
