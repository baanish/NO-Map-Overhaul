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

/// <summary>
/// The arrivals panel beside the full map in ATC mode, mirroring the tools menu on the other side: one runway end's
/// <see cref="ArrivalBoard{T}"/> in numbered rows, then suggestions marked +. It's built with the menu while the
/// Arrivals panel setting is on, so it adds nothing to the first full map, and isn't there at all while it's off.
/// </summary>
internal sealed partial class MapToolMenu
{
    private const float ArrivalRefreshSeconds = 0.25f;

    private readonly ArrivalBoard<Airbase.Runway> _arrivals;
    private readonly GameTrackSource _tracks;
    private readonly ArrivalRow[] _arrivalRows = new ArrivalRow[ArrivalRows];
    private RectTransform? _arrivalPanel;
    private MenuHover _arrivalHover = null!;
    private StrokeGraphic _arrivalRim = null!;
    private TextMeshProUGUI _endName = null!;
    private TextMeshProUGUI _arrivalEmpty = null!;
    private TextMeshProUGUI _arrivalHelp = null!;
    private OptionButton _previousEnd = null!;
    private OptionButton _nextEnd = null!;
    private OptionButton _addAircraft = null!;
    private OptionButton _previousRows = null!;
    private OptionButton _nextRows = null!;
    private ArrivalRow? _draggedRow;
    private bool _addingAircraft;
    private int _firstRow;
    private int _arrivalPage = ArrivalRows;
    private float _arrivalsShownAt = float.NegativeInfinity;

    /// <summary>The pointer is on the arrivals panel, so its clicks and drags aren't the map's.</summary>
    public bool ArrivalsHovered => _arrivalPanel != null && _arrivalHover.Hovered;

    private void BuildArrivals()
    {
        var fill = NewGraphic<Image>("Arrivals", _root!, raycast: true);
        fill.color = Ground;
        _arrivalPanel = fill.rectTransform;
        Box(_arrivalPanel, 0f, 0f, ArrivalWidth, 0f);
        _arrivalHover = fill.gameObject.AddComponent<MenuHover>();
        _arrivalRim = NewGraphic<StrokeGraphic>("Rim", _arrivalPanel, raycast: false);
        ArrivalText(_arrivalPanel, "ARRIVALS", 8f, 7f, 135f, NameSize, FontStyles.Bold).color = Green;
        ArrivalText(_arrivalPanel, "ONLY YOU", 147f, 9f, 53f, LabelSize, FontStyles.Bold, TextAlignmentOptions.Right).color = Dim;
        _endName = ArrivalText(_arrivalPanel, string.Empty, 35f, 34f, 138f, NameSize, FontStyles.Bold, TextAlignmentOptions.Center);
        _previousEnd = ArrivalButton("PreviousRunway", "<", 8f, 30f, 24f, () => StepEnd(-1));
        _nextEnd = ArrivalButton("NextRunway", ">", 176f, 30f, 24f, () => StepEnd(1));
        var divider = NewGraphic<Image>("Divider", _arrivalPanel, raycast: false);
        divider.color = Rim;
        Box(divider.rectTransform, 8f, 61f, InnerWidth, 1f);
        _arrivalEmpty = ArrivalText(_arrivalPanel, string.Empty, 8f, ArrivalHeader + 9f, InnerWidth, StatusSize, alignment: TextAlignmentOptions.Center);
        for (var i = 0; i < _arrivalRows.Length; i++)
        {
            _arrivalRows[i] = BuildArrivalRow(i);
        }

        _addAircraft = ArrivalButton("AddAircraft", "Add aircraft", 8f, 0f, 124f, () =>
        {
            _addingAircraft = !_addingAircraft;
            _firstRow = 0;
        });
        _previousRows = ArrivalButton("PreviousArrivals", "<", 142f, 0f, 26f, () => _firstRow -= _arrivalPage - 1);
        _nextRows = ArrivalButton("NextArrivals", ">", 174f, 0f, 26f, () => _firstRow += _arrivalPage - 1);
        _arrivalHelp = ArrivalText(_arrivalPanel, string.Empty, 8f, 0f, InnerWidth, StatusSize);
        _arrivalPanel.gameObject.SetActive(false);
    }

