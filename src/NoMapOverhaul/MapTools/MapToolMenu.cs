using System.Collections.Generic;
using NoMapOverhaul.Drawing;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using NoMapOverhaul.MapTools.Track;
using NoMapOverhaul.Runways;
using NoMapOverhaul.Sharing;
using static NoMapOverhaul.MapTools.MenuPlan;

namespace NoMapOverhaul.MapTools;

/// <summary>
/// What a click in the menu asked for. Tool, Option, Swatch, and the custom swatch commands carry an index; a custom
/// swatch's is its slot, where the slot just past the custom colours opens the colour picker. StepChannel carries the
/// number of channels to step by, negative for back, and StepPlayers the pages of the PLAYERS roster. BlockPlayer carries
/// the row on the shown page.
/// </summary>
internal enum MenuCommand
{
    None,
    Toggle,
    Tool,
    Option,
    Swatch,
    CustomSwatch,
    RemoveCustomSwatch,
    Undo,
    Redo,
    Clear,
    StepChannel,
    ToggleSharing,
    EditChannels,
    ToggleAtc,
    StepPlayers,
    BlockPlayer,
}

/// <summary>
/// The map tools' menu on the full map, in the game's MFD green on dark. Closed, it is the Tools button alone, just left
/// of the map's top-left corner. Open, a band beside the button names the channel being drawn to, with two arrows (and the
/// mouse wheel over the band) that step through the broadcast channels. The body below it shows the tool controls
/// or the Channels editor. A pinned channel keeps the band visible after the tools close.
/// <see cref="ToolboxLayout"/> places the controls in design pixels, which are map canvas units. The map
/// canvas, like the game's HUD, is a 1920x1080 reference scaled to the screen's height, so the menu and its text scale
/// with the game's UI. Text is in the HUD label's font.
/// Where the screen has room left of the map the menu stands there, on the map's parent canvas, since the map's
/// <c>RectMask2D</c> would clip it; otherwise it sits a little inside the map's corner, on the map's own canvas. It hides
/// whenever the map isn't the full map. Under the menu lies the <see cref="MapPointerCatcher"/> that covers the map while
/// a tool is active. Clicks only record a <see cref="MenuCommand"/>; the host applies it in the plugin's guarded update,
/// so nothing the menu starts can throw inside Unity's event system.
/// </summary>
internal sealed partial class MapToolMenu
{
    private const float SwatchChip = 14f;
    private const float SwatchRing = 20f;
    private const float PanelMargin = 8f;
    private const float AuthorSize = 15f;
    private const float Feather = 1f;
    private const float DimOpacity = 0.6f;
    private const float DisabledOpacity = 0.35f;
    private const int MaxOptions = 6;
    private const string FullStatus = "Drawing limit reached: erase or undo to draw more.";

    private static readonly Color Ground = MapTextStyle.Ground;
    private static readonly Color Rim = Rgb(0x2BE127, 0.32f);
    private static readonly Color Green = Rgb(0x41FF52, 1f);
    private static readonly Color Dim = Rgb(0x41FF52, DimOpacity);
    private static readonly Color HudGreen = Rgb(0x2BE127, 1f);
    private static readonly Color Ink = MapTextStyle.Ink;
    private static readonly Color HintColor = Rgb(0xC8F5CD, 1f);
    private static readonly Color WarnColor = Rgb(0xFFB23E, 1f);
    private static readonly Color RingColor = Rgb(0xE8FFE8, 1f);

    /// <summary>A cell's fill is the HUD green, faded by the button: clear at rest, a wash under the pointer.</summary>
    private static readonly ColorBlock CellLook = Look(0f, 0.16f, 0.32f);

    /// <summary>A picked cell's fill stays solid.</summary>
    private static readonly ColorBlock PickedLook = Look(0.9f, 0.9f, 0.9f);

    private readonly ModSettings _settings;
    private readonly MeasureText _measureText;
    private readonly List<Cell> _toolCells = new();
    private readonly List<OptionButton> _options = new();
    private readonly List<string> _optionTexts = new();
    private readonly List<(TextMeshProUGUI Text, FontStyles Extra)> _texts = new();
    private readonly List<GameObject> _customSwatches = new();
    private readonly List<Image> _customChips = new();
    private readonly List<RectTransform> _areas = new(3);
    private readonly Vector3[] _corners = new Vector3[4];
    private RectTransform? _root;
    private RectTransform? _outside;
    private RectTransform _panel = null!;
    private PolygonGraphic _bandFill = null!;
    private Image _bodyFill = null!;
    private StrokeGraphic _rim = null!;
    private StrokeGraphic _dividers = null!;
    private Cell _head = null!;
    private Image _headLine = null!;
    private GameObject _band = null!;
    private MenuHover _bandHover = null!;
    private MenuHover _panelHover = null!;
    private StrokeGraphic _bandIcon = null!;
    private StrokeGraphic _warnIcon = null!;
    private TextMeshProUGUI _drawToLabel = null!;
    private TextMeshProUGUI _posText = null!;
    private TextMeshProUGUI _shareText = null!;
    private Image _atcBadge = null!;
    private StepButton _previous = null!;
    private StepButton _next = null!;
    private TextMeshProUGUI[] _nameLines = null!;
    private GameObject _main = null!;
    private Cell _undo = null!;
    private Cell _redo = null!;
    private Cell _clear = null!;
    private StrokeGraphic _swatchRing = null!;
    private RectTransform _palette = null!;
    private StrokeGraphic _rules = null!;
    private OptionButton _players = null!;
    private RectTransform _content = null!;
    private RectMask2D _mask = null!;
    private Image _thumb = null!;
    private MenuHover _bodyHover = null!;
    private TextMeshProUGUI _counter = null!;
    private TextMeshProUGUI[] _hintLines = null!;
    private TextMeshProUGUI _sharingLabel = null!;
    private OptionButton _sharingSwitch = null!;
    private OptionButton _channelsButton = null!;
    private TextMeshProUGUI _atcLabel = null!;
    private OptionButton _atcSwitch = null!;
    private TextMeshProUGUI[] _statusLines = null!;
    private TextMeshProUGUI[] _rosterNames = null!;
    private TextMeshProUGUI[] _rosterDetails = null!;
    private TextMeshProUGUI[] _rosterSteamNames = null!;
    private OptionButton[] _rosterButtons = null!;
    private TextMeshProUGUI _rosterPageText = null!;
    private StepButton _rosterPrevious = null!;
    private StepButton _rosterNext = null!;
    private TextMeshProUGUI _measure = null!;
    private MapText _authorLabel = null!;
    private string? _shownAuthor;
    private TextMeshProUGUI? _authorFont;
    private Vector2 _authorSize;
    private Vector2 _authorAt;
    private readonly List<PixelBox> _authorObstacles = new();
    private PixelBox _mapBox;

    private RailIcon _lastIcon = RailIcon.Tools;
    private bool _usesColor;
    private bool _playersOpen;
    private bool _canUndo;
    private bool _canRedo;
    private bool _canClear;
    private float _scroll;
    private float _overflow;
    private float _visible;
    private float _available;
    private float _pixelsPerDesign;
    private PixelBox[] _hud = System.Array.Empty<PixelBox>();
    private TextMeshProUGUI? _fontSource;
    private (MenuCommand Command, int Index) _command;
    private MenuPlace _place;

    /// <summary>The map's screen rectangle and the screen size the menu was last placed for.</summary>
    private (Rect Map, int Width, int Height, float Scale)? _placedFor;
    private Vector2 _mapSize;

    /// <summary>What the last layout showed; a difference in any of them lays the menu out again.</summary>
    private int _shape = -1;
    private bool _page;
    private int _shownTool = -2;
    private string _hint = string.Empty;
    private bool _warning;
    private int _pickedOption;
    private string _count = string.Empty;
    private string _status = string.Empty;
    private string _drawTo = string.Empty;
    private string? _notesOwner;
    private string _notesLabel = "Private notes";
    private IReadOnlyList<string>? _broadcastNames;
    private IReadOnlyList<RosterRow>? _roster;
    private int _rosterPage;
    private bool _rosterPaged;
    private string _pos = string.Empty;
    private int _share = -1;
    private bool _atc;
    private bool _sharingOn;
    private bool _atcOn;
    private bool _dirty;

