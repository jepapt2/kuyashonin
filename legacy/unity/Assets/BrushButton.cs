using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(BrushButtonSurface), typeof(Button))]
[AddComponentMenu("UI/Kuyashonin/Brush Button")]
public sealed class BrushButton : MonoBehaviour
{
    public enum Variant { Primary, Secondary }
    private static Font defaultFont;

    [SerializeField] private Variant variant;
    [SerializeField] private string caption = "始める";
    [SerializeField] private Font captionFont;
    [SerializeField, Range(12, 64)] private int fontSize = 24;
    [SerializeField] private Text captionLabel;

    public Button Control => GetComponent<Button>();
    public Button.ButtonClickedEvent OnClick => Control.onClick;
    public Text CaptionLabel => captionLabel;
    public bool Interactable { get => Control.interactable; set => Control.interactable = value; }
    public string Caption
    {
        get => captionLabel != null ? captionLabel.text : caption;
        set { caption = value; if (captionLabel != null) captionLabel.text = value; }
    }
    public Variant Style
    {
        get => variant;
        set { variant = value; ApplyAppearance(); }
    }

    private void Awake() => Initialize();
    private void OnEnable()
    {
        if (!Application.isPlaying) Initialize();
    }

    private Font ResolveFont()
    {
        if (captionFont != null) return captionFont;
        if (RecitationTypography.Display != null) return RecitationTypography.Display;
        if (defaultFont == null)
            defaultFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Hiragino Kaku Gothic ProN", "Noto Sans CJK JP", "Noto Sans JP", "Yu Gothic" }, 32);
        if (defaultFont == null) defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return defaultFont;
    }

    // Also used by the prefab builder and by screens constructed at runtime.
    public void Initialize(Font font = null, string text = null, Variant? style = null, UnityAction clicked = null)
    {
        if (font != null) captionFont = font;
        if (text != null) caption = text;
        if (style.HasValue) variant = style.Value;
        if (captionLabel == null)
        {
            var child = new GameObject("Caption", typeof(RectTransform), typeof(Text));
            child.transform.SetParent(transform, false);
            var rect = (RectTransform)child.transform;
            rect.anchorMin = new Vector2(.1f, .1f);
            rect.anchorMax = new Vector2(.9f, .9f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            captionLabel = child.GetComponent<Text>();
        }
        captionLabel.text = caption;
        if (clicked != null) OnClick.AddListener(clicked);
        ApplyAppearance();
    }

    private void OnValidate()
    {
        // Do not add objects during serialization; only refresh an already initialized prefab.
        if (captionLabel == null) return;
        captionLabel.text = caption;
        ApplyAppearance();
    }

    private void ApplyAppearance()
    {
        if (captionLabel == null) return;
        var surface = GetComponent<BrushButtonSurface>();
        surface.Configure(variant == Variant.Secondary);
        Control.targetGraphic = surface;
        captionLabel.font = ResolveFont();
        captionLabel.fontStyle = RecitationTypography.IsDisplay(captionLabel.font) ? FontStyle.Normal : FontStyle.Bold;
        captionLabel.fontSize = fontSize;
        captionLabel.resizeTextForBestFit = true;
        captionLabel.resizeTextMinSize = 12;
        captionLabel.resizeTextMaxSize = fontSize;
        captionLabel.alignment = TextAnchor.MiddleCenter;
        captionLabel.raycastTarget = false;
        captionLabel.color = variant == Variant.Secondary
            ? new Color(.17f, .18f, .17f) : new Color(1f, .98f, .94f);
    }
}
