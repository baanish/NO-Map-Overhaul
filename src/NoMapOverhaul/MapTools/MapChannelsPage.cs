using System.Collections.Generic;
using NoMapOverhaul.Drawing;
using NoMapOverhaul.Sharing;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NoMapOverhaul.MapTools;

/// <summary>
/// Subscriptions take effect immediately. The fields, colour picker and sharing toggle stay drafts until Apply.
/// </summary>
internal sealed class MapChannelsPage
{
    private const string Info = "Sharing sends emergencies to every paired teammate and runway picks to controllers, even without a channel.";
    private static readonly Color Green = Rgb(0x41FF52, 1f);
    private static readonly Color Hud = Rgb(0x2BE127, 0.9f);
    private static readonly Color Hint = Rgb(0xC8F5CD, 1f);
    private static readonly Color Warning = Rgb(0xFFB23E, 1f);
    private static readonly Color FieldGround = Rgb(0x03140A, 0.9f);
    private readonly RectTransform _root;
    private readonly ModSettings _settings;
    private MapToolHost _host = null!;
    private readonly TextMeshProUGUI _sideHeading;
    private readonly TextMeshProUGUI _sideHint;
    private readonly Image _privateChip;
    private readonly TextMeshProUGUI _privateName;
    private readonly TextMeshProUGUI _privateHint;
    private readonly List<ChannelLine> _lines = new();
    private readonly List<(RectTransform Root, TextMeshProUGUI Name, TextMeshProUGUI Detail, Subscription First, Subscription Second)> _slots = new();
    private IReadOnlyList<ChannelRow> _directory = System.Array.Empty<ChannelRow>();
    private IReadOnlyList<string>? _liveBroadcast;
    private IReadOnlyList<string>? _liveReceive;
    private bool _enabled;
    private bool _directoryDirty;
    private string _notes = string.Empty;
    private readonly List<TextMeshProUGUI> _texts = new();
    private readonly TextMeshProUGUI _status;
    private readonly TextMeshProUGUI _pilotInfo;
    private readonly TMP_InputField _name;
    private readonly PanelButton _sharing;
    private readonly TextMeshProUGUI _title;
    private readonly TextMeshProUGUI[] _headings = new TextMeshProUGUI[2];
    private readonly PanelButton[] _groups = new PanelButton[2];
    private readonly Image[] _rules = new Image[5];
    private readonly PanelButton _add;
    private readonly PanelButton _colour;
    private readonly Image _chip;
    private readonly PanelButton _applyButton;
    private readonly PanelButton _cancel;
    private bool _paletteOpen;
    private bool _dirty;
    private bool _focus;
    private readonly RectTransform _palette;
    private readonly RectTransform _selection;
    private readonly List<(TextMeshProUGUI Name, Image Chip, PanelButton Remove)> _rows = new();
    private readonly List<string> _broadcast = new();
    private readonly List<string> _receive = new();
    private List<string> Names => _receiving ? _receive : _broadcast;
    private bool _receiving;
    private ShapeColor _color;
    private TMP_Text? _fontSource;
    private string _error = string.Empty;
    private string _statusText = string.Empty;
    private bool _apply;