    /// <summary>Frames left to lay out again after a build or a font change, while TextMeshPro wakes and measures.</summary>
    private int _settle;
    private int _shownSwatch = -2;
    private IReadOnlyList<ShapeColor>? _shownCustom;
    private int _colorPanelVersion;

    public MapToolMenu(ModSettings settings, ArrivalBoard<Airbase.Runway> arrivals, GameTrackSource tracks)
    {
        _settings = settings;
        _arrivals = arrivals;
        _tracks = tracks;
        _measureText = (text, size) => _measure.GetPreferredValues(text).x * (size / NameSize);
    }

    public MapPointerCatcher? Catcher { get; private set; }

    /// <summary>The channel editor that replaces the column, or null before the menu is built.</summary>
    public MapChannelsPage? Channels { get; private set; }

    public MapColorPanel? ColorPanel { get; private set; }

    /// <summary>The parts of the menu over the map, which drawn labels keep clear of.</summary>
    public IReadOnlyList<RectTransform> Areas => _areas;

    /// <summary>Goes up whenever an area moves, resizes, shows or hides.</summary>
    public int LayoutVersion { get; private set; }

    /// <summary>The command recorded since the last call, and forgets it.</summary>
    public (MenuCommand Command, int Index) TakeCommand()
    {
        var command = _command;
        _command = default;
        return command;
    }

    /// <summary>
    /// Builds the menu, hidden, on a map whose mission is loading, so the first full map opens without the stall of
    /// making it. A menu reset later is built by the next <see cref="Render"/>.
    /// </summary>
    public void Prepare(DynamicMap map, IReadOnlyList<MapTool> tools, IReadOnlyList<RailIcon> icons, IReadOnlyList<int> shown)
    {
        EnsureBuilt(map, tools, icons, shown);
        Hide();
    }

    /// <summary>
    /// Shows the menu on the full map: open with the tool at <paramref name="activeTool"/>, or closed for -1, when
    /// <paramref name="band"/> shows the band alone. The grid holds the <paramref name="shown"/> tools, which the menu is
    /// built for: reset it when they change. A null key is a click-only tool's.
    /// </summary>
    public void Render(DynamicMap map, IReadOnlyList<MapTool> tools, IReadOnlyList<RailIcon> icons, IReadOnlyList<int> shown,
        IReadOnlyList<MapKey?> keys, int activeTool, ShapeStore store, ShapeColor color, IReadOnlyList<ShapeColor> customColors,
        TextMeshProUGUI? hudStyle, string sharingStatus, bool statusWarning, DrawingChannels broadcast,
        ShareState share, bool atc, bool atcOn, bool band,
        IReadOnlyList<RosterRow>? roster, int rosterPage)
    {
        EnsureBuilt(map, tools, icons, shown);
        var open = activeTool >= 0;
        if (_placedFor == null)
        {
            SetActive(_root!.gameObject, true);
            SetActive(_outside!.gameObject, true);
        }

        PlaceMenu(map);
        if (_arrivalPanel != null)
        {
            ShowArrivals(map, atc);
        }

        if (_shape < 0 || open != (_shape == (int)MenuShape.Open))
        {
            SetActive(Catcher!.gameObject, open);
            if (!open)
            {
                ColorPanel!.Close();
                if (Channels!.Open) Channels.Close();
            }
        }

        if (ColorPanel!.Open) ColorPanel.Render(hudStyle);
        if (_colorPanelVersion != ColorPanel.LayoutVersion)
        {
            _colorPanelVersion = ColorPanel.LayoutVersion;
            LayoutVersion++;
        }

        if (!ReferenceEquals(hudStyle, _fontSource) && hudStyle != null)
        {
            _fontSource = hudStyle;
            foreach (var (text, extra) in _texts)
            {
                MapTextStyle.Apply(text, hudStyle, extra, text.color == Ink);
            }

            _settle = 2;
        }

        var hint = string.Empty;
        var warning = false;
        if (open)
        {
            if (Channels!.Open) _dirty |= Channels.Render(sharingStatus, hudStyle, PrivateLabel());
            if (_shownTool != activeTool || _page != Channels.Open)
            {
                _scroll = 0f;
            }

            _lastIcon = icons[activeTool];
            _dirty |= Set(ref _canUndo, store.CanUndo) | Set(ref _canRedo, store.CanRedo) | Set(ref _canClear, store.Shapes.Count > 0);
            _dirty |= Set(ref _status, statusWarning ? sharingStatus : string.Empty) |
                Set(ref _atcOn, atcOn) | Set(ref _sharingOn, _settings.MapSharingEnabled.Value) | Set(ref _roster, roster) |
                Set(ref _rosterPage, rosterPage);
            var tool = tools[activeTool];
            _dirty |= Set(ref _usesColor, tool.UsesColor);
            if (_usesColor && !Channels.Open && !ReferenceEquals(customColors, _shownCustom)) _dirty = true;
            hint = tool.Status;
            warning = tool.Warning;
            if (hint.Length == 0 && store.IsFull)
            {
                hint = FullStatus;
                warning = true;
            }

            var labels = tool.Options;
            var count = Mathf.Min(labels.Count, MaxOptions);
            var same = count == _optionTexts.Count;
            for (var i = 0; same && i < count; i++)
            {
                same = ReferenceEquals(labels[i], _optionTexts[i]);
            }

            if (!same)
            {
                _optionTexts.Clear();
                for (var i = 0; i < count; i++)
                {
                    _optionTexts.Add(labels[i]);
                }

                _dirty = true;
            }

            _dirty |= Set(ref _pickedOption, tool.PickedOption) | Set(ref _count, tool.Counter);
        }

        var drawTo = store.DrawingPrivate ? PrivateLabel() : store.DrawingChannel.Length == 0 ? "Local" : store.DrawingChannel;
        if (Set(ref _drawTo, drawTo) | Set(ref _broadcastNames, broadcast.Names))
        {
            var index = -1;
            for (var i = 0; i < broadcast.Names.Count && index < 0; i++)
            {
                if (broadcast.Names[i] == store.DrawingChannel)
                {
                    index = i;
                }
            }

            _pos = store.DrawingPrivate && broadcast.PrivateSlotAvailable && broadcast.Names.Count > 0 ? "0"
                : index >= 0 && broadcast.Names.Count > 1 ? (index + 1) + "/" + broadcast.Names.Count : string.Empty;
            _dirty = true;
        }

        var shape = open ? MenuShape.Open : band ? MenuShape.Band : MenuShape.Head;
        _dirty |= Set(ref _shape, (int)shape) | Set(ref _page, open && Channels!.Open) | Set(ref _shownTool, activeTool) |
            Set(ref _hint, hint) | Set(ref _warning, warning) | Set(ref _share, (int)share) | Set(ref _atc, atc);
        if (_settle > 0)
        {
            _settle--;
            _dirty = true;
        }

        if (_dirty)
        {
            _dirty = false;
            Layout(shape, customColors.Count);
            _head.Show(false, true);
            if (open)
            {
                for (var i = 0; i < _toolCells.Count; i++)
                {
                    var keyText = keys[shown[i]] is { } key ? MapKeyBindings.Text(key) : string.Empty;
                    _toolCells[i].SetKey(keyText);
                    _toolCells[i].Show(shown[i] == activeTool, true);
                }

                _undo.SetKey(MapKeyBindings.Text(MapKey.Undo));
                _redo.SetKey(MapKeyBindings.Text(MapKey.Redo));
            }
        }

        if (shape != MenuShape.Head && _pos.Length > 0)
        {
            _previous.Show();
            _next.Show();
            if (_bandHover.Hovered && Input.mouseScrollDelta.y != 0f)
            {
                Record(MenuCommand.StepChannel, Input.mouseScrollDelta.y > 0f ? -1 : 1);
            }
        }

        if (open && _overflow > 0f && _bodyHover.Hovered && Input.mouseScrollDelta.y != 0f)
        {
            Scroll(_scroll - Input.mouseScrollDelta.y * 52f);
        }

        if (!open || _page)
        {
            return;
        }

        if (_rosterPaged)
        {
            _rosterPrevious.Show();
            _rosterNext.Show();
        }

        if (_usesColor)
        {
            ShowCustomSwatches(customColors);
            ShowSwatch(IndexOf(color, customColors));
        }
    }

