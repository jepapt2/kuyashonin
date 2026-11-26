using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public sealed class RecitationPrototype : MonoBehaviour
{
    private static readonly Color Background = new(0.08f, 0.11f, 0.10f);
    private static readonly Color Paper = new(0.96f, 0.91f, 0.81f);
    private static readonly Color Accent = new(0.88f, 0.64f, 0.35f);

    private readonly RecitationRound round = new();
    private Font font;
    private bool japanese;
    private Text countdown;
    private Text status;
    private Text promptLabel;
    private Text instructionLabel;
    private Text transcriptLabel;
    private string transcript = "";
    private Text actionCaption;
    private Button action;
    private Button correct;
    private Button incorrect;

#if UNITY_ANDROID && !UNITY_EDITOR
    private AndroidVoskInput voice;
    private Button finish;
    private bool preparing;
    private bool voiceError;
    private double nextPartialUpdate;
    private string recognitionTiming = "";
#endif

    private static double Now => Time.unscaledTimeAsDouble;

    private void Awake()
    {
        font = Font.CreateDynamicFontFromOSFont(
            new[] { "Hiragino Sans", "Hiragino Kaku Gothic ProN", "Noto Sans CJK JP", "Noto Sans JP", "Yu Gothic" }, 32);
        japanese = font != null;
        foreach (char glyph in "空也上人順番どおりに答える制限時間正解不もう一度仮入力認識結果語ぶつだむなあみを送切れ始め違秒・マイクを準備中使えません権限確認して話判定す聞取った内容…表示された文字を読む次へ左順、つげ唱録音開始処理三百八ゔぁぃぅぇぉゃゅょっゎを声に出す")
            japanese &= font != null && font.HasCharacter(glyph);
        if (!japanese)
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var canvasObject = new GameObject("Recitation UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(540, 800);
        scaler.matchWidthOrHeight = 0.5f;

        var panel = new GameObject("Background", typeof(Image)).GetComponent<Image>();
        panel.color = Background;
        Place(panel.rectTransform, canvasObject.transform, Vector2.zero, Vector2.one);

        var card = new GameObject("Round", typeof(RectTransform)).GetComponent<RectTransform>();
        card.SetParent(panel.transform, false);
        card.sizeDelta = new Vector2(500, 640);
        var fit = card.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 500f / 640f;

        Label(card, Copy("空也上人", "KUYA SHONIN"), 48, 0.83f, 0.96f, Paper);
        instructionLabel = Label(card, "", 26, 0.72f, 0.82f, Paper);
        promptLabel = Label(card, "", 68, 0.57f, 0.72f, Accent);
        countdown = Label(card, "", 36, 0.44f, 0.57f, Paper);
        status = Label(card, "", 27, 0.36f, 0.44f, Paper);
        transcriptLabel = Label(card, "", 24, 0.27f, 0.36f, Accent);

        action = MakeButton(card, "Start or retry", "", 0.15f, 0.27f, 0.12f, 0.88f, Advance, out actionCaption);
        correct = MakeButton(card, "Simulate correct", Copy("仮入力・正しい文字", "Simulate correct"), 0.075f, 0.18f, 0.05f, 0.49f,
            () => SubmitTranscript(string.IsNullOrEmpty(round.Hint) ? round.Prompt : round.Hint), out _);
        incorrect = MakeButton(card, "Simulate incorrect", Copy("仮入力・違う文字", "Simulate incorrect"), 0.075f, 0.18f, 0.51f, 0.95f,
            () => SubmitTranscript(round.IsSequence ? ReverseSequence(round.Prompt) : round.Prompt == "か" ? "き" : "か"), out _);

#if UNITY_ANDROID && !UNITY_EDITOR
        voice = gameObject.AddComponent<AndroidVoskInput>();
        finish = MakeButton(card, "Finish recording", Copy("判定する", "Check answer"), 0.15f, 0.27f,
            0.12f, 0.88f, () => PollVoice(true), out _);
#endif

        if (EventSystem.current == null)
        {
            var events = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
        }

        Render();
    }

    private void Update()
    {
        round.Tick(Now);
#if UNITY_ANDROID && !UNITY_EDITOR
        if (round.State == RecitationRound.Phase.Listening)
            PollVoice(false);
        else
            voice.StopRecording();
#endif
        Render();
    }

    public void SubmitTranscript(string finalTranscript)
    {
        round.Submit(finalTranscript, Now);
        if (round.State is RecitationRound.Phase.Correct or RecitationRound.Phase.Incorrect)
            transcript = finalTranscript;
        Render();
    }

    private void Advance()
    {
        transcript = "";
#if UNITY_ANDROID && !UNITY_EDITOR
        recognitionTiming = "";
#endif
        if (round.State == RecitationRound.Phase.Ready)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            preparing = true;
            voiceError = false;
            StartCoroutine(voice.StartRecording(round.Grammar,
                () => { preparing = false; nextPartialUpdate = 0; round.Start(Now); },
                () => { preparing = false; voiceError = true; }));
#else
            round.Start(Now);
#endif
        }
        else
        {
            round.Next();
        }
        Render();
    }

    private void Render()
    {
        bool listening = round.State == RecitationRound.Phase.Listening;
        bool ready = round.State == RecitationRound.Phase.Ready;
        instructionLabel.text = round.IsSequence
            ? Copy("左から順に、つなげて唱える", "Say the sounds together, from left to right")
            : string.IsNullOrEmpty(round.Hint)
                ? Copy("表示された文字を読む", "Read the character aloud")
            : Copy($"「{round.Hint}」と声に出す", $"Say {RecitationRound.Romanize(round.Hint)}");
        promptLabel.text = Copy(round.Prompt, RecitationRound.Romanize(round.Prompt));
        countdown.text = ready || listening ? $"{round.Remaining(Now):0.0} s" : "";
        status.text = round.State switch
        {
            RecitationRound.Phase.Ready => Copy("制限時間 8 秒", "8 seconds to answer"),
            RecitationRound.Phase.Listening => Copy("仮入力で認識結果を送る", "Choose a simulated result below"),
            RecitationRound.Phase.Correct => Copy("正解", "Correct"),
            RecitationRound.Phase.Incorrect => Copy("不正解", "Incorrect"),
            _ => Copy("時間切れ", "Time is up")
        };
        string visibleTranscript = japanese ? transcript : RecitationRound.Romanize(transcript);

        transcriptLabel.text = string.IsNullOrWhiteSpace(visibleTranscript)
            ? ""
            : Copy("聞き取った内容  ", "Heard: ") + visibleTranscript.Trim();
        actionCaption.text = ready ? Copy("始める", "Start") : Copy("次へ", "Next");
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!listening && !ready)
            countdown.text = recognitionTiming;

        if (preparing)
            status.text = Copy("マイクを準備中", "Preparing microphone");
        else if (voiceError)
            status.text = Copy("マイクを使えません。権限を確認してください", "Microphone unavailable. Check permissions.");
        else if (listening)
            status.text = Copy("マイクに話してください", "Speak into the microphone");

        action.gameObject.SetActive(!listening && !preparing);
        finish.gameObject.SetActive(listening);
        correct.gameObject.SetActive(false);
        incorrect.gameObject.SetActive(false);
#else
        action.gameObject.SetActive(!listening);
        correct.gameObject.SetActive(listening);
        incorrect.gameObject.SetActive(listening);
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private void PollVoice(bool finalize)
    {
        try
        {
            string finalTranscript = voice.Poll(finalize);
            if (!string.IsNullOrWhiteSpace(finalTranscript))
            {
                recognitionTiming = Copy(
                    $"録音開始から {voice.ElapsedSeconds:F2} 秒 / Vosk処理 {voice.ProcessingSeconds:F3} 秒",
                    $"Since recording {voice.ElapsedSeconds:F2} s / Vosk {voice.ProcessingSeconds:F3} s");
                SubmitTranscript(finalTranscript);
                voice.StopRecording();
            }
            else if (Now >= nextPartialUpdate)
            {
                transcript = voice.PartialTranscript() ?? "";
                nextPartialUpdate = Now + 0.1;
            }
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception);
            voice.StopRecording();
            round.Reset();
            transcript = "";
            voiceError = true;
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && round.State == RecitationRound.Phase.Listening)
        {
            voice.StopRecording();
            round.Reset();
            transcript = "";
        }
    }
