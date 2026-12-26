using UnityEngine;
using UnityEngine.EventSystems;

namespace NoMapOverhaul.Wind;

internal sealed class LightDial : MonoBehaviour, IPointerDownHandler
{
    private static LightDial? _shown;
    private int _step;

    private void OnEnable() => _shown = this;
    private void OnDisable()
    {
        if (_shown == this) _shown = null;
        _step = 0;
    }

    public static bool Press(PointerEventData press)
    {
        if (_shown == null || press.button != PointerEventData.InputButton.Left) return false;
        var rect = (RectTransform)_shown.transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, press.position, press.pressEventCamera, out var point) ||
            !rect.rect.Contains(point)) return false;
        _shown._step = point.x < 0f ? -1 : 1;
        return true;
    }

    void IPointerDownHandler.OnPointerDown(PointerEventData press) => Press(press);

    public int TakeStep()
    {
        var step = _step;
        _step = 0;
        return step;
    }
}