    /// <summary>Hides the menu and forgets a pending click, when the map is no longer the full map.</summary>
    public void Hide()
    {
        if (Channels is { Open: true })
        {
            Channels.Close();
        }

        ColorPanel?.Close();
        if (_arrivalPanel != null)
        {
            ForgetArrivalInput();
        }

        _command = default;
        _placedFor = null;
        if (_root != null)
        {
            SetActive(_root.gameObject, false);
        }

        if (_outside != null)
        {
            SetActive(_outside.gameObject, false);
        }
    }

    /// <summary>Destroys the menu, so the next render builds it again.</summary>
    public void Reset()
    {
        Channels = null;
        ColorPanel = null;
        _arrivalPanel = null;
        ForgetArrivalInput();
        if (_root != null)
        {
            Object.Destroy(_root.gameObject);
        }

        if (_outside != null)
        {
            Object.Destroy(_outside.gameObject);
        }

        _root = null;
        _outside = null;
        Catcher = null;
        _toolCells.Clear();
        _options.Clear();
        _optionTexts.Clear();
        _texts.Clear();
        _customSwatches.Clear();
        _customChips.Clear();
        _areas.Clear();
        _colorPanelVersion = 0;
        _placedFor = null;
        _fontSource = null;
        _command = default;
        _shape = -1;
        _shownTool = -2;
        _shownSwatch = -2;
        _shownCustom = null;
        _shownAuthor = null;
        _broadcastNames = null;
        LayoutVersion++;
    }

    /// <summary>Whether the pointer is over the Tools button.</summary>
    public bool HeadHovered => _root != null && _head.Hover.Hovered;

    /// <summary>Whether the pointer is over any part of the menu but the colour picker, which records its own presses.</summary>
    public bool Hovered => _root != null && _panelHover.Hovered;

    /// <summary>The pointer is on a band whose channel the wheel steps, so the wheel isn't the map's to zoom with.</summary>
    public bool WheelSteps => _root != null && ((_pos.Length > 0 && _bandHover.Hovered) || (_overflow > 0f && _bodyHover.Hovered));

    /// <summary>
    /// Shows who drew the teammate's drawing under the cursor, beside the cursor and clear of the menu and the game's HUD,
    /// or hides the label for an empty name.
    /// </summary>
    public void ShowAuthor(string author, TextMeshProUGUI? hudStyle)
    {
        if (author.Length == 0 || _placedFor == null)
        {
            _authorLabel.Visible = false;
            return;
        }

        _authorLabel.Visible = true;
        if (!ReferenceEquals(author, _shownAuthor) || !ReferenceEquals(hudStyle, _authorFont))
        {
            _authorLabel.Set(author, AuthorSize * MenuPlan.ClampScale(_settings.MapToolMenuScale.Value), HintColor, hudStyle);
            _authorSize = _authorLabel.PlacementSize;
            _shownAuthor = _authorLabel.Ready ? author : null; // TextMeshPro sizes nothing before it wakes; try again next frame
            _authorFont = hudStyle;
        }

        _authorObstacles.Clear();
        _authorObstacles.AddRange(_hud);
        for (var i = 0; i < _areas.Count; i++)
        {
            var area = _areas[i];
            if (area != null && area.gameObject.activeInHierarchy)
            {
                area.GetWorldCorners(_corners);
                _authorObstacles.Add(new PixelBox(_corners[0].x, Screen.height - _corners[2].y, _corners[2].x - _corners[0].x,
                    _corners[2].y - _corners[0].y));
            }
        }

        Vector2 mouse = Input.mousePosition;
        var (x, y) = MenuLayout.AuthorLabel(_mapBox, _pixelsPerDesign, mouse.x, Screen.height - mouse.y, _authorSize.x, _authorSize.y,
            _authorObstacles);
        var at = P(x + 1f, y + 1f);
        if (at != _authorAt)
        {
            _authorAt = at;
            _authorLabel.Rect.anchoredPosition = at;
        }
    }

    /// <summary>Lays out everything that depends on what the menu shows: its outline, the band and the column's flow.</summary>
    private void Layout(MenuShape shape, int customCount)
    {
        var band = shape != MenuShape.Head;
        var open = shape == MenuShape.Open;
        var main = open && !_page;
        var height = main ? LayoutMain(customCount) : open ? Channels!.Layout(_measureText) : 0f;
        _visible = ToolboxLayout.VisibleHeight(height, _available, _placedFor!.Value.Scale);
        var bottom = BandHeight + _visible;
        _overflow = height - _visible;
        _mask.enabled = _overflow > 0f;
        SetActive(_thumb.gameObject, _overflow > 0f);
        Scroll(_scroll);
        SetActive(_band, band);
        SetActive(_bodyFill.gameObject, open);
        SetActive(_main, main);
        SetActive(_headLine.gameObject, open);

        var left = band ? ToolboxLayout.Left : HL;
        var width = HR - left;
        Box(_bandFill.rectTransform, left, 0f, width, BandHeight);
        _bandFill.SetPoints(P(0f, 0f), P(width - 6f, 0f), P(width, 6f), P(width, BandHeight), P(0f, BandHeight));
        Box(_bodyFill.rectTransform, ToolboxLayout.Left, BandHeight, ToolboxLayout.Width, _visible);
        _rim.Clear();
        foreach (var point in Outline(shape, bottom, ToolboxLayout.Left))
        {
            _rim.AddPoint(P(point.X, point.Y));
        }

        _rim.EndStroke(true, 0.5f, Rim, 0f, Rim, Feather);
        _rim.Apply();

        _dividers.Clear();
        if (band)
        {
            _dividers.AddPoint(P(HL, 6f));
            _dividers.AddPoint(P(HL, 42f));
            EndLine(_dividers, Rim);
        }

        if (open)
        {
            _dividers.AddPoint(P(ToolboxLayout.Left, BandHeight));
            _dividers.AddPoint(P(XR, BandHeight));
            EndLine(_dividers, Rim);
        }

        if (band)
        {
            _dividers.AddPoint(P(ToolboxLayout.Left + 43f, 8f));
            _dividers.AddPoint(P(ToolboxLayout.Left + 43f, 40f));
            EndLine(_dividers, Rim);
        }

        _dividers.Apply();
        if (band) LayoutBand(_lastIcon);
        LayoutVersion++;
    }

    private void Scroll(float offset)
    {
        _scroll = Mathf.Clamp(offset, 0f, _overflow);
        _content.anchoredPosition = new Vector2(0f, _scroll);
        if (_page) Channels!.ShowDirectory(_scroll, _visible);
        if (_overflow <= 0f) return;
        var fraction = _visible / (_overflow + _visible);
        Box(_thumb.rectTransform, ToolboxLayout.Width - 4f, _scroll * fraction, 2f, _visible * fraction);
    }

    private void AddRule(float y)
    {
        _rules.AddPoint(P(9f, y));
        _rules.AddPoint(P(ToolboxLayout.Width - 9f, y));
        EndLine(_rules, Rim);
    }