    public MapChannelsPage(RectTransform parent, ModSettings settings)
    {
        _settings = settings;
        _root = NewRect("ChannelsPage", parent);
        Box(_root, 0f, 0f, 0f, 0f);
        _title = NewText(_root, "CHANNELS", 13f, Green);
        _sideHeading = NewText(_root, "CHANNELS ON YOUR SIDE", 11f, Green);
        _sideHint = NewText(_root, string.Empty, 11f, Hint);
        _privateChip = NewRect("PrivateChip", _root).gameObject.AddComponent<Image>();
        _privateChip.raycastTarget = false;
        _privateName = NewText(_root, string.Empty, 13f, Hint);
        _privateHint = NewText(_root, string.Empty, 11f, Hint);
        _groups[0] = NewButton(_root, "AddBroadcast", "+ Add", false, () => EditGroup(false));
        _groups[1] = NewButton(_root, "AddReceive", "+ Add", false, () => EditGroup(true));
        for (var i = 0; i < _headings.Length; i++) _headings[i] = NewText(_root, string.Empty, 11f, Green);
        for (var i = 0; i < _rules.Length; i++)
        {
            _rules[i] = NewRect("Rule", _root).gameObject.AddComponent<Image>();
            _rules[i].color = Rgb(0x2BE127, 0.32f);
            _rules[i].raycastTarget = false;
        }

        _name = NewInput(_root, "ChannelName", "Channel name");
        _add = NewButton(_root, "AddChannel", "Add", false, AddChannel);
        _colour = NewButton(_root, "Colour", string.Empty, false, () =>
        {
            _paletteOpen = !_paletteOpen;
            _dirty = true;
        });
        _chip = NewRect("Chip", _colour.Rect).gameObject.AddComponent<Image>();
        _chip.raycastTarget = false;
        Box(_chip.rectTransform, 7f, 7f, 13f, 13f);
        Box(MapToolMenu.NewArrow(_colour.Rect, Green).rectTransform, 26f, 11f, 9f, 6f);
        _palette = NewRect("Palette", _root);
        _selection = NewPlate("Selection", _palette);
        _selection.GetComponent<FeatheredRect>().SetEdges(1f, Color.white, 1f);
        for (var i = 0; i < ShapeColor.Palette.Count; i++)
        {
            var index = i;
            var chip = NewRect("ChannelColor" + i, _palette).gameObject.AddComponent<Image>();
            Box(chip.rectTransform, 7f + i * 32f, 3f, 18f, 18f);
            chip.color = ShapeColor.Palette[i].ToColor32();
            var button = chip.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => Pick(index));
        }
        for (var i = 0; i < 2 * DrawingChannels.MaxChannels; i++)
        {
            var row = i % DrawingChannels.MaxChannels;
            var group = i < DrawingChannels.MaxChannels ? _broadcast : _receive;
            var chip = NewRect("ChannelChip", _root).gameObject.AddComponent<Image>();
            chip.raycastTarget = false;
            var name = NewText(_root, string.Empty, 13f, Hint);
            name.overflowMode = TextOverflowModes.Overflow;
            var remove = NewButton(_root, "RemoveChannel" + i, "Remove", false, () =>
            {
                group.RemoveAt(row);
                _error = string.Empty;
                _dirty = true;
            });
            _rows.Add((name, chip, remove));
        }

        _sharing = NewButton(_root, "Sharing", "Sharing: Off", false, () =>
        {
            DraftEnabled = !DraftEnabled;
            ShowSharing();
        });
        _status = NewText(_root, string.Empty, 11f, Hint);
        _pilotInfo = NewText(_root, Info, 11f, Hint);
        _applyButton = NewButton(_root, "Apply", "Apply", true, () =>
        {
            if (_name.text.Trim().Length > 0) ShowError("Click Add or clear the name before applying.");
            else _apply = true;
        });
        _cancel = NewButton(_root, "Cancel", "Cancel", false, Close);

