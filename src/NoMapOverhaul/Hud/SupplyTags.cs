using System.Collections.Generic;
using NoMapOverhaul.Drawing;
using NoMapOverhaul.MapTools;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NoMapOverhaul.Hud;

/// <summary>
/// With the landing gear down, tags nearby friendly ammo and fuel sources on the HUD: a glyph, the distance, and for
/// ammo what the source holds and a "!" when that won't cover a full rearm of the loadout now. The nearest few of each
/// kind within range get a tag, with sources bunched together on screen sharing one tag that shows their total
/// (<see cref="SupplyPicker"/>). Sources are looked for twice a second in the game's own spatial grid
/// (<c>BattlefieldGrid</c>), never by walking every unit each frame; each frame only moves the few tags onto their
/// sources. The texts are clones of the runway callout's, so they share the HUD canvas, font and visibility.
/// </summary>
internal sealed class SupplyTags
{
    private const float RefreshSeconds = 0.5f;

    /// <summary>From the source up to the middle of its tag, in the HUD canvas's units, clear of the game's own marker.</summary>
    private const float AboveSource = 30f;

    /// <summary>Glyph height as a percentage of the text size, the HUD / Supply Sources Icon size setting's default.</summary>
    public const int DefaultIconPercent = 66;

    private const float GlyphGap = 4f;

    private readonly ModSettings _settings;
    private readonly List<Unit> _nearby = new();
    private readonly List<Unit> _candidateUnits = new();
    private readonly List<SupplyCandidate> _candidates = new();
    private readonly List<SupplyTag> _picked = new();
    private readonly List<int> _order = new();
    private readonly List<(int Full, int Loaded, float MassPerRound, bool Cargo)> _stations = new();
    private readonly List<Tag> _tags = new();
    private float _nextRefreshTime;
    private TextMeshProUGUI? _style;

    /// <summary>Every tag is already hidden, so a frame with the gear up reads one bool and does nothing else.</summary>
    private bool _hidden = true;

    public SupplyTags(ModSettings settings) => _settings = settings;

    private sealed class Tag
    {
        public Tag(TextMeshProUGUI text, Image glyph)
        {
            Text = text;
            Glyph = glyph;
        }

        public TextMeshProUGUI Text { get; }
        public Image Glyph { get; }
        public Unit? Source { get; set; }
    }

    /// <param name="style">The runway callout's text, whose parent, font and material the tags share; none yet means no tags.</param>
    public void Update(TextMeshProUGUI? style)
    {
        if (!ReferenceEquals(style, _style) || (_tags.Count > 0 && _tags[0].Text == null))
        {
            Reset();
            _style = style;
        }

        var aircraft = SceneSingleton<CombatHUD>.i?.aircraft;
        var camera = SceneSingleton<CameraStateManager>.i?.mainCamera;
        if (style == null || aircraft == null || camera == null || !aircraft.gearDeployed ||
            !(_settings.MarkAmmoSources.Value || _settings.MarkFuelSources.Value) || !style.transform.parent.gameObject.activeInHierarchy)
        {
            Hide();
            _nextRefreshTime = 0f;
            return;
        }

        _hidden = false;

        var iconScale = _settings.SupplyHudIconSize.Value / 100f;
        if (Time.unscaledTime >= _nextRefreshTime)
        {
            _nextRefreshTime = Time.unscaledTime + RefreshSeconds;
            Refresh(aircraft, camera, style, iconScale);
        }

        for (var i = 0; i < _tags.Count; i++)
        {
            var tag = _tags[i];
            if (tag.Source == null || tag.Source.disabled)
            {
                SetShown(tag, false);
                continue;
            }

            var screen = camera.WorldToScreenPoint(tag.Source.transform.position);
            if (screen.z <= 0f)
            {
                SetShown(tag, false);
                continue;
            }

            var scale = tag.Text.rectTransform.lossyScale.y;
            var glyphSize = tag.Text.fontSize * iconScale;
            var above = AboveSource;
            for (var j = 0; j < i; j++)
            {
                if (_tags[j].Source == tag.Source)
                {
                    above += glyphSize + GlyphGap;
                }
            }

            TransformWrites.SetPosition(tag.Text.transform, new Vector3(screen.x + (glyphSize / 2f + GlyphGap) * scale, screen.y + above * scale, 0f));
            SetShown(tag, true);
        }
    }