    private void LayoutBand(RailIcon toolIcon)
    {
        var steps = _pos.Length > 0;
        SetActive(_warnIcon.gameObject, _warning);
        RailIcons.Draw(_bandIcon, toolIcon, P(16f, 16f), 22f / 24f, Feather, Green);
        if (_warning) RailIcons.DrawWarning(_warnIcon, P(ToolboxLayout.Left + 34f, 3f), 0.75f, Feather, WarnColor, Ground);

        var plan = Band(true, steps, _drawTo, _measureText, ToolboxLayout.Left + 19f);
        var labelWidth = _measureText(_drawToLabel.text, LabelSize);
        PlaceLine(_drawToLabel, plan.TextX, 4f, labelWidth, LabelSize);
        SetActive(_posText.gameObject, steps);
        _posText.text = _pos;
        PlaceLine(_posText, plan.TextX + labelWidth + 8f, 4f, 40f, LabelSize);

        var share = (ShareState)_share;
        _shareText.text = share == ShareState.On ? "SHARING ON" : share == ShareState.Waiting ? "WAITING"
            : share == ShareState.ReceiveOnly ? "RECEIVE" : "SHARING OFF";
        _shareText.color = share == ShareState.On ? Green : share == ShareState.Off ? Dim : HintColor;
        var shareWidth = _measureText(_shareText.text, LabelSize);
        PlaceLine(_shareText, HL - 10f - shareWidth, 4f, shareWidth, LabelSize);
        SetActive(_atcBadge.gameObject, _atc);
        if (_atc)
        {
            var atcWidth = _measureText("ATC", LabelSize) + 6f;
            Box(_atcBadge.rectTransform, HL - 10f - shareWidth - 8f - atcWidth, 3f, atcWidth, LabelSize + 6f);
        }

        SetActive(_previous.Rect.gameObject, steps);
        SetActive(_next.Rect.gameObject, steps);
        ShowLines(_nameLines, plan.Name, HintColor);
    }

    private float LayoutMain(int customCount)
    {
        var header = ToolboxLayout.Header(_toolCells.Count, _hint, _measureText);
        _rules.Clear();
        AddRule(header.Divider);
        for (var i = 0; i < _toolCells.Count; i++) _toolCells[i].Place(header.Tools[i]);

        var lines = header.HintLines;
        var y = header.Divider + 9f;
        for (var i = 0; i < _hintLines.Length; i++)
        {
            var label = _hintLines[i];
            SetActive(label.gameObject, i < lines.Count);
            if (i >= lines.Count) continue;
            label.text = lines[i];
            label.color = _warning ? WarnColor : HintColor;
            PlaceLine(label, 9f, y, ToolboxLayout.Inner, NameSize);
            y += 17f;
        }

        y += 10f;
        SetActive(_palette.gameObject, _usesColor);
        if (_usesColor)
        {
            Box(_palette, (ToolboxLayout.Width - 196f) / 2f, y, 0f, 0f);
            y += customCount > 0 ? 60f : 32f;
        }

        SetActive(_counter.gameObject, _count.Length > 0);
        if (_count.Length > 0)
        {
            _counter.text = _count;
            PlaceLine(_counter, 9f, y, ToolboxLayout.Inner, NameSize);
            y += 21f;
        }

        var options = OptionBoxes(_optionTexts, _measureText, 9f, ToolboxLayout.Width - 9f, ref y);
        for (var i = 0; i < _options.Count; i++)
        {
            SetActive(_options[i].Rect.gameObject, i < options.Count);
            if (i < options.Count) _options[i].Place(options[i], _optionTexts[i], i == _pickedOption);
        }

        var x = 9f;
        PlaceAction(_undo, _canUndo, ref x, y);
        PlaceAction(_redo, _canRedo, ref x, y);
        PlaceAction(_clear, _canClear, ref x, y);
        if (x > 9f) y += 36f;
        AddRule(y);
        _rules.Apply();
        var switches = ToolboxLayout.Switches(y + 29f);
        PlaceLine(_sharingLabel, switches.Sharing.X, y + 8f, 64f, LabelSize);
        PlaceLine(_atcLabel, switches.Atc.X, y + 8f, 64f, LabelSize);
        _sharingSwitch.Place(switches.Sharing, _sharingOn ? "On" : "Off", _sharingOn);
        _channelsButton.Place(switches.Channels, "Channels", false);
        _atcSwitch.Place(switches.Atc, _atcOn ? "On" : "Off", _atcOn);
        y = switches.Atc.Bottom + 9f;

        var warning = Wrap(_status, StatusSize, ToolboxLayout.Inner, _statusLines.Length, _measureText);
        for (var i = 0; i < _statusLines.Length; i++)
        {
            SetActive(_statusLines[i].gameObject, i < warning.Count);
            if (i >= warning.Count) continue;
            _statusLines[i].text = warning[i];
            _statusLines[i].color = WarnColor;
            _statusLines[i].fontSize = StatusSize;
            PlaceLine(_statusLines[i], 9f, y, ToolboxLayout.Inner, StatusSize);
            y += 15f;
        }

        return LayoutRoster(y) + 2f;
    }

    private static void PlaceAction(Cell cell, bool show, ref float x, float y)
    {
        SetActive(cell.Rect.gameObject, show);
        if (!show) return;
        Box(cell.Rect, x, y, 64f, 32f);
        cell.Show(false, true);
        x += 68f;
    }

    private float LayoutRoster(float y)
    {
        var count = _roster?.Count ?? 0;
        SetActive(_players.Rect.gameObject, count > 0);
        if (count == 0) _playersOpen = false;
        var right = ToolboxLayout.Width - 9f;
        var pages = count == 0 ? 1 : PlayerRoster.Pages(count, PlayerRoster.RowsPerPage(_roster!));
        _rosterPaged = _playersOpen && pages > 1;
        if (count > 0)
        {
            _players.Place(new PixelBox(9f, y, ToolboxLayout.Inner - (_rosterPaged ? 90f : 0f), 26f), "Players " + count, _playersOpen);
        }
        SetActive(_rosterPageText.gameObject, _rosterPaged);
        SetActive(_rosterPrevious.Rect.gameObject, _rosterPaged);
        SetActive(_rosterNext.Rect.gameObject, _rosterPaged);
        if (_rosterPaged)
        {
            Box(_rosterPrevious.Rect, right - 84f, y + 3f, 20f, 20f);
            Box(_rosterNext.Rect, right - 20f, y + 3f, 20f, 20f);
            _rosterPageText.text = (_rosterPage + 1) + "/" + pages;
            PlaceLine(_rosterPageText, right - 64f, y + 6f, 44f, LabelSize);
        }

        if (count > 0) y += 32f;
        var rows = _playersOpen ? ToolboxLayout.Players(_roster!, _rosterPage, y, _measureText) : null;
        var textWidth = ToolboxLayout.Inner - RosterButtonWidth - 6f;
        for (var i = 0; i < _rosterButtons.Length; i++)
        {
            var row = rows != null && i < rows.Count;
            SetActive(_rosterNames[i].gameObject, row);
            SetActive(_rosterDetails[i].gameObject, row);
            SetActive(_rosterSteamNames[i].gameObject, row && rows![i].SteamName != null);
            SetActive(_rosterButtons[i].Rect.gameObject, row);
            if (!row)
            {
                continue;
            }

            var line = rows![i];
            _rosterNames[i].text = line.Name.Text;
            _rosterNames[i].color = line.Blocked ? Fade(HintColor, 0.45f) : HintColor;
            PlaceLine(_rosterNames[i], line.Name.X, line.Name.Y, line.SteamName == null ? textWidth : ToolboxLayout.Inner, line.Name.Size);
            _rosterDetails[i].text = line.Detail.Text;
            _rosterDetails[i].color = line.Blocked ? WarnColor : Dim;
            PlaceLine(_rosterDetails[i], line.Detail.X, line.Detail.Y, textWidth, line.Detail.Size);
            if (line.SteamName is { } steam)
            {
                _rosterSteamNames[i].text = steam.Text;
                _rosterSteamNames[i].color = HintColor;
                PlaceLine(_rosterSteamNames[i], steam.X, steam.Y, textWidth, steam.Size);
            }

            var box = line.Button;
            _rosterButtons[i].Label.text = line.Blocked ? "Unblock" : "Block";
            Box(_rosterButtons[i].Rect, box.X, box.Y, box.Width, box.Height);
            _rosterButtons[i].Show(false, box.Width, box.Height, line.Blocked ? WarnColor : Green);
            y += PlayerRowHeight(line.SteamName != null);
        }
        return y;
    }

