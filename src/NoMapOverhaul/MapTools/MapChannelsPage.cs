using System.Collections.Generic;
using NoMapOverhaul.Drawing;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NoMapOverhaul.MapTools;

/// <summary>
/// The channel editor page of the map tools menu: broadcast and receive lists, the sharing toggle, and Apply or Cancel.
/// Callbacks edit drafts or flag an apply; the host owns configuration and drawing state.
/// </summary>
internal sealed class MapChannelsPage
{
    private const float PageWidth = 208f;
    private const float PageHeight = MenuPlan.ChannelsBottom - MenuPlan.BandHeight;
    private const float Pad = 8f;
    private static readonly Color Green = Rgb(0x41FF52, 1f);
    private static readonly Color Dim = Rgb(0x41FF52, 0.75f);
    private static readonly Color Hud = Rgb(0x2BE127, 0.9f);
    private static readonly Color Ink = Rgb(0x03140A, 1f);
    private static readonly Color Hint = Rgb(0xC8F5CD, 1f);
    private static readonly Color Warning = Rgb(0xFFB23E, 1f);
    private static readonly Color FieldGround = Rgb(0x03140A, 0.9f);
    private readonly RectTransform _root;
    private readonly List<TextMeshProUGUI> _texts = new();
    private readonly TextMeshProUGUI _status;
    private readonly TMP_InputField _broadcast;
    private readonly TMP_InputField _receive;
    private readonly PanelButton _sharing;
    private TMP_Text? _fontSource;
    private DrawingChannels? _configuredBroadcast;
    private IReadOnlyList<string>? _receiveNames;
    private string _configuredReceive = string.Empty;
    private bool _configuredEnabled;
    private string _error = string.Empty;
    private string _shownStatus = string.Empty;
    private Color _shownStatusColor;
    private bool _apply;
    private bool _inkDirty = true;

    public MapChannelsPage(RectTransform parent)
    {
        _root = NewRect("ChannelsPage", parent);
        _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0f, 1f);
        _root.anchoredPosition = Vector2.zero;
        _root.sizeDelta = new Vector2(PageWidth, PageHeight);

        var title = NewText(_root, "CHANNELS", 13f, Green);
        Box(title.rectTransform, 8f, 8f, 192f, 17f);

        var broadcastLabel = NewText(_root, "BROADCAST", 10f, Dim);
        Box(broadcastLabel.rectTransform, 8f, 32f, 192f, 14f);
        _broadcast = NewInput(_root, "Broadcast", "e.g. flight, squadron");
        Box(_broadcast.GetComponent<RectTransform>(), 8f, 46f, 192f, 28f);

        var receiveLabel = NewText(_root, "RECEIVE ONLY", 10f, Dim);
        Box(receiveLabel.rectTransform, 8f, 82f, 192f, 14f);
        _receive = NewInput(_root, "ReceiveOnly", "e.g. flight, squadron");
        Box(_receive.GetComponent<RectTransform>(), 8f, 96f, 192f, 28f);

        var instructions = NewText(_root,
            "Comma-separated, max 10. Letters, digits, spaces, dots, underscores and hyphens, up to 32 characters each.",
            11f, Dim);
        instructions.textWrappingMode = TextWrappingModes.Normal;
        instructions.alignment = TextAlignmentOptions.TopLeft;
        Box(instructions.rectTransform, 8f, 132f, 192f, 70f);

        _sharing = NewButton(_root, "Sharing", "Sharing: Off", false, () =>
        {
            DraftEnabled = !DraftEnabled;
            ShowSharing();
        });
        Box(_sharing.Rect, 8f, 208f, 140f, 28f);

        _status = NewText(_root, string.Empty, 11f, Hint);
        _status.textWrappingMode = TextWrappingModes.Normal;
        _status.alignment = TextAlignmentOptions.TopLeft;
        Box(_status.rectTransform, 8f, 244f, 192f, 42f);

        var pilotInfo = NewText(_root,
            "With sharing on, emergencies go to every paired teammate and runway picks to teammates in ATC mode, even with no channels.",
            11f, Hint);
        pilotInfo.textWrappingMode = TextWrappingModes.Normal;
        pilotInfo.alignment = TextAlignmentOptions.TopLeft;
        Box(pilotInfo.rectTransform, 8f, 300f, 192f, 78f);

