using TMPro;
using UnityEngine;

namespace NoMapOverhaul.Drawing;

internal class MapText
{
    private readonly TextMeshProUGUI _face;
    private Vector2 _offset;

    public MapText(string name, Transform parent, Vector2 pivot, TextAlignmentOptions alignment)
    {
        Rect = NewRect(name, parent);
        _face = NewRect("Text", Rect).gameObject.AddComponent<TextMeshProUGUI>();
        _face.richText = false;
        _face.rectTransform.pivot = pivot;
        _face.raycastTarget = false;
        _face.textWrappingMode = TextWrappingModes.NoWrap;
        _face.overflowMode = TextOverflowModes.Overflow;
        _face.alignment = alignment;
    }

    public RectTransform Rect { get; }

    public bool Visible
    {
        set
        {
            if (Rect.gameObject.activeSelf != value) Rect.gameObject.SetActive(value);
        }
    }

    public bool Ready => _face.textInfo != null;

    public Vector2 PreferredSize => Ready ? new Vector2(_face.preferredWidth, _face.preferredHeight) : Vector2.zero;

    public Vector2 PlacementSize => Ready && _face.text.Length > 0 ? PreferredSize + Vector2.one * 2f : Vector2.zero;

    public void Set(string text, float size, Color color, TextMeshProUGUI? hudStyle)
    {
        if (hudStyle != null && _face.font != hudStyle.font)
        {
            MapTextStyle.Apply(_face, hudStyle);
        }

        _face.color = color;
        _face.text = text;
        _face.fontSize = size;
    }

    public void Align(Vector2 pivot, TextAlignmentOptions alignment, Vector2 offset)
    {
        if (_face.alignment == alignment && _face.rectTransform.pivot == pivot && _offset == offset) return;
        _offset = offset;
        _face.rectTransform.pivot = pivot;
        _face.rectTransform.localPosition = offset;
        _face.alignment = alignment;
    }

    public void Destroy() => Object.Destroy(Rect.gameObject);

    private static RectTransform NewRect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }
}