    /// <summary>Shows the planned lines in a pool of texts and hides the pool's rest.</summary>
    private static void ShowLines(TextMeshProUGUI[] pool, IReadOnlyList<PlanLine> lines, Color color)
    {
        for (var i = 0; i < pool.Length; i++)
        {
            var shown = i < lines.Count;
            SetActive(pool[i].gameObject, shown);
            if (shown)
            {
                var line = lines[i];
                pool[i].text = line.Text;
                pool[i].fontSize = line.Size;
                pool[i].color = line.Dim ? Dim : color;
                PlaceLine(pool[i], line.X, line.Y, InnerWidth, line.Size);
            }
        }
    }

    /// <summary>The player's own colours fill the second row.</summary>
    private void ShowCustomSwatches(IReadOnlyList<ShapeColor> colors)
    {
        if (ReferenceEquals(colors, _shownCustom))
        {
            return;
        }

        _shownCustom = colors;
        for (var i = 0; i < _customSwatches.Count; i++)
        {
            SetActive(_customSwatches[i], i < colors.Count);
            if (i < colors.Count)
            {
                _customChips[i].color = colors[i].ToColor32();
            }
        }
    }

    /// <summary>Rings the swatch being drawn with, counting the built-in ones then the custom ones, or none for -1.</summary>
    private void ShowSwatch(int index)
    {
        if (index == _shownSwatch)
        {
            return;
        }

        _shownSwatch = index;
        SetActive(_swatchRing.gameObject, index >= 0);
        if (index >= 0)
        {
            var presets = ShapeColor.Palette.Count;
            var cell = index < presets ? ToolboxLayout.Swatch(0, index) : ToolboxLayout.Swatch(1, index - presets);
            var inset = (cell.Width - SwatchRing) * 0.5f;
            DrawBox(_swatchRing, cell.X + inset, cell.Y + inset, SwatchRing, SwatchRing, RingColor);
        }
    }

    /// <summary>
    /// Puts the menu left of the map or inside its corner, for the map's rectangle on this screen, and works out how far
    /// down the column may reach.
    /// </summary>
    private void PlaceMenu(DynamicMap map)
    {
        var width = Screen.width;
        var height = Screen.height;
        var menuScale = ClampScale(_settings.MapToolMenuScale.Value);
        var root = _root!;
        if (_placedFor is { } last && last.Width == width && last.Height == height && last.Scale == menuScale &&
            !root.hasChanged && root.rect.size == _mapSize)
        {
            return;
        }

        root.hasChanged = false;
        _mapSize = root.rect.size;
        var mapRect = (RectTransform)map.transform;
        mapRect.GetWorldCorners(_corners);
        (Rect Map, int Width, int Height, float Scale) key = (Rect.MinMaxRect(_corners[0].x, _corners[0].y, _corners[2].x, _corners[2].y),
            width, height, menuScale);
        if (_placedFor == key)
        {
            return;
        }

        _placedFor = key;
        var outside = _outside!;
        if (outside.parent != mapRect.parent)
        {
            outside.SetParent(mapRect.parent, false);
        }

        outside.anchorMin = mapRect.anchorMin;
        outside.anchorMax = mapRect.anchorMax;
        outside.pivot = mapRect.pivot;
        outside.sizeDelta = mapRect.sizeDelta;
        outside.anchoredPosition = mapRect.anchoredPosition;
        outside.localRotation = mapRect.localRotation;
        outside.localScale = mapRect.localScale;

        var scale = mapRect.lossyScale.x;
        _mapBox = new PixelBox(key.Map.xMin, key.Height - key.Map.yMax, key.Map.width, key.Map.height);
        _pixelsPerDesign = scale;
        _hud = MenuLayout.GameHud(key.Width, key.Height, scale);
        _place = Place(_mapBox, _pixelsPerDesign, key.Scale, ToolboxLayout.Left);
        _available = (_place.Outside ? (key.Height - _mapBox.Y) : _mapBox.Height) / scale - _place.Y;
        _panel.SetParent(_place.Outside ? outside : _root, false);
        _panel.localScale = new Vector3(key.Scale, key.Scale, 1f);
        _panel.SetAsLastSibling();
        _authorLabel.Rect.SetAsLastSibling();
        _shownAuthor = null;
        Box(_panel, _place.X, _place.Y, 0f, 0f);
        ColorPanel!.Place(_place.Outside ? PanelMargin : _place.X, _place.Outside ? PanelMargin : _place.Y, key.Scale);
        _areas.Clear();
        _areas.Add(ColorPanel.Area);
        if (!_place.Outside)
        {
            _areas.Add(_bandFill.rectTransform);
            _areas.Add(_bodyFill.rectTransform);
        }

        if (_arrivalPanel != null)
        {
            var arrivals = ArrivalPlace(_mapBox, _pixelsPerDesign, key.Scale);
            _arrivalPanel.SetParent(arrivals.Outside ? outside : _root, false);
            _arrivalPanel.localScale = _panel.localScale;
            _arrivalPage = ArrivalRowsShown(arrivals.Outside, key.Scale);
            _arrivalsShownAt = float.NegativeInfinity;
            _arrivalPanel.anchoredPosition = P(arrivals.X, arrivals.Y);
            if (!arrivals.Outside)
            {
                _areas.Add(_arrivalPanel);
            }
        }

        _dirty = true;
    }

    private void EnsureBuilt(DynamicMap map, IReadOnlyList<MapTool> tools, IReadOnlyList<RailIcon> icons, IReadOnlyList<int> shown)
    {
        if (_root != null && _root.parent == map.transform && _outside != null)
        {
            if (_root.GetSiblingIndex() != _root.parent.childCount - 1)
            {
                _root.SetAsLastSibling();
            }

            if (_outside.parent != null && _outside.GetSiblingIndex() != _outside.parent.childCount - 1)
            {
                _outside.SetAsLastSibling();
            }

            return;
        }

        Reset();
        // Built outside the map and moved onto it below: TextMeshPro sets a text up only once its parents are active, and
        // while a mission loads the map isn't, which would leave that work to the first time each part shows.
        _root = Stretch(NewRect("BaanishMapTools", null));
        _outside = NewRect("BaanishMapToolsOutside", map.transform.parent);

        var catcher = Stretch(NewRect("PointerCatcher", _root));
        catcher.gameObject.AddComponent<Image>().color = Color.clear;
        catcher.GetComponent<CanvasRenderer>().cullTransparentMesh = true; // takes clicks, draws nothing over the map
        Catcher = catcher.gameObject.AddComponent<MapPointerCatcher>();

        _panel = NewRect("Menu", _root);
        _panelHover = _panel.gameObject.AddComponent<MenuHover>();
        _bodyFill = NewGraphic<Image>("BodyGround", _panel, raycast: true);
        _bodyFill.color = Ground;
        _bodyHover = _bodyFill.gameObject.AddComponent<MenuHover>();
        _mask = _bodyFill.gameObject.AddComponent<RectMask2D>();
        _mask.enabled = false;
        _content = NewRect("Content", _bodyFill.rectTransform);
        Box(_content, 0f, 0f, 0f, 0f);
        _thumb = NewGraphic<Image>("Scroll", _bodyFill.rectTransform, raycast: false);
        _thumb.color = Green;
        var band = NewRect("Band", _panel);
        Box(band, 0f, 0f, 0f, 0f);
        _bandHover = band.gameObject.AddComponent<MenuHover>();
        _bandFill = NewGraphic<PolygonGraphic>("BandGround", band, raycast: true);
        _bandFill.color = Ground;
        _rim = NewGraphic<StrokeGraphic>("Rim", _panel, raycast: false);
        _dividers = NewGraphic<StrokeGraphic>("Dividers", _panel, raycast: false);
        _measure = NewText(_panel, string.Empty, NameSize, FontStyles.Normal, TextAlignmentOptions.Left);
        _measure.color = Color.clear;

        _head = NewCell(_panel, "Tools", RailIcon.Tools, new PixelBox(HL, 0f, HR - HL, BandHeight), 18f, 19f, 3f, 3f, hasKey: false,
            () => Record(MenuCommand.Toggle, 0));
        var headLabel = NewText(_head.Rect, "TOOLS", LabelSize, FontStyles.Bold, TextAlignmentOptions.Center);
        headLabel.color = Green;
        PlaceLine(headLabel, 0f, 30f, HR - HL, LabelSize);
        _headLine = NewGraphic<Image>("OpenLine", _panel, raycast: false);
        _headLine.color = Green;
        Box(_headLine.rectTransform, HL + 6f, 44f, HR - HL - 12f, 2f);

        var bandParts = NewRect("Parts", band);
        Box(bandParts, 0f, 0f, 0f, 0f);
        _band = bandParts.gameObject;
        BuildBand(bandParts);

        var main = NewRect("Main", _content);
        Box(main, 0f, 0f, 0f, 0f);
        _main = main.gameObject;
        BuildMain(main, tools, icons, shown);

        var page = NewRect("Channels", _content);
        Box(page, 0f, 0f, 0f, 0f);
        Channels = new MapChannelsPage(page, _settings);
        ColorPanel = new MapColorPanel(_root);
        if (_settings.ArrivalPanel.Value)
        {
            BuildArrivals();
        }

        _root.SetParent(map.transform, false);
        _authorLabel = new MapText("AuthorLabel", _root, new Vector2(0f, 1f), TextAlignmentOptions.TopLeft);
        Box(_authorLabel.Rect, 0f, 0f, 0f, 0f);
        _authorAt = Vector2.zero;
        _authorLabel.Visible = false;
        _settle = 2;
    }

