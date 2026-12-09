using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NoMapOverhaul.MapTools;

internal sealed class MapIconHover
{
    private readonly List<RaycastResult> _hits = new();
    private PointerEventData? _pointer;
    private EventSystem? _events;
    private DynamicMap? _map;
    private MapIcon? _shown;
    private uint _centerId;
    private UnitMapIcon? _centerIcon;

    public void Update(DynamicMap map, MapPointerCatcher? catcher, uint centerId)
    {
        if (catcher == null || !catcher.isActiveAndEnabled)
        {
            Reset();
            return;
        }

        if (_map != map)
        {
            Reset();
            _map = map;
        }

        if (_centerId != centerId)
        {
            _centerId = centerId;
            _centerIcon = null;
            if (centerId != 0)
            {
                foreach (var icon in map.mapIcons)
                {
                    if (icon is UnitMapIcon unit && CanHover(unit) && unit.unit != null &&
                        unit.unit.persistentID.Id == centerId)
                    {
                        _centerIcon = unit;
                        break;
                    }
                }
            }
        }

        if (!CanHover(_centerIcon))
        {
            _centerIcon = null;
        }

        var next = catcher.Hovered && map.IsCursorInMapRectangle() ? Hit(catcher) : null;
        if (!ReferenceEquals(_shown, next))
        {
            _shown = next;
            if (next != null)
            {
                map.DisplayTooltip(next);
            }
            else
            {
                map.HideTooltip();
            }
        }
    }

    public void Reset()
    {
        if (_map != null && !ReferenceEquals(_shown, null))
        {
            _map.HideTooltip();
        }

        _map = null;
        _shown = null;
        _centerId = 0;
        _centerIcon = null;
    }

    private MapIcon? Hit(MapPointerCatcher catcher)
    {
        var events = EventSystem.current;
        if (events == null)
        {
            return null;
        }

        if (_pointer == null || _events != events)
        {
            _events = events;
            _pointer = new PointerEventData(events);
        }

        _pointer.position = Input.mousePosition;
        events.RaycastAll(_pointer, _hits);
        MapIcon? next = null;
        if (_hits.Count > 0 && _hits[0].gameObject == catcher.gameObject)
        {
            next = _centerIcon;
            for (var i = 1; next == null && i < _hits.Count; i++)
            {
                var hit = _hits[i].gameObject;
                if (hit.GetComponentInParent<MapToolTip>() != null)
                {
                    continue;
                }

                var icon = hit.GetComponentInParent<MapIcon>();
                next = CanHover(icon) ? icon : null;
                break;
            }
        }

        _hits.Clear();
        return next;
    }

    private static bool CanHover(MapIcon? icon) =>
        icon != null && icon.isActiveAndEnabled && icon.iconImage != null &&
        icon.iconImage.isActiveAndEnabled && icon.iconImage.raycastTarget;
}