    private ArrivalRow BuildArrivalRow(int index)
    {
        var fill = NewGraphic<Image>("Arrival" + (index + 1), _arrivalPanel!, raycast: true);
        fill.raycastPadding = new Vector4(0f, -1f, 0f, -1f); // closes the gap between rows, so a drop there still lands
        var rect = fill.rectTransform;
        Box(rect, 8f, ArrivalHeader + index * ArrivalRowHeight, InnerWidth, ArrivalRowHeight - 2f);
        var row = fill.gameObject.AddComponent<ArrivalRow>();
        row.Fill = fill;
        row.Number = ArrivalText(rect, string.Empty, 0f, 9f, 27f, NameSize, FontStyles.Bold, TextAlignmentOptions.Center);
        row.Pilot = ArrivalText(rect, string.Empty, 30f, 1f, 117f, NameSize, FontStyles.Bold);
        row.Expected = ArrivalText(rect, string.Empty, 147f, 2f, 40f, StatusSize, alignment: TextAlignmentOptions.Right);
        row.Detail = ArrivalText(rect, string.Empty, 30f, 18f, 104f, StatusSize);
        row.Link = ArrivalText(rect, string.Empty, 134f, 18f, 53f, LabelSize, FontStyles.Bold, TextAlignmentOptions.Right);
        row.Expected.color = row.Link.color = Dim;
        row.Clicked = ClickArrival;
        row.Dragged = DragArrival;
        return row;
    }

    private OptionButton ArrivalButton(string name, string text, float x, float y, float width, Action action)
    {
        var button = NewButton(_arrivalPanel!, name, text, () =>
        {
            action();
            _arrivalsShownAt = float.NegativeInfinity;
        });
        Box(button.Rect, x, y, width, 24f);
        button.Show(false, width, 24f, Green);
        return button;
    }

    private TextMeshProUGUI ArrivalText(RectTransform parent, string text, float x, float y, float width, float size,
        FontStyles extra = FontStyles.Normal, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
    {
        var label = NewText(parent, text, size, extra, alignment);
        label.richText = false; // pilots' names
        label.overflowMode = TextOverflowModes.Ellipsis;
        PlaceLine(label, x, y, width, size);
        return label;
    }

    private void StepEnd(int step)
    {
        _arrivals.StepShown(step);
        ForgetArrivalInput();
    }

    private void ForgetArrivalInput()
    {
        _draggedRow = null;
        _addingAircraft = false;
        _firstRow = 0;
        _arrivalsShownAt = float.NegativeInfinity;
    }

    private void ClickArrival(ArrivalRow row, bool right)
    {
        if (row.Queued)
        {
            if (right && !MapToolHost.GameOrdersRightClick(SceneSingleton<DynamicMap>.i))
            {
                _arrivals.Leave(row.Id); // the aircraft pressed on, whichever end shows by now
            }
        }
        else if (!right)
        {
            _arrivals.Join(row.Id, row.PressedEnd);
            _addingAircraft = false;
            _firstRow = 0;
        }

        _arrivalsShownAt = float.NegativeInfinity;
    }

    private void DragArrival(ArrivalRow row, bool dropped)
    {
        if (!dropped)
        {
            _draggedRow = row.Queued ? row : null;
            return;
        }

        if (_draggedRow != row)
        {
            return;
        }

        foreach (var target in _arrivalRows)
        {
            if (target.Queued && target.Hovered)
            {
                _arrivals.Move(row.Id, target.Id);
                break;
            }
        }

        _draggedRow = null;
        _arrivalsShownAt = float.NegativeInfinity;
    }

    /// <summary>
    /// Per frame of the full map while the panel exists: the rows' highlights, and four times a second what they say. The
    /// rows hold still through a drag, so none moves from under the pointer.
    /// </summary>
    private void ShowArrivals(DynamicMap map, bool show)
    {
        if (_arrivalPanel!.gameObject.activeSelf != show)
        {
            _arrivalPanel.gameObject.SetActive(show);
            LayoutVersion++;
        }

        if (!show)
        {
            ForgetArrivalInput();
            return;
        }

        foreach (var row in _arrivalRows)
        {
            row.Fill.color = Fade(HudGreen, row == _draggedRow ? 0.32f : row.Hovered ? 0.18f : row.Queued ? 0.08f : 0f);
        }

        if (_draggedRow != null || Time.unscaledTime - _arrivalsShownAt < ArrivalRefreshSeconds)
        {
            return;
        }

        _arrivalsShownAt = Time.unscaledTime;
        var rows = _arrivals.Rows(_addingAircraft);
        // A page keeps the one before's last row, so an aircraft can be dragged from page to page.
        _firstRow = Math.Clamp(_firstRow, 0, Math.Max(0, rows.Count - 2) / (_arrivalPage - 1) * (_arrivalPage - 1));
        var count = Math.Min(_arrivalPage, rows.Count - _firstRow);
        for (var i = 0; i < _arrivalRows.Length; i++)
        {
            var row = _arrivalRows[i];
            SetActive(row.gameObject, i < count);
            if (i < count)
            {
                row.Id = rows[_firstRow + i];
                row.End = _arrivals.Shown;
                row.Queued = _firstRow + i < _arrivals.QueuedCount;
                var (name, detail, link) = _tracks.ArrivalIdentity(row.Id);
                row.Number.text = row.Queued ? (_firstRow + i + 1).ToString() : "+";
                row.Pilot.text = name;
                row.Expected.text = _arrivals.Expected(row.Id, Time.time);
                row.Detail.text = detail;
                row.Link.text = link;
                row.Number.color = row.Pilot.color = row.Queued ? Green : HintColor;
            }
        }

        var end = _arrivals.Shown;
        // An erased marked runway stays on the board until ATC mode's next sweep.
        _endName.text = end is { } shown && shown.Strip.Start != null ? GameTrackSource.RunwayName(shown.Strip, shown.Reverse, _settings.RunwayPaintedNumbers.Value) : "No runway";
        SetActive(_previousEnd.Rect.gameObject, _arrivals.Ends.Count > 1);
        SetActive(_nextEnd.Rect.gameObject, _arrivals.Ends.Count > 1);
        SetActive(_arrivalEmpty.gameObject, count == 0);
        _arrivalEmpty.text = end == null ? "Set an end with Runway" : _addingAircraft ? "No other tracks" : "No arrivals";
        var bottom = ArrivalHeader + Math.Max(count, 1) * ArrivalRowHeight;
        SetActive(_addAircraft.Rect.gameObject, end != null);
        _addAircraft.Label.text = _addingAircraft ? "Cancel" : "Add aircraft";
        _addAircraft.Rect.anchoredPosition = P(8f, bottom + 4f);
        SetActive(_previousRows.Rect.gameObject, _firstRow > 0);
        _previousRows.Rect.anchoredPosition = P(142f, bottom + 4f);
        SetActive(_nextRows.Rect.gameObject, _firstRow + count < rows.Count);
        _nextRows.Rect.anchoredPosition = P(174f, bottom + 4f);
        SetActive(_arrivalHelp.gameObject, end != null);
        _arrivalHelp.text = _addingAircraft ? "Click an aircraft to add it."
            : MapToolHost.GameOrdersRightClick(map) ? "Right-click orders the selected\nunit. Deselect it to remove."
            : "Click + to add. Drag to reorder.\nRight-click to remove.";
        Box(_arrivalHelp.rectTransform, 8f, bottom + 31f, InnerWidth, 34f);
        var height = bottom + (end == null ? 4f : ArrivalFooter);
        if (_arrivalPanel.sizeDelta.y != height)
        {
            _arrivalPanel.sizeDelta = new Vector2(ArrivalWidth, height);
            DrawBox(_arrivalRim, 0f, 0f, ArrivalWidth, height, Rim);
            LayoutVersion++;
        }
    }
}

/// <summary>One row of the arrivals panel. It reports clicks and drags; <see cref="MapToolMenu"/> decides what they do.</summary>
internal sealed class ArrivalRow : MonoBehaviour, IPointerDownHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public Image Fill = null!;
    public TextMeshProUGUI Number = null!;
    public TextMeshProUGUI Pilot = null!;
    public TextMeshProUGUI Expected = null!;
    public TextMeshProUGUI Detail = null!;
    public TextMeshProUGUI Link = null!;
    public uint Id;
    public bool Queued;