        SetActive(_root.gameObject, false);
    }

    /// <summary>Whether the editor is showing its fields.</summary>
    public bool Open { get; private set; }

    public string DraftBroadcast => string.Join(",", _broadcast);
    public string DraftReceive => string.Join(",", _receive);
    public string DraftColors { get; private set; } = string.Empty;

    /// <summary>Whether the sharing toggle is on in the draft.</summary>
    public bool DraftEnabled { get; private set; }

    /// <summary>True once after Apply was clicked, then false, so the host can configure the drafts.</summary>
    public bool TakeApply()
    {
        var apply = _apply;
        _apply = false;
        return apply;
    }

    public void OpenDraft(MapToolHost host, ShapeColor color)
    {
        _host = host;
        _broadcast.Clear();
        _broadcast.AddRange(host.Channels.Names);
        _receive.Clear();
        _receive.AddRange(host.ReceiveChannels.Names);
        DraftColors = _settings.MapToolChannelColors.Value;
        DraftEnabled = _settings.MapSharingEnabled.Value;
        ShowSharing();
        _color = color;
        _chip.color = color.ToColor32();
        SetActive(_selection.gameObject, false);
        for (var i = 0; i < ShapeColor.Palette.Count; i++)
        {
            if (ShapeColor.Palette[i] == color) Pick(i);
        }
        _name.SetTextWithoutNotify(string.Empty);
        EditGroup(false);
        Open = true;
        SetActive(_root.gameObject, true);
    }

    private void Pick(int index)
    {
        _color = ShapeColor.Palette[index];
        _chip.color = _color.ToColor32();
        _paletteOpen = false;
        _dirty = _focus = true;
        Box(_selection, 4f + index * 32f, 0f, 24f, 24f);
        SetActive(_selection.gameObject, true);
    }

    private void AddChannel()
    {
        var name = _name.text.Trim(' ').ToLowerInvariant();
        if (!DrawingChannels.IsCanonicalName(name)) ShowError("Use 1 to 32 letters, digits, spaces, dots, underscores or hyphens.");
        else if (Names.Contains(name)) ShowError("Already in this list.");
        else if (Names.Count == DrawingChannels.MaxChannels) ShowError("List at most 10 channels.");
        else
        {
            Names.Add(name);
            if (!_receiving) DraftColors = ChannelColors.With(DraftColors, name, _color, _broadcast);
            _name.SetTextWithoutNotify(string.Empty);
            _error = string.Empty;
            EditGroup(_receiving);
        }
    }

    private void EditGroup(bool receiving)
    {
        _receiving = receiving;
        _error = string.Empty;
        _paletteOpen = false;
        _dirty = _focus = true;
    }

    /// <summary>Hides the page and drops the pending apply and any error.</summary>
    public void Close()
    {
        _name.DeactivateInputField();
        _error = string.Empty;
        _apply = false;
        Open = false;
        _directory = System.Array.Empty<ChannelRow>();
        _lines.Clear();
        SetActive(_root.gameObject, false);
    }

    /// <summary>Shows an error in place of the status line until the list changes.</summary>
    public void ShowError(string error)
    {
        _error = error;
        _dirty = true;
    }

    public bool Render(string status, TMP_Text? hudStyle, string notes)
    {
        if (hudStyle != null && !ReferenceEquals(hudStyle, _fontSource))
        {
            _fontSource = hudStyle;
            foreach (var text in _texts)
            {
                MapTextStyle.Apply(text, hudStyle, filled: text.color == MapTextStyle.Ink);
            }

            _name.fontAsset = hudStyle.font;
            _dirty = true;
        }

        var directory = _host.AvailableChannels;
        var enabled = _settings.MapSharingEnabled.Value;
        _directoryDirty |= _dirty || _enabled != enabled ||
            !ReferenceEquals(_directory, directory) || !ReferenceEquals(_liveBroadcast, _host.Channels.Names) ||
            !ReferenceEquals(_liveReceive, _host.ReceiveChannels.Names);
        var changed = _directoryDirty || _statusText != status || _notes != notes;
        _directory = directory;
        _liveBroadcast = _host.Channels.Names;
        _liveReceive = _host.ReceiveChannels.Names;
        _enabled = enabled;
        _notes = notes;
        _statusText = status;
        _dirty = false;
        return changed;
    }

    public float Layout(MeasureText measure)
    {
        const float inner = ToolboxLayout.Inner;
        const float right = ToolboxLayout.Width - 9f;
        var half = (inner - 6f) / 2f;
        Box(_title.rectTransform, 9f, 12f, 90f, 27f);
        Box(_sharing.Rect, right - 103f, 12f, 103f, 27f);
        SetActive(_colour.Rect.gameObject, !_receiving);
        SetActive(_palette.gameObject, _paletteOpen);
        var y = LayoutDirectory(measure);
        for (var i = 0; i < 2; i++)
        {
            var receive = i == 1;
            var names = receive ? _receive : _broadcast;
            var selected = receive == _receiving;
            var group = _groups[i];
            var plan = ToolboxLayout.Group(names, y, receive, selected, _paletteOpen, measure);
            Box(_rules[i].rectTransform, 9f, y - 11f, inner, 1f);
            _headings[i].text = plan.Heading;
            Box(_headings[i].rectTransform, 9f, y, inner - 68f, 23f);
            SetActive(group.Rect.gameObject, !selected);
            Box(group.Rect, right - 65f, y, 65f, 23f);
            if (selected)
            {
                const float addWidth = 53f;
                Box(_name.GetComponent<RectTransform>(), 9f, plan.FieldY, inner - addWidth - (receive ? 6f : 54f), 27f);
                Box(_add.Rect, right - addWidth, plan.FieldY, addWidth, 27f);
                Box(_colour.Rect, right - addWidth - 48f, plan.FieldY, 42f, 27f);
                Box(_palette, (ToolboxLayout.Width - 192f) / 2f, plan.FieldY + 33f, 192f, 24f);
                if (_focus) _name.ActivateInputField();
            }

            for (var j = 0; j < DrawingChannels.MaxChannels; j++)
            {
                var row = _rows[i * DrawingChannels.MaxChannels + j];
                var visible = j < names.Count;
                SetActive(row.Name.gameObject, visible);
                SetActive(row.Chip.gameObject, visible && !receive);
                SetActive(row.Remove.Rect.gameObject, visible);
                if (!visible) continue;
                var (name, box) = plan.Rows[j];
                row.Name.text = name;
                Box(row.Name.rectTransform, 27f, box.Y, inner - 90f, box.Height);
                Box(row.Remove.Rect, box.X, box.Y, box.Width, box.Height);
                if (receive) continue;
                Box(row.Chip.rectTransform, 9f, box.Y + 6f, 10f, 10f);
                row.Chip.color = ChannelColors.TryFind(DraftColors, names[j], out var colour) ? colour.ToColor32() : _color.ToColor32();
            }

            y = plan.Bottom + 11f;
        }

        _focus = false;
        Box(_rules[2].rectTransform, 9f, y - 11f, inner, 1f);
        y = Paragraph(_pilotInfo, Info, y, inner, measure);
        _status.color = _error.Length > 0 ? Warning : Hint;
        y = Paragraph(_status, _error.Length > 0 ? _error : _statusText, y, inner, measure);
        Box(_applyButton.Rect, 9f, y, half, 27f);
        Box(_cancel.Rect, 15f + half, y, half, 27f);
        return y + 38f;
    }

    private float LayoutDirectory(MeasureText measure)
    {
        const float inner = ToolboxLayout.Inner;
        Box(_rules[3].rectTransform, 9f, 50f, inner, 1f);
        Box(_sideHeading.rectTransform, 9f, 58f, inner, 17f);
        var hint = !_enabled ? "Turn on sharing and click Apply."
            : _directory.Count == 0 ? "No teammate broadcasts yet."
            : "Receive, Broadcast and Leave save now. Broadcast also receives.";
        var y = Paragraph(_sideHint, hint, 76f, inner, measure);
        if (_directoryDirty)
        {
            _lines.Clear();
            foreach (var row in _directory)
            {
                var line = ToolboxLayout.Listing(row, y, _host.Channels.Names, _host.ReceiveChannels.Names, _broadcast, _receive, measure);
                _lines.Add(line);
                y = line.Bottom;
            }
            _directoryDirty = false;
        }
        else if (_lines.Count != 0) y = _lines[_lines.Count - 1].Bottom;

        Box(_rules[4].rectTransform, 9f, y, inner, 1f);
        Box(_privateChip.rectTransform, 9f, y + 13f, 10f, 10f);
        _privateChip.color = _settings.MapPrivateNotesColor.Value;
        _privateName.text = _notes;
        Box(_privateName.rectTransform, 27f, y + 7f, inner - 18f, 22f);
        var slot = _host.Channels.PrivateSlotAvailable ? "Slot 10. Stays on this PC."
            : "Stays on this PC. No slot until you free a Broadcast slot.";
        return Paragraph(_privateHint, slot, y + 29f, inner, measure) + 10f;
    }

    public void ShowDirectory(float top, float height)
    {
        var used = 0;
        foreach (var line in _lines)
        {
            if (line.Label.Y >= top + height) break;
            if (line.Bottom <= top) continue;
            if (used == _slots.Count)
            {
                var root = NewRect("Subscription" + used, _root);
                Box(root, 0f, 0f, 0f, 0f);
                var name = NewText(root, string.Empty, 13f, Hint);
                name.overflowMode = TextOverflowModes.Overflow;
                _slots.Add((root, name, NewText(root, string.Empty, 11f, Hint), NewAction(root), NewAction(root)));
            }
            var slot = _slots[used++];
            SetActive(slot.Root.gameObject, true);
            slot.Name.text = line.Name;
            slot.Detail.text = line.Detail;
            Box(slot.Name.rectTransform, line.Label.X, line.Label.Y, line.Label.Width, line.Label.Height);
            Box(slot.Detail.rectTransform, 9f, line.Label.Bottom, ToolboxLayout.Inner, 16f);
            slot.First.Bind(line.Row, line.First);
            slot.Second.Bind(line.Row, line.Second);
        }
        for (var i = used; i < _slots.Count; i++) SetActive(_slots[i].Root.gameObject, false);
    }

    private Subscription NewAction(Transform parent)
    {
        Subscription action = null!;
        var button = NewButton(parent, "SubscriptionAction", string.Empty, false, () =>
        {
            if (action.Pressed != action.Row || action.PressedAction != action.Action ||
                !_host.ChangeSubscription(action.Row, action.Action, _broadcast, _receive)) return;
            if (action.Action == ChannelAction.Broadcast && ChannelColors.TryFind(_settings.MapToolChannelColors.Value, action.Row.Channel, out var color))
                DraftColors = ChannelColors.With(DraftColors, action.Row.Channel, color, _broadcast);
            _dirty = true;
        });
        action = button.Rect.gameObject.AddComponent<Subscription>();
        action.Label = button.Label;
        return action;
    }

    private sealed class Subscription : MonoBehaviour, IPointerDownHandler
    {
        public TextMeshProUGUI Label = null!;
        public ChannelRow Row = null!;
        public ChannelRow? Pressed;
        public ChannelAction Action, PressedAction;

        public void OnPointerDown(PointerEventData eventData) => (Pressed, PressedAction) = (Row, Action);

        public void Bind(ChannelRow row, (ChannelAction Action, ChannelAvailability State, PixelBox Box) choice)
        {
            Row = row;
            Action = choice.Action;
            name = Action.ToString();
            var ready = choice.State == ChannelAvailability.Ready;
            GetComponent<Button>().interactable = ready;
            Label.text = choice.State switch
            {
                ChannelAvailability.Full => "Full",
                ChannelAvailability.Edited => "Edited",
                _ => name,
            };
            Label.color = ready ? Green : Hint;
            GetComponent<FeatheredRect>().SetEdges(1f, ready ? Green : Color.clear, 1f);
            var box = choice.Box;
            Box((RectTransform)transform, box.X, box.Y, box.Width, box.Height);
        }
    }

    private static float Paragraph(TextMeshProUGUI label, string text, float y, float width, MeasureText measure)
    {
        var lines = MenuPlan.Wrap(text, 11f, width, 10, measure);
        label.text = string.Join("\n", lines);
        var height = lines.Count * 15f + 4f;
        Box(label.rectTransform, 9f, y, width, height);
        return y + height + 12f;
    }
    private void ShowSharing()
    {
        _sharing.Label.text = DraftEnabled ? "Sharing: On" : "Sharing: Off";
        _sharing.Show(DraftEnabled);
    }

    private TMP_InputField NewInput(Transform parent, string name, string placeholder)
    {
        var rect = NewRect(name, parent);
        var plate = rect.gameObject.AddComponent<FeatheredRect>();
        plate.color = FieldGround;
        plate.SetEdges(1f, Green, 1f);
        var input = rect.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = plate;
        input.transition = Selectable.Transition.None;
        input.navigation = new Navigation { mode = Navigation.Mode.None };
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.characterLimit = DrawingChannels.MaxNameLength;
        input.onValidateInput = (_, _, character) => character >= 'A' && character <= 'Z'
            ? (char)(character + ('a' - 'A')) : character;
        input.richText = false;
        input.customCaretColor = true;
        input.caretColor = Green;
        input.selectionColor = Rgb(0x2BE127, 0.35f);
        var viewport = NewRect("Viewport", rect);
        Stretch(viewport);
        viewport.offsetMin = new Vector2(6f, 4f);
        viewport.offsetMax = new Vector2(-6f, -4f);
        viewport.gameObject.AddComponent<RectMask2D>();
        var text = NewText(viewport, string.Empty, 13f, Hint);
        Stretch(text.rectTransform);
        text.overflowMode = TextOverflowModes.Overflow;
        var hint = NewText(viewport, placeholder, 13f, Hint);
        Stretch(hint.rectTransform);
        input.textViewport = viewport;
        input.textComponent = text;
        input.placeholder = hint;
        return input;
    }

    private PanelButton NewButton(Transform parent, string name, string text, bool filled,
        UnityEngine.Events.UnityAction onClick)
    {
        var rect = NewPlate(name, parent);
        var fill = NewRect("Fill", rect).gameObject.AddComponent<Image>();
        Stretch(fill.rectTransform);
        fill.raycastTarget = false;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = fill;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(onClick);
        var label = NewText(rect, text, 13f, Green);
        Stretch(label.rectTransform);
        label.margin = new Vector4(5f, 0f, 5f, 0f);
        label.alignment = TextAlignmentOptions.Center;
        var control = new PanelButton(rect, button, label, fill);
        control.Show(filled);
        return control;
    }

    private TextMeshProUGUI NewText(Transform parent, string text, float size, Color color)
    {
        var label = NewRect("Text", parent).gameObject.AddComponent<TextMeshProUGUI>();
        label.raycastTarget = false;
        label.richText = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.fontSize = size;
        label.color = color;
        label.text = text;
        _texts.Add(label);
        if (_fontSource != null) MapTextStyle.Apply(label, _fontSource);
        return label;
    }

    private static RectTransform NewPlate(string name, Transform parent)
    {
        var rect = NewRect(name, parent);
        var plate = rect.gameObject.AddComponent<FeatheredRect>();
        plate.color = Color.clear;
        plate.SetEdges(0f, Color.clear, 1f);
        return rect;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Box(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target.activeSelf != active) target.SetActive(active);
    }

    private static Color Rgb(int hex, float alpha) =>
        new(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, alpha);

    /// <summary>
    /// A page button in one of two looks: filled with the HUD green and dark text, or outlined in green with a green
    /// label. A filled button brightens on hover and press; an outlined one gains a faint green fill on hover.
    /// </summary>
    private sealed class PanelButton
    {
        public PanelButton(RectTransform rect, Button button, TextMeshProUGUI label, Image fill)
        {
            Rect = rect;
            Button = button;
            Label = label;
            Fill = fill;
        }

        public RectTransform Rect { get; }
        public TextMeshProUGUI Label { get; }
        private Button Button { get; }
        private Image Fill { get; }

        public void Show(bool filled)
        {
            Fill.color = filled ? Hud : Rgb(0x41FF52, 0.12f);
            Button.colors = new ColorBlock
            {
                normalColor = filled ? new Color(0.85f, 0.85f, 0.85f, 1f) : new Color(1f, 1f, 1f, 0f),
                highlightedColor = Color.white,
                pressedColor = Color.white,
                selectedColor = filled ? new Color(0.85f, 0.85f, 0.85f, 1f) : Color.clear,
                disabledColor = Color.clear,
                colorMultiplier = 1f,
                fadeDuration = 0.05f,
            };
            Rect.GetComponent<FeatheredRect>().SetEdges(1f, filled ? Color.clear : Green, 1f);
            MapTextStyle.Button(Label, filled, Green);
        }
    }
}