        var apply = NewButton(_root, "Apply", "Apply", true, () => _apply = true);
        Box(apply.Rect, 8f, 384f, 92f, 28f);
        var cancel = NewButton(_root, "Cancel", "Cancel", false, Close);
        Box(cancel.Rect, 108f, 384f, 92f, 28f);

        SetActive(_root.gameObject, false);
    }

    /// <summary>Whether the editor is showing its fields.</summary>
    public bool Open { get; private set; }

    /// <summary>The broadcast field's text as the player typed it.</summary>
    public string DraftBroadcast => _broadcast.text;

    /// <summary>The receive field's text as the player typed it.</summary>
    public string DraftReceive => _receive.text;

    /// <summary>Whether the sharing toggle is on in the draft.</summary>
    public bool DraftEnabled { get; private set; }

    /// <summary>True once after Apply was clicked, then false, so the host can configure the drafts.</summary>
    public bool TakeApply()
    {
        var apply = _apply;
        _apply = false;
        return apply;
    }

    /// <summary>Fills the fields from the configured values, shows the page and focuses the broadcast field.</summary>
    public void OpenDraft()
    {
        if (_configuredBroadcast == null) return;
        _broadcast.SetTextWithoutNotify(string.Join(", ", _configuredBroadcast.Names));
        _receive.SetTextWithoutNotify(_configuredReceive);
        DraftEnabled = _configuredEnabled;
        ShowSharing();
        _error = string.Empty;
        ShowStatus(string.Empty, Hint);
        Open = true;
        SetActive(_root.gameObject, true);
        _broadcast.ActivateInputField();
    }

    /// <summary>Hides the page and drops the pending apply and any error.</summary>
    public void Close()
    {
        _broadcast.DeactivateInputField();
        _receive.DeactivateInputField();
        _error = string.Empty;
        _apply = false;
        Open = false;
        SetActive(_root.gameObject, false);
    }

    /// <summary>Shows an error in place of the status line until the page is reopened.</summary>
    public void ShowError(string error)
    {
        _error = error;
        ShowStatus(error, Warning);
    }

    /// <summary>
    /// Remembers the configured channels for the next draft and shows the host's status line. Writes text and font only
    /// when they differ from what is already shown.
    /// </summary>
    public void Render(DrawingChannels broadcast, DrawingChannels receive, bool enabled, string status, TMP_Text? hudStyle)
    {
        _configuredBroadcast = broadcast;
        if (!ReferenceEquals(_receiveNames, receive.Names))
        {
            _receiveNames = receive.Names;
            _configuredReceive = string.Join(", ", receive.Names);
        }

        _configuredEnabled = enabled;
        if (hudStyle != null && !ReferenceEquals(hudStyle, _fontSource))
        {
            _fontSource = hudStyle;
            foreach (var text in _texts)
            {
                text.font = hudStyle.font;
                text.fontSharedMaterial = hudStyle.fontSharedMaterial;
                text.fontStyle = hudStyle.fontStyle;
            }

            _broadcast.fontAsset = hudStyle.font;
            _receive.fontAsset = hudStyle.font;
            _inkDirty = true;
        }

        if (_error.Length > 0) ShowStatus(_error, Warning);
        else ShowStatus(status, Hint);
        if (Open && _inkDirty && _fontSource != null)
        {
            _inkDirty = false;
            foreach (var text in _texts)
            {
                InkText.Sync(text, Ink, _fontSource);
            }
        }
    }

    private void ShowStatus(string text, Color color)
    {
        if (_shownStatus != text)
        {
            _shownStatus = text;
            _status.text = text;
        }

        if (_shownStatusColor != color)
        {
            _shownStatusColor = color;
            _status.color = color;
        }
    }

    private void ShowSharing()
    {
        _sharing.Label.text = DraftEnabled ? "Sharing: On" : "Sharing: Off";
        _sharing.Show(DraftEnabled);
        _inkDirty = true;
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
        input.characterLimit = DrawingChannels.MaxConfigurationLength;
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
        var label = NewText(rect, text, 13f, filled ? Ink : Green);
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
            Label.color = filled ? Ink : Green;
        }
    }
}