    /// <summary>The runway end the row was last drawn for.</summary>
    public (Airbase.Runway Strip, bool Reverse)? End;

    /// <summary>A left click, or a right click for true.</summary>
    public Action<ArrivalRow, bool> Clicked = null!;

    /// <summary>A drag of this row starting, or ending for true.</summary>
    public Action<ArrivalRow, bool> Dragged = null!;

    /// <summary>The aircraft pressed on. Rows can change under a held button, and a click must not reach another aircraft.</summary>
    private uint _pressedId;

    /// <summary><see cref="End"/> at the press. A sweep can change the end shown before the release.</summary>
    public (Airbase.Runway Strip, bool Reverse)? PressedEnd { get; private set; }

    public bool Hovered { get; private set; }

    void IPointerEnterHandler.OnPointerEnter(PointerEventData eventData) => Hovered = true;

    void IPointerExitHandler.OnPointerExit(PointerEventData eventData) => Hovered = false;

    private void OnDisable() => Hovered = false;

    void IPointerDownHandler.OnPointerDown(PointerEventData eventData)
    {
        _pressedId = Id;
        PressedEnd = End;
    }

    void IPointerClickHandler.OnPointerClick(PointerEventData eventData)
    {
        var right = eventData.button == PointerEventData.InputButton.Right;
        // Adding puts another aircraft on this row, which the second click of a double-click would add too.
        if (_pressedId == Id && !eventData.dragging && (right || (eventData.button == PointerEventData.InputButton.Left && eventData.clickCount < 2)))
        {
            Clicked(this, right);
        }
    }

    void IBeginDragHandler.OnBeginDrag(PointerEventData eventData)
    {
        if (_pressedId == Id && eventData.button == PointerEventData.InputButton.Left)
        {
            Dragged(this, false);
        }
    }

    /// <summary>Unity starts a drag only on an object that handles this too.</summary>
    void IDragHandler.OnDrag(PointerEventData eventData)
    {
    }

    void IEndDragHandler.OnEndDrag(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            Dragged(this, true);
        }
    }
}
