using System;
using NoMapOverhaul.Drawing;
using NoMapOverhaul.MapTools.Track;
using NoMapOverhaul.Runways;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static NoMapOverhaul.MapTools.MenuPlan;

namespace NoMapOverhaul.MapTools;

internal sealed partial class MapToolMenu
{
    private readonly ArrivalBoard<Airbase.Runway> _arrivals;
    private readonly GameTrackSource _tracks;
    private readonly ArrivalRow[] _arrivalRows = new ArrivalRow[ArrivalRows];
    private RectTransform? _arrivalPanel;
    private MenuHover? _arrivalHover;
    private StrokeGraphic _arrivalBorder = null!;
    private TextMeshProUGUI _endName = null!, _empty = null!, _help = null!;
    private OptionButton _prevEnd = null!, _nextEnd = null!, _add = null!, _prevRows = null!, _nextRows = null!;
    private (Airbase.Runway Strip, bool Reverse) _end;
    private bool _adding;
    private int _first;
    private float _refreshAt;
    private ArrivalRow? _drag;

    public bool ArrivalHovered => _arrivalHover != null && _arrivalHover.Hovered;

    private void BuildArrivals()
    {
        var fill = NewGraphic<Image>("LandingQueue", _outside!, true);
        fill.color = Ground;
        _arrivalPanel = fill.rectTransform;
        _arrivalHover = fill.gameObject.AddComponent<MenuHover>();
        Box(_arrivalPanel, 0, 0, ArrivalWidth, 0);
        _arrivalBorder = NewGraphic<StrokeGraphic>("Rim", _arrivalPanel, false);
        var title = Label(_arrivalPanel, "LANDING QUEUE", 8, 7, 135, NameSize, true);
        title.color = Green;
        Label(_arrivalPanel, "LOCAL", 147, 9, 53, LabelSize, true, TextAlignmentOptions.Right).color = Dim;
        _endName = Label(_arrivalPanel, "", 35, 34, 138, NameSize, true, TextAlignmentOptions.Center);
        _prevEnd = Control("PreviousRunway", "<", 8, 30, 24, () => StepEnd(-1));
        _nextEnd = Control("NextRunway", ">", 176, 30, 24, () => StepEnd(1));
        var line = NewGraphic<Image>("Divider", _arrivalPanel, false);
        line.color = Rim;
        Box(line.rectTransform, 8, 61, InnerWidth, 1);
        _empty = Label(_arrivalPanel, "", 8, ArrivalHeader + 9, InnerWidth, StatusSize, false, TextAlignmentOptions.Center);
        for (var i = 0; i < _arrivalRows.Length; i++)
        {
            var hit = NewGraphic<Image>($"Arrival{i + 1}", _arrivalPanel, true);
            var rect = hit.rectTransform;
            Box(rect, 8, ArrivalHeader + i * ArrivalRowHeight, InnerWidth, ArrivalRowHeight - 2);
            var row = hit.gameObject.AddComponent<ArrivalRow>();
            row.Fill = hit;
            row.Number = Label(rect, "", 0, 9, 27, NameSize, true, TextAlignmentOptions.Center);
            row.Pilot = Label(rect, "", 30, 1, 109, NameSize, true);
            row.Time = Label(rect, "", 139, 2, 48, StatusSize, false, TextAlignmentOptions.Right);
            row.Type = Label(rect, "", 30, 18, 104, StatusSize);
            row.Link = Label(rect, "", 134, 18, 53, LabelSize, true, TextAlignmentOptions.Right);
            row.Click = right => ClickArrival(row, right);
            row.Drag = active => DragArrival(row, active);
            _arrivalRows[i] = row;
        }

        _add = Control("AddAircraft", "Add aircraft", 8, 0, 124, () => { _adding = !_adding; _first = 0; });
        _prevRows = Control("PreviousArrivals", "<", 142, 0, 26, () => _first -= ArrivalRows - 1);
        _nextRows = Control("NextArrivals", ">", 174, 0, 26, () => _first += ArrivalRows - 1);
        _help = Label(_arrivalPanel, "", 8, 0, InnerWidth, StatusSize);

        OptionButton Control(string name, string text, float x, float y, float width, Action action)
        {
            var button = NewButton(_arrivalPanel, name, text, () => { action(); _refreshAt = 0; });
            Box(button.Rect, x, y, width, 24);
            button.Show(false, width, 24);
            return button;
        }

        TextMeshProUGUI Label(RectTransform parent, string text, float x, float y, float width, float size,
            bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var label = NewText(parent, text, size, bold ? FontStyles.Bold : FontStyles.Normal, align);
            label.richText = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            PlaceLine(label, x, y, width, size);
            return label;
        }
    }

    private void StepEnd(int step)
    {
        var ends = _arrivals.Ends;
        for (var i = 0; i < ends.Count; i++)
        {
            if (ends[i] != _end) continue;
            _end = ends[(i + step + ends.Count) % ends.Count];
            break;
        }
        CancelArrivalInput();
    }

    private void CancelArrivalInput()
    {
        _drag = null;
        _adding = false;
        _first = 0;
        _refreshAt = 0;
    }

    private void ClickArrival(ArrivalRow row, bool right)
    {
        if (right && row.Queued && !MapToolHost.GameOrdersRightClick(SceneSingleton<DynamicMap>.i)) _arrivals.Queue.Remove(row.Id);
        else if (!right && !row.Queued)
        {
            _arrivals.Queue.Add(row.Id, _end.Strip, _end.Reverse);
            _adding = false;
            _first = 0;
        }
        _refreshAt = 0;
    }

