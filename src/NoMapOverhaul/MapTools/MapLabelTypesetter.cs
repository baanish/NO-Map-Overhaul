using TMPro;
using UnityEngine;

namespace NoMapOverhaul.MapTools;

internal sealed class MapLabelTypesetter : TextMeshProUGUI
{
    private float? _unwrappedHeight;

    public Vector2 PreferredSize()
    {
        _unwrappedHeight = null;
        var width = preferredWidth;
        if (_unwrappedHeight is { } height && m_isPreferredHeightDirty && !enableWordWrapping && !enableAutoSizing)
        {
            m_preferredHeight = height;
            m_isPreferredHeightDirty = false;
        }

        return new Vector2(width, preferredHeight);
    }

    protected override Vector2 CalculatePreferredValues(ref float size, Vector2 margin, bool autoSize, bool wrap)
    {
        var dimensions = base.CalculatePreferredValues(ref size, margin, autoSize, wrap);
        _unwrappedHeight = dimensions.y;
        return dimensions;
    }
}
