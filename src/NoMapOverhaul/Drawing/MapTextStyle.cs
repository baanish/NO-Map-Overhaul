using TMPro;
using UnityEngine;

namespace NoMapOverhaul.Drawing;

internal static class MapTextStyle
{
    public static readonly Color Ground = new Color32(5, 14, 7, 255);
    public static readonly Color Ink = new Color32(3, 20, 10, 255);
    public static readonly (float Tint, float Weight) Notes = (0.42f, 0.16f);

    private static TMP_FontAsset? _font;
    private static Material? _face;
    private static Material? _ink;
    private static Material? _note;

    public static void Apply(TMP_Text text, TMP_Text hudStyle, FontStyles extra = FontStyles.Normal, bool filled = false)
    {
        var font = hudStyle.font;
        if (font == null || font.material == null)
        {
            return;
        }

        if (_face == null || !ReferenceEquals(_font, font))
        {
            if (_face != null) Object.Destroy(_face);
            if (_ink != null) Object.Destroy(_ink);
            if (_note != null) Object.Destroy(_note);
            _font = font;
            _face = NewFace(font);
            _ink = new Material(_face);
            _ink.SetFloat(ShaderUtilities.ID_FaceDilate, 0.25f);
            _ink.SetFloat(ShaderUtilities.ID_Sharpness, 1f);
            _note = new Material(_face);
            _note.SetFloat(ShaderUtilities.ID_FaceDilate, Notes.Weight);
        }

        text.font = font;
        text.fontSharedMaterial = filled ? _ink : _face;
        text.fontStyle = hudStyle.fontStyle | extra;
    }

    public static Material NewFace(TMP_FontAsset font)
    {
        var face = new Material(font.material);
        face.DisableKeyword("GLOW_ON");
        face.DisableKeyword("UNDERLAY_ON");
        face.DisableKeyword("UNDERLAY_INNER");
        face.SetFloat(ShaderUtilities.ID_OutlineWidth, 0f);
        face.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0f);
        face.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
        face.SetFloat(ShaderUtilities.ID_FaceDilate, 0f);
        face.SetFloat(ShaderUtilities.ID_Sharpness, 0f);
        return face;
    }

    public static Material NoteFace(Material material) => ReferenceEquals(material, _face) ? _note! : material;

    public static void Button(TMP_Text text, bool filled, Color normal)
    {
        text.color = filled ? Ink : normal;
        if (_face != null && text.font == _font)
        {
            text.fontSharedMaterial = filled ? _ink : _face;
        }
    }
}