    private void DragArrival(ArrivalRow row, bool active)
    {
        if (!row.Queued) return;
        if (active) _drag = row;
        else if (_drag == row)
        {
            foreach (var target in _arrivalRows)
                if (target.Queued && target.Hovered) _arrivals.Queue.Move(row.Id, target.Id);
            _drag = null;
            _refreshAt = 0;
        }
    }

    private void ShowArrivals(bool show)
    {
        if (_arrivalPanel == null) return;
        SetActive(_arrivalPanel.gameObject, show);
        if (!show)
        {
            CancelArrivalInput();
            return;
        }

        foreach (var row in _arrivalRows)
        {
            row.Fill.color = Fade(HudGreen, row == _drag ? 0.32f : row.Hovered ? 0.18f : row.Queued ? 0.08f : 0f);
        }
        if (_drag != null || Time.unscaledTime < _refreshAt) return;
        _refreshAt = Time.unscaledTime + 0.25f;
        var ends = _arrivals.Ends;
        var found = false;
        for (var i = 0; i < ends.Count; i++) found |= ends[i] == _end;
        if (!found)
        {
            _end = ends.Count > 0 ? ends[0] : default;
            _adding = false;
            _first = 0;
        }

        _endName.text = ends.Count == 0 ? "No runway" : GameTrackSource.RunwayName(_end.Strip, _end.Reverse, _settings.RunwayPaintedNumbers.Value);
        SetActive(_prevEnd.Rect.gameObject, ends.Count > 1);
        SetActive(_nextEnd.Rect.gameObject, ends.Count > 1);
        var rows = _arrivals.Rows(_end, _adding);
        var step = ArrivalRows - 1;
        _first = Math.Clamp(_first, 0, Math.Max(0, rows.Count - 2) / step * step);
        var count = Math.Min(ArrivalRows, rows.Count - _first);
        for (var i = 0; i < ArrivalRows; i++)
        {
            var row = _arrivalRows[i];
            SetActive(row.gameObject, i < count);
            if (i >= count) continue;
            var index = _first + i;
            row.Id = rows[index];
            row.Queued = index < _arrivals.QueuedCount;
            var identity = _tracks.ArrivalIdentity(row.Id);
            row.Number.text = row.Queued ? (index + 1).ToString() : "+";
            row.Pilot.text = identity.Name;
            row.Time.text = _arrivals.Estimate(row.Id, _end, Time.time);
            row.Type.text = identity.Type;
            row.Link.text = identity.Link;
            row.Number.color = row.Pilot.color = row.Queued ? Green : HintColor;
            row.Time.color = row.Link.color = Dim;
        }

        SetActive(_empty.gameObject, count == 0);
        _empty.text = ends.Count == 0 ? "Set an end with Runway" : _adding ? "No other tracks" : "No arrivals";
        var bottom = ArrivalHeader + Math.Max(count, 1) * ArrivalRowHeight;
        SetActive(_add.Rect.gameObject, ends.Count > 0);
        _add.Label.text = _adding ? "Cancel" : "Add aircraft";
        SetActive(_prevRows.Rect.gameObject, _first > 0);
        SetActive(_nextRows.Rect.gameObject, _first + count < rows.Count);
        _add.Rect.anchoredPosition = P(8, bottom + 4);
        _prevRows.Rect.anchoredPosition = P(142, bottom + 4);
        _nextRows.Rect.anchoredPosition = P(174, bottom + 4);
        _help.text = _adding ? "Click a track to add it." : "Click +. Drag to reorder.\nRight-click to remove.";
        SetActive(_help.gameObject, ends.Count > 0);
        Box(_help.rectTransform, 8, bottom + 31, InnerWidth, 34);
        var height = bottom + (ends.Count == 0 ? 4 : ArrivalFooter);
        if (_arrivalPanel.sizeDelta.y == height) return;
        _arrivalPanel.sizeDelta = new Vector2(ArrivalWidth, height);
        DrawBox(_arrivalBorder, 0, 0, ArrivalWidth, height, Rim);
        LayoutVersion++;
    }
}

internal sealed class ArrivalRow : MonoBehaviour, IPointerDownHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public Image Fill = null!;
    public TextMeshProUGUI Number = null!, Pilot = null!, Time = null!, Type = null!, Link = null!;
    public uint Id;
    public bool Queued;
    public bool Hovered;
    public Action<bool> Click = null!, Drag = null!;
    private uint _pressed;

    public void OnPointerDown(PointerEventData data) => _pressed = Id;
    public void OnPointerEnter(PointerEventData data) => Hovered = true;
    public void OnPointerExit(PointerEventData data) => Hovered = false;
    private void OnDisable() => Hovered = false;

    public void OnPointerClick(PointerEventData data)
    {
        if (_pressed == Id && !data.dragging && data.button != PointerEventData.InputButton.Middle)
            Click(data.button == PointerEventData.InputButton.Right);
    }

    public void OnBeginDrag(PointerEventData data)
    {
        if (_pressed == Id && data.button == PointerEventData.InputButton.Left) Drag(true);
    }

    public void OnDrag(PointerEventData data) { }

    public void OnEndDrag(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left) Drag(false);
    }
}