    private void Refresh(Aircraft aircraft, Camera camera, TextMeshProUGUI style, float iconScale)
    {
        var range = _settings.SupplyRangeKm.Value * 1000f;
        var hq = aircraft.NetworkHQ;
        var own = aircraft.transform.position;
        var scale = style.rectTransform.lossyScale.y;
        _candidates.Clear();
        _candidateUnits.Clear();
        BattlefieldGrid.GetUnitsInRangeNonAlloc(aircraft.GlobalPosition(), range, _nearby);
        foreach (var unit in _nearby)
        {
            if (unit == null || unit == aircraft || unit.disabled || hq == null || unit.NetworkHQ != hq)
            {
                continue;
            }

            var (ammo, fuel) = SupplySources.Of(unit);
            var ammoShown = ammo != null && _settings.MarkAmmoSources.Value;
            var fuelShown = fuel && _settings.MarkFuelSources.Value;
            if (!ammoShown && !fuelShown)
            {
                continue;
            }

            var position = unit.transform.position;
            var screen = camera.WorldToScreenPoint(position);
            if (screen.z <= 0f || screen.x < 0f || screen.y < 0f || screen.x > Screen.width || screen.y > Screen.height)
            {
                continue;
            }

            var meters = new Vector2(position.x - own.x, position.z - own.z).magnitude;
            var spot = new System.Numerics.Vector2(screen.x / scale, screen.y / scale);
            if (ammoShown)
            {
                _candidates.Add(new SupplyCandidate(SupplyKind.Ammo, meters, spot, ammo!.Capacity));
                _candidateUnits.Add(unit);
            }

            if (fuelShown)
            {
                _candidates.Add(new SupplyCandidate(SupplyKind.Fuel, meters, spot));
                _candidateUnits.Add(unit);
            }
        }

        _nearby.Clear();
        _stations.Clear();
        foreach (var station in aircraft.weaponStations)
        {
            if (station?.WeaponInfo != null)
            {
                _stations.Add((station.FullAmmo, station.GetAmmoTotal(), station.WeaponInfo.massPerRound, station.WeaponInfo.cargo));
            }
        }

        SupplyPicker.Pick(_candidates, range, _settings.SupplySourcesPerKind.Value, SupplyPicker.RearmNeedKg(_stations), _picked, _order);
        var distanceUnit = NavFormat.Resolve(_settings.MapToolUnits.Value, PlayerSettings.unitSystem == PlayerSettings.UnitSystem.Metric);
        var color = ThemeManager.Active?.ColorTheme.HudUnitFriendly ?? style.color;
        var fontSize = PlayerSettings.overlayTextSize;
        for (var i = 0; i < _picked.Count; i++)
        {
            var picked = _picked[i];
            var candidate = _candidates[picked.Nearest];
            var tag = i < _tags.Count ? _tags[i] : NewTag(style);
            if (i == _tags.Count)
            {
                _tags.Add(tag);
            }

            tag.Source = _candidateUnits[picked.Nearest];
            var text = SupplyText.Line(NavFormat.Distance(candidate.Meters, distanceUnit),
                candidate.Kind == SupplyKind.Ammo ? UnitConverter.WeightReading(picked.AmmoKg) : null, picked.ShortOfRearm);
            if (tag.Text.text != text) tag.Text.text = text;
            if (tag.Text.fontSize != fontSize) tag.Text.fontSize = fontSize;
            if (tag.Text.color != color) tag.Text.color = color;
            if (tag.Glyph.color != color) tag.Glyph.color = color;
            var sprite = SupplyGlyphs.For(candidate.Kind, forMap: false);
            if (tag.Glyph.sprite != sprite) tag.Glyph.sprite = sprite;
            var glyphSize = fontSize * iconScale;
            TransformWrites.SetSizeDelta(tag.Glyph.rectTransform, new Vector2(glyphSize, glyphSize));
            TransformWrites.SetLocalPosition(tag.Glyph.transform, new Vector3(-(glyphSize / 2f + GlyphGap), 0f, 0f));
        }

        for (var i = _picked.Count; i < _tags.Count; i++)
        {
            _tags[i].Source = null;
        }
    }

    private static void SetShown(Tag tag, bool shown)
    {
        if (tag.Text.enabled != shown) tag.Text.enabled = shown;
        if (tag.Glyph.enabled != shown) tag.Glyph.enabled = shown;
    }

    private void Hide()
    {
        if (_hidden)
        {
            return;
        }

        _hidden = true;
        foreach (var tag in _tags)
        {
            tag.Source = null;
            SetShown(tag, false);
        }
    }

    /// <summary>Takes the tags down; the next update builds new ones.</summary>
    public void Reset()
    {
        foreach (var tag in _tags)
        {
            if (tag.Text != null)
            {
                Object.Destroy(tag.Text.gameObject);
            }
        }

        _tags.Clear();
        _hidden = true;
        _nextRefreshTime = 0f;
    }

    private static Tag NewTag(TextMeshProUGUI style)
    {
        var text = Object.Instantiate(style, style.transform.parent);
        text.name = "BaanishSupplyTag";
        text.raycastTarget = false;
        text.richText = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.rectTransform.pivot = new Vector2(0f, 0.5f);
        text.enabled = false;
        var glyph = new GameObject("Glyph", typeof(RectTransform)).AddComponent<Image>();
        glyph.rectTransform.SetParent(text.rectTransform, false);
        glyph.rectTransform.anchorMin = glyph.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        glyph.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        glyph.raycastTarget = false;
        glyph.preserveAspect = true;
        glyph.enabled = false;
        return new Tag(text, glyph);
    }
}