#endif

    private static string ReverseSequence(string prompt)
    {
        string[] sounds = prompt.Split(' ');
        System.Array.Reverse(sounds);
        return string.Join(" ", sounds);
    }

    private string Copy(string ja, string en) => japanese ? ja : en;

    private Text Label(Transform parent, string caption, int size, float bottom, float top, Color color)
    {
        var label = new GameObject("Label", typeof(Text)).GetComponent<Text>();
        label.font = font;
        label.text = caption;
        label.color = color;
        label.alignment = TextAnchor.MiddleCenter;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 8;
        label.resizeTextMaxSize = size;
        label.raycastTarget = false;
        Place(label.rectTransform, parent, new Vector2(0.04f, bottom), new Vector2(0.96f, top));
        return label;
    }

    private Button MakeButton(Transform parent, string name, string caption, float bottom, float top,
        float left, float right, UnityEngine.Events.UnityAction clicked, out Text label)
    {
        var button = new GameObject(name, typeof(Image), typeof(Button)).GetComponent<Button>();
        var image = button.GetComponent<Image>();
        image.color = Accent;
        button.targetGraphic = image;
        button.onClick.AddListener(clicked);
        Place((RectTransform)button.transform, parent, new Vector2(left, bottom), new Vector2(right, top));
        label = Label(button.transform, caption, 26, 0, 1, Background);
        return button;
    }

    private static void Place(RectTransform rect, Transform parent, Vector2 min, Vector2 max)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
