using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public sealed class RecitationPrototype : MonoBehaviour
{
    private static readonly Color Background = new(0.08f, 0.11f, 0.10f);
    private static readonly Color Paper = new(0.96f, 0.91f, 0.81f);
    private static readonly Color Accent = new(0.88f, 0.64f, 0.35f);

    private RecitationRound round;
    private RecitationRound.Stage[] stages;
    private int stageIndex;
    private bool selecting = true;
    private GameObject gameplay;
    private GameObject selection;
    private Text scoreLabel;
    private Button stageSelect;
    private Button nextStage;
    private RectTransform cueRow;
    private RecitationRound.StageRound displayedStageRound;
    private Font font;
    private bool japanese;
    private Text progressLabel;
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
        stages = new[] { "Stage01", "Stage02", "Stage03" }
            .Select(path => JsonUtility.FromJson<RecitationRound.Stage>(Resources.Load<TextAsset>("Stages/" + path).text))
            .ToArray();
        round = new RecitationRound(stages[0]);

        font = Font.CreateDynamicFontFromOSFont(
            new[] { "Hiragino Sans", "Hiragino Kaku Gothic ProN", "Noto Sans CJK JP", "Noto Sans JP", "Yu Gothic" }, 32);
        japanese = font != null;
        foreach (char glyph in "選択挑戦長並入門初級中評価率最大失敗スコアンボ段階結果遊全ステージクリア新覚足「」空也上人順番どおりに答える制限時間正解不もう一度仮入力認識結果語ぶつだむなあみを送切れ始め違秒・マイクを準備中使えません権限確認して話判定す聞取った内容…表示された文字を読む次へ左順、つげ唱録音開始処理三百八ゔぁぃぅぇぉゃゅょっゎを声に出すかさ")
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
        var root = card;
        card = new GameObject("Gameplay", typeof(RectTransform)).GetComponent<RectTransform>();
        Place(card, root, Vector2.zero, Vector2.one);
        gameplay = card.gameObject;
        instructionLabel = Label(card, "", 26, 0.72f, 0.82f, Paper);
        promptLabel = Label(card, "", 68, 0.57f, 0.72f, Accent);
        cueRow = new GameObject("Image and text cues", typeof(RectTransform), typeof(HorizontalLayoutGroup))
            .GetComponent<RectTransform>();
        Place(cueRow, card, new Vector2(0.04f, 0.56f), new Vector2(0.96f, 0.73f));
        var cueLayout = cueRow.GetComponent<HorizontalLayoutGroup>();
        cueLayout.spacing = 8;
        cueLayout.childControlWidth = true;
        cueLayout.childControlHeight = true;
        cueLayout.childForceExpandWidth = true;
        cueLayout.childForceExpandHeight = true;
        cueRow.gameObject.SetActive(false);
        progressLabel = Label(card, "", 22, 0.96f, 1f, Paper);
        scoreLabel = Label(card, "", 22, 0.015f, 0.07f, Paper);
        stageSelect = MakeButton(card, "Stage selection", Copy("ステージ選択", "Stages"), 0.075f, 0.14f,
            0.05f, 0.49f, () => { selecting = true; transcript = ""; Render(); }, out _);
        nextStage = MakeButton(card, "Next stage", Copy("次のステージ", "Next stage"), 0.075f, 0.14f,
            0.51f, 0.95f, () => SelectStage(stageIndex + 1), out _);
        countdown = Label(card, "", 36, 0.44f, 0.57f, Paper);
        status = Label(card, "", 27, 0.36f, 0.44f, Paper);
        transcriptLabel = Label(card, "", 24, 0.27f, 0.36f, Accent);

        action = MakeButton(card, "Start or retry", "", 0.15f, 0.27f, 0.12f, 0.88f, Advance, out actionCaption);
        correct = MakeButton(card, "Simulate correct", Copy("仮入力・正しい文字", "Simulate correct"), 0.075f, 0.18f, 0.05f, 0.49f,
            () => SubmitTranscript(string.IsNullOrEmpty(round.Hint) ? round.Prompt : round.Hint), out _);
        incorrect = MakeButton(card, "Simulate incorrect", Copy("仮入力・違う文字", "Simulate incorrect"), 0.075f, 0.18f, 0.51f, 0.95f,
            () => SubmitTranscript("[unk]"), out _);

#if UNITY_ANDROID && !UNITY_EDITOR
        voice = gameObject.AddComponent<AndroidVoskInput>();
        finish = MakeButton(card, "Finish recording", Copy("判定する", "Check answer"), 0.15f, 0.27f,
            0.12f, 0.88f, () => PollVoice(true), out _);
#endif

        var menu = new GameObject("Stage selection", typeof(RectTransform)).GetComponent<RectTransform>();
        Place(menu, root, Vector2.zero, Vector2.one);
        selection = menu.gameObject;
        Label(menu, Copy("ステージを選ぶ", "Choose a stage"), 32, 0.70f, 0.82f, Paper);
        for (int i = 0; i < stages.Length; i++)
        {
            int index = i;
            float top = 0.67f - i * 0.17f;
            MakeButton(menu, "Stage " + (i + 1),
                Copy($"{i + 1}. {stages[i].title}（{stages[i].difficulty}）", $"Stage {i + 1} - {stages[i].rounds.Length} steps"),
                top - 0.13f, top, 0.08f, 0.92f, () => SelectStage(index), out _);
        }

        if (EventSystem.current == null)
        {
            var events = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
        }

        Render();
    }

    private void Update()
    {
        if (selecting)
            return;
        round.Tick(Now);
#if UNITY_ANDROID && !UNITY_EDITOR
        if (round.State == RecitationRound.Phase.Listening)
            PollVoice(false);
        else
            voice.StopRecording();
#endif
        Render();
    }

    private void SelectStage(int index)
    {
        if (index < 0 || index >= stages.Length)
            return;
        stageIndex = index;
        round = new RecitationRound(stages[index]);
        transcript = "";
        selecting = false;
#if UNITY_ANDROID && !UNITY_EDITOR
        voiceError = false;
        recognitionTiming = "";
#endif
        Render();
    }

    public void SubmitTranscript(string finalTranscript)
    {
        if (selecting)
            return;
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
        if (round.State == RecitationRound.Phase.Completed)
        {
            round.Restart();
        }
        else if (round.State == RecitationRound.Phase.Ready)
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
        selection.SetActive(selecting);
        gameplay.SetActive(!selecting);
        if (selecting)
            return;
        bool completed = round.State == RecitationRound.Phase.Completed;
        progressLabel.text = round.HasStage
            ? Copy($"{stageIndex + 1}. {stages[stageIndex].title}  {round.RoundNumber} / {round.RoundCount}", $"Stage {stageIndex + 1} - Step {round.RoundNumber} / {round.RoundCount}") : "";
        bool listening = round.State == RecitationRound.Phase.Listening;
        bool ready = round.State == RecitationRound.Phase.Ready;
        stageSelect.gameObject.SetActive(ready || completed);
        nextStage.gameObject.SetActive(completed && stageIndex + 1 < stages.Length);
        scoreLabel.text = Copy($"スコア {round.Score}  コンボ {round.Combo}", $"Score {round.Score}  Combo {round.Combo}");
        instructionLabel.text = round.IsSequence
            ? Copy("左から順に、つなげて唱える", "Say the sounds together, from left to right")
            : string.IsNullOrEmpty(round.Hint)
                ? Copy("表示された文字を読む", "Read the character aloud")
            : Copy($"「{round.Hint}」と声に出す", $"Say {RecitationRound.Romanize(round.Hint)}");
        if (ready && !string.IsNullOrEmpty(round.Introduction))
            instructionLabel.text = Copy(round.Introduction, "Practice the new reading, then say the sounds in order");
        if (completed)
            instructionLabel.text = Copy("すべての段階をクリアしました", "You cleared every step");
        promptLabel.text = Copy(round.Prompt, RecitationRound.Romanize(round.Prompt));
        RenderCues();
        if (completed)
        {
            promptLabel.gameObject.SetActive(false);
            cueRow.gameObject.SetActive(false);
        }
        else
        {
            bool hasImages = round.CurrentStageRound?.cues.Any(cue => !string.IsNullOrEmpty(cue.image)) == true;
            promptLabel.gameObject.SetActive(!hasImages);
            cueRow.gameObject.SetActive(hasImages);
        }
        countdown.text = ready || listening ? $"{round.Remaining(Now):0.0} s" : "";
        status.text = round.State switch
        {
            RecitationRound.Phase.Ready => Copy($"制限時間 {round.TimeLimitSeconds:0.#} 秒", $"{round.TimeLimitSeconds:0.#} seconds to answer"),
            RecitationRound.Phase.Listening => Copy("仮入力で認識結果を送る", "Choose a simulated result below"),
            RecitationRound.Phase.Correct => Copy("正解", "Correct"),
            RecitationRound.Phase.Incorrect => Copy("不正解", "Incorrect"),
            RecitationRound.Phase.Completed => Copy("ステージクリア", "Stage clear"),
            _ => Copy("時間切れ", "Time is up")
        };
        string visibleTranscript = japanese ? transcript : RecitationRound.Romanize(transcript);

        transcriptLabel.text = string.IsNullOrWhiteSpace(visibleTranscript)
            ? ""
            : Copy("聞き取った内容  ", "Heard: ") + visibleTranscript.Trim();
        if (completed)
        {
            status.text = Copy($"評価 {round.Grade}  スコア {round.Score}", $"Rank {round.Grade}  Score {round.Score}");
            transcriptLabel.text = Copy($"正解率 {round.Accuracy:0}%  最大コンボ {round.MaxCombo}  失敗 {round.Failures}",
                $"Accuracy {round.Accuracy:0}%  Best combo {round.MaxCombo}  Misses {round.Failures}");
        }
        actionCaption.text = completed ? Copy("もう一度遊ぶ", "Play again")
            : ready ? Copy("始める", "Start")
            : round.HasStage && round.State != RecitationRound.Phase.Correct ? Copy("もう一度", "Try again")
            : round.HasStage && round.RoundNumber == round.RoundCount ? Copy("結果へ", "Finish")
            : Copy("次へ", "Next");
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!listening && !ready)
            countdown.text = recognitionTiming;

        if (preparing)
            status.text = Copy("マイクを準備中", "Preparing microphone");
        else if (voiceError)
            status.text = Copy("マイクを使えません。権限を確認してください", "Microphone unavailable. Check permissions.");
        else if (listening)
            status.text = Copy("マイクに話してください", "Speak into the microphone");

        stageSelect.gameObject.SetActive((ready || completed) && !preparing);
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

    private void RenderCues()
    {
        var stageRound = round.CurrentStageRound;
        if (stageRound == displayedStageRound)
            return;

        displayedStageRound = stageRound;
        foreach (Transform child in cueRow)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        bool hasImages = stageRound != null && stageRound.cues.Any(cue => !string.IsNullOrEmpty(cue.image));
        promptLabel.gameObject.SetActive(!hasImages);
        cueRow.gameObject.SetActive(hasImages);
        if (!hasImages)
            return;

        foreach (var cue in stageRound.cues)
        {
            var slot = new GameObject("Cue", typeof(RectTransform)).GetComponent<RectTransform>();
            slot.SetParent(cueRow, false);
            string reading = Copy(cue.reading, RecitationRound.Romanize(cue.reading));
            var photo = string.IsNullOrEmpty(cue.image) ? null : Resources.Load<Texture2D>(cue.image);
            if (photo == null)
            {
                Label(slot, reading, 56, 0, 1, Accent);
                continue;
            }

            var image = new GameObject("Photo", typeof(RawImage), typeof(AspectRatioFitter)).GetComponent<RawImage>();
            image.texture = photo;
            image.raycastTarget = false;
            var photoArea = new GameObject("Photo area", typeof(RectTransform)).GetComponent<RectTransform>();
            Place(photoArea, slot, new Vector2(0, cue.showReading ? 0.25f : 0), Vector2.one);
            Place(image.rectTransform, photoArea, Vector2.zero, Vector2.one);
            var fit = image.GetComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = (float)photo.width / photo.height;
            if (cue.showReading)
                Label(slot, reading, 24, 0, 0.25f, Paper);
        }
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