    private string PrivateLabel()
    {
        var name = GameManager.GetLocalPlayer<NuclearOption.Networking.Player>(out var local) && local != null &&
            UnitRegistry.cachedPlayerNames.TryGetValue(local.CSteamID, out var cached)
                ? cached.GetDisplayName(NuclearOption.Networking.PlayerNameContext.Other) : null;
        if (_notesOwner == name) return _notesLabel;
        _notesOwner = name;
        var shown = ChannelDirectory.PlayerName(name?.Replace("<<i></i>", "<"), string.Empty);
        return _notesLabel = shown.Length == 0 ? "Private notes" : "Private: " + shown;
    }

    private void BuildBand(RectTransform band)
    {
        var tool = NewRect("Tool", band);
        Box(tool, ToolboxLayout.Left + 5f, 8f, 32f, 32f);
        _bandIcon = NewGraphic<StrokeGraphic>("Icon", tool, raycast: false);
        _warnIcon = NewGraphic<StrokeGraphic>("WarnIcon", band, raycast: false);
        _drawToLabel = NewText(band, "DRAW TO", LabelSize, FontStyles.Normal, TextAlignmentOptions.Left);
        _drawToLabel.color = Dim;
        _posText = NewText(band, string.Empty, LabelSize, FontStyles.Normal, TextAlignmentOptions.Left);
        _shareText = NewText(band, string.Empty, LabelSize, FontStyles.Normal, TextAlignmentOptions.Left);
        _atcBadge = NewGraphic<Image>("Atc", band, raycast: false);
        _atcBadge.color = Fade(HudGreen, 0.9f);
        var atc = NewText(_atcBadge.rectTransform, "ATC", LabelSize, FontStyles.Normal, TextAlignmentOptions.Center);
        atc.color = Ink;
        Stretch(atc.rectTransform);
        _previous = NewStep(band, "Previous", MenuCommand.StepChannel, -1);
        Box(_previous.Rect, HL - 52f, 22f, 20f, 20f);
        _next = NewStep(band, "Next", MenuCommand.StepChannel, 1);
        Box(_next.Rect, HL - 30f, 22f, 20f, 20f);
        _nameLines = NewLines(band, 2);
        foreach (var line in _nameLines) line.richText = false;
    }

    private void BuildMain(RectTransform main, IReadOnlyList<MapTool> tools, IReadOnlyList<RailIcon> icons, IReadOnlyList<int> shown)
    {
        _rules = NewGraphic<StrokeGraphic>("Rules", main, raycast: false);
        foreach (var index in shown)
        {
            var cell = NewCell(main, tools[index].Name, icons[index], new PixelBox(0f, 0f, 120f, 31f), 15.5f, 19f, 0f, 0f, true,
                () => Record(MenuCommand.Tool, index));
            cell.Name = NewText(cell.Rect, ShortName(tools[index].Name), NameSize, FontStyles.Normal, TextAlignmentOptions.Left);
            _toolCells.Add(cell);
        }

        _palette = NewRect("Palette", main);
        _undo = NewAction(main, "Undo", RailIcon.Undo, hasKey: true, MenuCommand.Undo);
        _redo = NewAction(main, "Redo", RailIcon.Redo, hasKey: true, MenuCommand.Redo);
        _clear = NewAction(main, "Clear", RailIcon.Clear, hasKey: false, MenuCommand.Clear);

        for (var i = 0; i < ShapeColor.Palette.Count; i++)
        {
            var index = i;
            NewSwatch(_palette, "Swatch" + index, ToolboxLayout.Swatch(0, i), () => Record(MenuCommand.Swatch, index)).color = ShapeColor.Palette[i].ToColor32();
        }

        var plusCell = ToolboxLayout.Swatch(0, ShapeColor.Palette.Count);
        var plus = NewGraphic<PolygonGraphic>("Add", _palette, raycast: true);
        Box(plus.rectTransform, plusCell.X, plusCell.Y, plusCell.Width, plusCell.Height);
        var plusButton = plus.gameObject.AddComponent<Button>();
        plusButton.transition = Selectable.Transition.None;
        plusButton.navigation = new Navigation { mode = Navigation.Mode.None };
        plusButton.onClick.AddListener(() => Record(MenuCommand.CustomSwatch, _shownCustom?.Count ?? 0));
        var cross = NewGraphic<StrokeGraphic>("Cross", plus.rectTransform, raycast: false);
        var middle = plusCell.Width * 0.5f;
        cross.AddPoint(P(middle - 5f, middle));
        cross.AddPoint(P(middle + 5f, middle));
        cross.EndStroke(false, 0.75f, Green, 0f, Green, Feather);
        cross.AddPoint(P(middle, middle - 5f));
        cross.AddPoint(P(middle, middle + 5f));
        cross.EndStroke(false, 0.75f, Green, 0f, Green, Feather);
        cross.Apply();

        for (var i = 0; i < CustomColors.Max; i++)
        {
            var index = i;
            var chip = NewSwatch(_palette, "CustomSwatch" + index, ToolboxLayout.Swatch(1, i), () => Record(MenuCommand.CustomSwatch, index));
            var cell = chip.transform.parent.gameObject;
            cell.AddComponent<MenuRightClick>().Clicked = () => Record(MenuCommand.RemoveCustomSwatch, index);
            _customSwatches.Add(cell);
            _customChips.Add(chip);
        }

        _swatchRing = NewGraphic<StrokeGraphic>("SwatchRing", _palette, raycast: false);
        _counter = NewText(main, string.Empty, NameSize, FontStyles.Normal, TextAlignmentOptions.Right);
        _counter.color = Dim;
        _hintLines = NewLines(main, ToolboxLayout.MaxHintLines);
        for (var i = 0; i < MaxOptions; i++)
        {
            var index = i;
            _options.Add(NewButton(main, "Option" + index, string.Empty, () => Record(MenuCommand.Option, index)));
        }

        _sharingLabel = NewText(main, "SHARING", LabelSize, FontStyles.Normal, TextAlignmentOptions.Left);
        _sharingLabel.color = Dim;
        _sharingSwitch = NewButton(main, "Sharing", "Off", () => Record(MenuCommand.ToggleSharing, 0));
        _channelsButton = NewButton(main, "EditChannels", "Channels", () => Record(MenuCommand.EditChannels, 0));
        _statusLines = NewLines(main, 8);
        _players = NewButton(main, "Players", string.Empty, () =>
        {
            _playersOpen = !_playersOpen;
            _dirty = true;
        });
        _rosterPageText = NewText(main, string.Empty, LabelSize, FontStyles.Normal, TextAlignmentOptions.Center);
        _rosterPageText.color = Green;
        _rosterPrevious = NewStep(main, "PlayersPrevious", MenuCommand.StepPlayers, -1);
        _rosterNext = NewStep(main, "PlayersNext", MenuCommand.StepPlayers, 1);
        _rosterNames = new TextMeshProUGUI[PlayerRoster.PageSize];
        _rosterDetails = new TextMeshProUGUI[PlayerRoster.PageSize];
        _rosterSteamNames = new TextMeshProUGUI[PlayerRoster.PageSize];
        _rosterButtons = new OptionButton[PlayerRoster.PageSize];
        for (var i = 0; i < PlayerRoster.PageSize; i++)
        {
            var index = i;
            _rosterNames[i] = NewText(main, string.Empty, NameSize, FontStyles.Normal, TextAlignmentOptions.Left);
            _rosterDetails[i] = NewText(main, string.Empty, LabelSize, FontStyles.Normal, TextAlignmentOptions.Left);
            _rosterSteamNames[i] = NewText(main, string.Empty, LabelSize, FontStyles.Normal, TextAlignmentOptions.Left);
            foreach (var text in new[] { _rosterNames[i], _rosterDetails[i], _rosterSteamNames[i] })
            {
                text.richText = false; // a player's name shows as written
                text.overflowMode = TextOverflowModes.Ellipsis;
            }

            _rosterButtons[i] = NewButton(main, "Block", "Block", () => Record(MenuCommand.BlockPlayer, index));
            _rosterButtons[i].Label.fontSize = LabelSize;
        }

        _atcLabel = NewText(main, "ATC MODE", LabelSize, FontStyles.Normal, TextAlignmentOptions.Left);
        _atcLabel.color = Dim;
        _atcSwitch = NewButton(main, "AtcMode", "Off", () => Record(MenuCommand.ToggleAtc, 0));
    }

