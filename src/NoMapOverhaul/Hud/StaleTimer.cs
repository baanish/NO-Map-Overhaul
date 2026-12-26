using NoMapOverhaul.Drawing;
using NoMapOverhaul.Tracking;
using NuclearOption.PhysicalHUD;
using TMPro;
using UnityEngine;

namespace NoMapOverhaul.Hud;

/// <summary>
/// The physical HUD adds its whole image to the scene, turning yellow text white against clouds.
/// Draw just the stale glyphs after that pass, at the position and size the HUD camera gives them.
/// </summary>
[DefaultExecutionOrder(10)]
internal sealed class StaleTimer : MonoBehaviour
{
    private TextMeshPro _source = null!;
    private TextMeshProUGUI _text = null!;
    private Canvas _canvas = null!;
    private Material _face = null!;

    public static void Paint(TMP_Text text, TMP_Text style, bool stale)
    {
        text.color = TargetTracks.Tint(style.color, stale);
        if (text is not TextMeshPro physical)
        {
            if (stale) MapTextStyle.Apply(text, style);
            else text.fontSharedMaterial = style.fontSharedMaterial;
            return;
        }

        if (!physical.TryGetComponent<StaleTimer>(out var timer))
        {
            if (!stale) return;
            timer = physical.gameObject.AddComponent<StaleTimer>();
        }

        timer.enabled = stale;
    }

    private void Awake()
    {
        _source = GetComponent<TextMeshPro>();
        _canvas = new GameObject("StaleTimer", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = short.MinValue;
        _canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 |
            AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
        _text = new GameObject("Time", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        _text.transform.SetParent(_canvas.transform, false);
        _text.rectTransform.pivot = _source.rectTransform.pivot;
        _text.alignment = _source.alignment;
        _text.font = _source.font;
        _text.fontStyle = _source.fontStyle;
        _face = MapTextStyle.NewFace(_source.font);
        _face.SetFloat(ShaderUtilities.ID_FaceDilate, 0.12f);
        _text.fontSharedMaterial = _face;
        _text.raycastTarget = false;
        _text.richText = false;
        _text.textWrappingMode = TextWrappingModes.NoWrap;
        _text.overflowMode = TextOverflowModes.Overflow;
    }

    private void OnEnable() => _source.renderer.forceRenderingOff = true;

    private void LateUpdate()
    {
        if (!_source.enabled)
        {
            enabled = false;
            return;
        }

        var camera = SceneSingleton<PhysicalHUDRoot>.i?.HUDOverlayCamera;
        var at = camera != null && camera.isActiveAndEnabled ? camera.WorldToScreenPoint(transform.position) : default;
        _canvas.enabled = at.z > 0f;
        if (at.z <= 0f) return;

        var scale = camera!.pixelHeight * 0.5f * camera.projectionMatrix.m11 * transform.lossyScale.y / at.z;
        _text.rectTransform.position = new Vector3(at.x, at.y, 0f);
        _text.rectTransform.sizeDelta = _source.rectTransform.rect.size * scale;
        _text.fontSize = _source.fontSize * PhysicalHud.UnitsPerPoint * scale;
        _text.color = _source.color;
        _text.text = _source.text;
    }

    private void OnDisable()
    {
        if (_source != null) _source.renderer.forceRenderingOff = false;
        if (_canvas != null) _canvas.enabled = false;
    }

    private void OnDestroy()
    {
        if (_canvas != null) Destroy(_canvas.gameObject);
        if (_face != null) Destroy(_face);
    }
}
