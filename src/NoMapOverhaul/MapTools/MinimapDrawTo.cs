using NoMapOverhaul.Drawing;
using TMPro;
using UnityEngine;

namespace NoMapOverhaul.MapTools;

/// <summary>
/// The channel new drawings go to, in the minimap's top-left corner, so it stays in view with the full map closed. It sits
/// on the map's own transform rather than the map image, so the heading-up minimap doesn't turn it. The text is set again
/// only when the channel, the font, the menu scale or the outline colour changes; a frame that shows the same channel does no work beyond the compare.
/// </summary>
internal sealed class MinimapDrawTo
{
    private const float Margin = 6f;
    private static readonly Color TextColor = new(0x41 / 255f, 1f, 0x52 / 255f, 1f);

    private OutlinedText? _label;
    private Transform? _builtFor;
    private bool _visible;
    private string? _shown;
    private TextMeshProUGUI? _font;
    private float _size;
    private Color _rim;

    /// <summary>Shows <paramref name="channel"/> on the minimap, or hides the label for an empty channel.</summary>
    public void Show(DynamicMap map, string channel, TextMeshProUGUI? hudStyle, float size, Color rim)
    {
        if (channel.Length == 0)
        {
            Hide();
            return;
        }

        if (_label == null || _builtFor != map.transform)
        {
            Reset();
            _builtFor = map.transform;
            _label = new OutlinedText("BaanishDrawTo", map.transform, new Vector2(0f, 1f), TextAlignmentOptions.TopLeft);
            _label.Rect.anchorMin = _label.Rect.anchorMax = _label.Rect.pivot = new Vector2(0f, 1f);
            _label.Rect.anchoredPosition = new Vector2(Margin, -Margin);
        }

        if (!_visible)
        {
            _visible = true;
            _label.Visible = true;
            _label.Rect.SetAsLastSibling();
        }

        if (ReferenceEquals(channel, _shown) && ReferenceEquals(hudStyle, _font) && size == _size && rim == _rim)
        {
            return;
        }

        _label.Set("DRAW TO " + channel, size, TextColor, rim, hudStyle);
        _shown = _label.Ready ? channel : null; // TextMeshPro sizes nothing before it wakes; try again next frame
        _font = hudStyle;
        _size = size;
        _rim = rim;
    }

    public void Hide()
    {
        if (_visible && _label != null && _builtFor != null)
        {
            _label.Visible = false;
        }

        _visible = false;
    }

    public void Reset()
    {
        if (_label != null && _builtFor != null) // gone with the map once the mission ends
        {
            Object.Destroy(_label.Rect.gameObject);
        }

        _label = null;
        _builtFor = null;
        _visible = false;
        _shown = null;
        _font = null;
    }
}