    private static string ShortName(string name) => name == "Bearing/range" ? "BRG/RNG" : name;

    internal static PolygonGraphic NewArrow(RectTransform parent, Color color)
    {
        var arrow = NewGraphic<PolygonGraphic>("Arrow", parent, raycast: false);
        arrow.color = color;
        arrow.SetPoints(P(0f, 0f), P(9f, 0f), P(4.5f, 6f));
        return arrow;
    }

    private Cell NewAction(Transform parent, string name, RailIcon icon, bool hasKey, MenuCommand command)
    {
        var box = new PixelBox(0f, 0f, 64f, 32f);
        return NewCell(parent, name, icon, box, box.Height * 0.5f, 22f, 3f, 2f, hasKey, () => Record(command, 0));
    }

    /// <summary>
    /// A cell: an invisible hit area the size of its box, a fill inset from it that the button fades, a line icon
    /// <paramref name="iconSize"/> design pixels across centred <paramref name="iconY"/> below the box's top, and its key
    /// in the top-left corner.
    /// </summary>
    private Cell NewCell(Transform parent, string name, RailIcon icon, PixelBox box, float iconY, float iconSize, float insetX, float insetY,
        bool hasKey, UnityEngine.Events.UnityAction onClick)
    {
        var hit = NewGraphic<PolygonGraphic>(name, parent, raycast: true);
        var rect = hit.rectTransform;
        Box(rect, box.X, box.Y, box.Width, box.Height);
        var fill = NewGraphic<Image>("Fill", rect, raycast: false);
        fill.color = HudGreen;
        Box(fill.rectTransform, insetX, insetY, box.Width - 2f * insetX, box.Height - 2f * insetY);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = fill;
        button.navigation = new Navigation { mode = Navigation.Mode.None }; // a selected button would take Enter and Space
        button.onClick.AddListener(onClick);
        var strokes = NewGraphic<StrokeGraphic>("Icon", rect, raycast: false);
        TextMeshProUGUI? keyText = null;
        if (hasKey)
        {
            keyText = NewText(rect, string.Empty, LabelSize, FontStyles.Normal, TextAlignmentOptions.Left);
            PlaceLine(keyText, 6f, 3f, box.Width - 6f, LabelSize);
        }

        return new Cell(rect, button, rect.gameObject.AddComponent<MenuHover>(), strokes, icon, P(box.Width * 0.5f, iconY), iconSize / 24f,
            keyText);
    }

    /// <summary>A colour's cell with its chip, which the caller colours.</summary>
    private static Image NewSwatch(Transform parent, string name, PixelBox box, UnityEngine.Events.UnityAction onClick)
    {
        var cell = NewGraphic<PolygonGraphic>(name, parent, raycast: true);
        Box(cell.rectTransform, box.X, box.Y, box.Width, box.Height);
        var button = cell.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(onClick);
        var chip = NewGraphic<Image>("Chip", cell.rectTransform, raycast: false);
        Box(chip.rectTransform, (box.Width - SwatchChip) * 0.5f, (box.Height - SwatchChip) * 0.5f, SwatchChip, SwatchChip);
        return chip;
    }

    /// <summary>A text button: outlined, or filled when it shows what is picked.</summary>
    private OptionButton NewButton(Transform parent, string name, string text, UnityEngine.Events.UnityAction onClick)
    {
        var rect = NewRect(name, parent);
        var fill = rect.gameObject.AddComponent<Image>();
        fill.color = HudGreen;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = fill;
        button.navigation = new Navigation { mode = Navigation.Mode.None }; // a selected button would take Enter and Space
        button.onClick.AddListener(onClick);
        var border = NewGraphic<StrokeGraphic>("Border", rect, raycast: false);
        var label = NewText(rect, text, NameSize, FontStyles.Normal, TextAlignmentOptions.Center);
        Stretch(label.rectTransform);
        return new OptionButton(rect, button, border, label);
    }

    /// <summary>A step button, of the band or the PLAYERS roster: a 20 pixel box with a triangle pointing the way it steps.</summary>
    private StepButton NewStep(Transform parent, string name, MenuCommand command, int steps)
    {
        var hit = NewGraphic<PolygonGraphic>(name, parent, raycast: true);
        var rect = hit.rectTransform;
        Box(rect, 0f, 0f, 20f, 20f);
        var button = rect.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => Record(command, steps));
        var fill = NewGraphic<Image>("Fill", rect, raycast: false);
        fill.color = Fade(HudGreen, 0.9f);
        Stretch(fill.rectTransform);
        var outline = NewGraphic<StrokeGraphic>("Outline", rect, raycast: false);
        DrawBox(outline, 0f, 0f, 20f, 20f, Rim);
        var triangle = NewGraphic<PolygonGraphic>("Triangle", rect, raycast: false);
        Box(triangle.rectTransform, 0f, 0f, 20f, 20f);
        var tip = 10f + 3.5f * steps;
        var back = 10f - 3.5f * steps;
        triangle.SetPoints(P(back, 5.5f), P(tip, 10f), P(back, 14.5f));
        return new StepButton(rect, rect.gameObject.AddComponent<MenuHover>(), fill, outline, triangle);
    }

    private TextMeshProUGUI[] NewLines(Transform parent, int count)
    {
        var lines = new TextMeshProUGUI[count];
        for (var i = 0; i < count; i++)
        {
            lines[i] = NewText(parent, string.Empty, NameSize, FontStyles.Normal, TextAlignmentOptions.Left);
        }

        return lines;
    }

    private TextMeshProUGUI NewText(Transform parent, string text, float size, FontStyles extra, TextAlignmentOptions alignment)
    {
        var label = NewRect("Text", parent).gameObject.AddComponent<TextMeshProUGUI>();
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        label.alignment = alignment;
        label.fontSize = size;
        label.fontStyle = extra;
        label.color = HintColor;
        label.text = text;
        _texts.Add((label, extra));
        return label;
    }

    private void Record(MenuCommand command, int index) => _command = (command, index);

    /// <summary>The swatch showing <paramref name="color"/>, counting the built-in ones then the custom ones, or -1.</summary>
    private static int IndexOf(ShapeColor color, IReadOnlyList<ShapeColor> customColors)
    {
        for (var i = 0; i < ShapeColor.Palette.Count; i++)
        {
            if (ShapeColor.Palette[i] == color)
            {
                return i;
            }
        }

        for (var i = 0; i < customColors.Count; i++)
        {
            if (customColors[i] == color)
            {
                return ShapeColor.Palette.Count + i;
            }
        }

        return -1;
    }

    /// <summary>Stores a value and says whether it differed from what was there.</summary>
    private static bool Set<T>(ref T field, T value)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        return true;
    }

    /// <summary>A design-pixel point, measured right and down from the parent's top-left corner, in canvas units.</summary>
    private static Vector2 P(float x, float y) => new(x, -y);

    /// <summary>Places a rect by its top-left corner and size, in design pixels.</summary>
    private static void Box(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = P(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    /// <summary>Places a line of text by its left edge and top; its box is 4 design pixels taller than its size.</summary>
    private static void PlaceLine(TextMeshProUGUI text, float x, float y, float width, float size) =>
        Box(text.rectTransform, x, y, width, size + 4f);

    /// <summary>A 1 pixel rectangle outline; the points are its centreline.</summary>
    private static void DrawBox(StrokeGraphic graphic, float x, float y, float width, float height, Color color)
    {
        graphic.Clear();
        graphic.AddPoint(P(x, y));
        graphic.AddPoint(P(x + width, y));
        graphic.AddPoint(P(x + width, y + height));
        graphic.AddPoint(P(x, y + height));
        graphic.EndStroke(true, 0.5f, color, 0f, color, Feather);
        graphic.Apply();
    }

    private static void EndLine(StrokeGraphic graphic, Color color) => graphic.EndStroke(false, 0.5f, color, 0f, color, Feather);

    private static T NewGraphic<T>(string name, Transform parent, bool raycast)
        where T : Graphic
    {
        var graphic = NewRect(name, parent).gameObject.AddComponent<T>();
        graphic.raycastTarget = raycast;
        return graphic;
    }

    private static RectTransform NewRect(string name, Transform? parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static RectTransform Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target.activeSelf != active)
        {
            target.SetActive(active);
        }
    }

    private static Color Rgb(int hex, float alpha) =>
        new(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, alpha);

    private static Color Fade(Color color, float alpha) => new(color.r, color.g, color.b, alpha);

    /// <summary>A button's tint over its fill, as opacities at rest, under the pointer and pressed.</summary>
    private static ColorBlock Look(float normal, float highlighted, float pressed) => new()
    {
        normalColor = new Color(1f, 1f, 1f, normal),
        highlightedColor = new Color(1f, 1f, 1f, highlighted),
        pressedColor = new Color(1f, 1f, 1f, pressed),
        selectedColor = new Color(1f, 1f, 1f, normal),
        disabledColor = Color.clear,
        colorMultiplier = 1f,
        fadeDuration = 0.05f,
    };

    /// <summary>A cell with a line icon: the Tools button, a tool, or an action.</summary>
    private sealed class Cell
    {
        private readonly Button _button;
        private readonly StrokeGraphic _icon;
        private readonly RailIcon _kind;
        private readonly Vector2 _iconCenter;
        private readonly float _iconScale;
        private readonly TextMeshProUGUI? _key;
        private int _look = -1;

        public Cell(RectTransform rect, Button button, MenuHover hover, StrokeGraphic icon, RailIcon kind, Vector2 iconCenter, float iconScale,
            TextMeshProUGUI? key)
        {
            Rect = rect;
            _button = button;
            Hover = hover;
            _icon = icon;
            _kind = kind;
            _iconCenter = iconCenter;
            _iconScale = iconScale;
            _key = key;
        }

        public RectTransform Rect { get; }

        public MenuHover Hover { get; }
        public TextMeshProUGUI? Name { get; set; }

        public void Place(PixelBox box)
        {
            Box(Rect, box.X, box.Y, box.Width, box.Height);
            Stretch(_button.targetGraphic.rectTransform);
            PlaceLine(Name!, 33f, 7f, box.Width - 46f, NameSize);
            _key!.alignment = TextAlignmentOptions.Right;
            PlaceLine(_key, box.Width - 19f, 8.5f, 14f, LabelSize);
        }

        /// <summary>Shows the key bound to the cell now, which the player can change while the game runs.</summary>
        public void SetKey(string key) => _key!.text = key;

        /// <summary>Draws the cell picked (ink on a solid fill), ready, or switched off and faint. Redraws only on a change.</summary>
        public void Show(bool picked, bool interactable)
        {
            var look = picked ? 0 : interactable ? 1 : 2;
            if (look == _look)
            {
                return;
            }

            _look = look;
            _button.interactable = interactable;
            _button.colors = picked ? PickedLook : CellLook;
            var opacity = interactable ? 1f : DisabledOpacity;
            var center = Name != null ? P(16f, 15.5f) : _iconCenter;
            RailIcons.Draw(_icon, _kind, center, _iconScale, Feather, picked ? Ink : Fade(Green, opacity));
            if (Name != null) MapTextStyle.Button(Name, picked, Green);
            if (_key != null)
            {
                MapTextStyle.Button(_key, picked, Fade(Green, DimOpacity * opacity));
            }
        }
    }

    /// <summary>A text button, drawn at the size its layout gave it.</summary>
    private sealed class OptionButton
    {
        private readonly Button _button;
        private readonly StrokeGraphic _border;

        public OptionButton(RectTransform rect, Button button, StrokeGraphic border, TextMeshProUGUI label)
        {
            Rect = rect;
            _button = button;
            _border = border;
            Label = label;
        }

        public RectTransform Rect { get; }

        public TextMeshProUGUI Label { get; }

        public void Place(PixelBox box, string text, bool picked)
        {
            Box(Rect, box.X, box.Y, box.Width, box.Height);
            Label.text = text;
            Show(picked, box.Width, box.Height, Green);
        }

        /// <summary>Like <see cref="Show(bool, float, float)"/>, with the label and border in <paramref name="accent"/> while not picked.</summary>
        public void Show(bool picked, float width, float height, Color accent)
        {
            _button.colors = picked ? PickedLook : CellLook;
            MapTextStyle.Button(Label, picked, accent);
            DrawBox(_border, 0f, 0f, width, height, Fade(picked ? Green : accent, picked ? 0.9f : 0.45f));
        }
    }

    /// <summary>A step button, which fills and turns its triangle to ink under the pointer.</summary>
    private sealed class StepButton
    {
        private readonly MenuHover _hover;
        private readonly Image _fill;
        private readonly StrokeGraphic _outline;
        private readonly PolygonGraphic _triangle;
        private int _look = -1;

        public StepButton(RectTransform rect, MenuHover hover, Image fill, StrokeGraphic outline, PolygonGraphic triangle)
        {
            Rect = rect;
            _hover = hover;
            _fill = fill;
            _outline = outline;
            _triangle = triangle;
        }

        public RectTransform Rect { get; }

        public void Show()
        {
            var look = _hover.Hovered ? 1 : 0;
            if (look == _look)
            {
                return;
            }

            _look = look;
            _fill.enabled = look == 1;
            _outline.enabled = look == 0;
            _triangle.color = look == 1 ? Ink : Green;
        }
    }
}
