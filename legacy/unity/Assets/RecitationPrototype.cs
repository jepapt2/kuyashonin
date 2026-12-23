using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public sealed class RecitationPrototype : MonoBehaviour
{
    private static readonly Color Background = new(0.96f, 0.94f, 0.88f);
    private static readonly Color Paper = new(1f, 0.98f, 0.94f);
    private static readonly Color Ink = new(0.17f, 0.18f, 0.17f);
    private static readonly Color Accent = new(0.68f, 0.22f, 0.16f);
    private static readonly Color Muted = new(0.52f, 0.47f, 0.37f);
    private static readonly Color Line = new(0.84f, 0.79f, 0.68f);

    private RecitationRound round;
    private RecitationRound.Stage[] stages;
    private int stageIndex;
    private int selectedIndex;
    private bool selecting = true;
    private GameObject gameplay;
    private GameObject selection;
    private GameObject results;
    private Image[] selectionMarkers;
    private RectTransform safeArea;
    private Rect lastSafeArea;
    private RectTransform cueRow;
    private RecitationRound.StageRound displayedStageRound;
    private Font font;
    private bool japanese;
    private Text progressLabel, scoreLabel, countdown, status, instructionLabel, transcriptLabel, actionCaption;
    private Text resultGrade, resultScore, resultStats, resultTitle;
    private Image timerFill;
    private RawImage microphone;
    private RecordingPulse recordingPulse;
    private Text feedback;
    private RecitationRound.Phase feedbackPhase;
    private double feedbackStarted;
    private double listeningStarted;
    private Button action, correct, incorrect, stageSelect, nextStage;
    private string transcript = "";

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
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        stages = new[] { "Stage01", "Stage02", "Stage03" }
            .Select(path => JsonUtility.FromJson<RecitationRound.Stage>(Resources.Load<TextAsset>("Stages/" + path).text))
            .ToArray();
        round = new RecitationRound(stages[0]);
        font = Font.CreateDynamicFontFromOSFont(
            new[] { "Hiragino Kaku Gothic ProN", "Hiragino Sans", "Noto Sans CJK JP", "Noto Sans JP", "Yu Gothic" }, 32);
        japanese = font != null && "空也上人右左選択評価".All(c => font.HasCharacter(c));
        if (!japanese) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var canvasObject = new GameObject("Recitation UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;
        var paperTexture = Resources.Load<Texture2D>("UI/aged-paper");
        var backgroundRect = Container(canvasObject.transform, "Paper background", 0, 0, 1, 1);
        var background = backgroundRect.gameObject.AddComponent<RawImage>();
        background.texture = paperTexture;
        background.raycastTarget = false;
        safeArea = Container(canvasObject.transform, "Safe area", 0, 0, 1, 1);
        UpdateSafeArea();
        var root = Container(safeArea, "Landscape 16 by 9", 0, 0, 1, 1);
        var fit = root.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 16f / 9f;
        Label(root, Copy("空也上人", "KUYA SHONIN"), 40, .04f, .85f, .28f, .95f, Ink, TextAnchor.MiddleLeft);
        Label(root, "KOE / KOTOBA", 14, .72f, .86f, .96f, .94f, Muted, TextAnchor.MiddleRight);
        Box(root, "Header rule", .04f, .83f, .96f, .832f, Line);
        Box(root, "Footer rule", .04f, .04f, .96f, .042f, Line);

        selection = Container(root, "Stage selection", 0, 0, 1, .82f).gameObject;
        Label(selection.transform, Copy("ステージを選ぶ", "Choose a stage"), 30, .04f, .84f, .8f, .96f, Ink, TextAnchor.MiddleLeft);
        selectionMarkers = new Image[stages.Length];
        for (int i = 0; i < stages.Length; i++)
        {
            int index = i;
            float left = .04f + i * .313f;
            var card = Container(selection.transform, "Stage " + (i + 1), left, .27f, left + .294f, .79f);
            var surface = PaperCard(card, 0, 0, 1, 1);
            surface.raycastTarget = true;
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = surface;
            button.onClick.AddListener(() => { selectedIndex = index; Render(); });
            selectionMarkers[i] = Box(card, "Selected mark", .04f, .12f, .05f, .88f, Accent);
            Label(card, (i + 1).ToString("00"), 34, .1f, .70f, .9f, .90f, Accent, TextAnchor.MiddleLeft);
            Label(card, Copy(stages[i].title, "Stage " + (i + 1)), 32, .10f, .39f, .94f, .68f, Ink, TextAnchor.MiddleLeft);
            Label(card, Copy($"{stages[i].difficulty}   /   {stages[i].rounds.Length} 段階", $"{stages[i].rounds.Length} steps"),
                22, .10f, .17f, .9f, .33f, Muted, TextAnchor.MiddleLeft);
        }
        Label(selection.transform, Copy("言葉を、声でつなぐ。", "Connect words with your voice."), 22,
            .04f, .08f, .55f, .20f, Muted, TextAnchor.MiddleLeft);
        MakeButton(selection.transform, "Begin selected stage", Copy("始める", "Begin"), .72f, .08f, .96f, .21f,
            () => SelectStage(selectedIndex), out _);

        gameplay = Container(root, "Gameplay", 0, 0, 1, .82f).gameObject;
        progressLabel = Label(gameplay.transform, "", 22, .04f, .88f, .96f, .98f, Muted, TextAnchor.MiddleLeft);
        CharacterSlot(gameplay.transform, .04f, .24f, .23f, .81f);
        instructionLabel = Label(gameplay.transform, "", 30, .28f, .75f, .96f, .88f, Ink);
        cueRow = Container(gameplay.transform, "Reading tiles", .28f, .39f, .96f, .73f);
        var layout = cueRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 12;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = true;
        countdown = Label(gameplay.transform, "", 25, .28f, .26f, .96f, .36f, Ink, expressive: false);
        var track = Box(gameplay.transform, "Timer track", .28f, .235f, .96f, .247f, Line);
        timerFill = Box(track.transform, "Time remaining", 0, 0, 1, 1, Accent);
        feedback = Label(gameplay.transform, "", 32, .28f, .275f, .96f, .385f, Accent);
        feedback.gameObject.name = "Answer feedback";
        var pulseRect = Container(gameplay.transform, "Recording pulse", .277f, .095f, .328f, .215f);
        recordingPulse = pulseRect.gameObject.AddComponent<RecordingPulse>();
        recordingPulse.color = Accent;
        microphone = Artwork(gameplay.transform, "microphone", .29f, .12f, .315f, .19f);
        status = Label(gameplay.transform, "", 22, .33f, .12f, .71f, .20f, Ink, TextAnchor.MiddleLeft);
        transcriptLabel = Label(gameplay.transform, "", 18, .28f, .04f, .96f, .11f, Muted, TextAnchor.MiddleLeft);
        scoreLabel = Label(gameplay.transform, "", 22, .04f, .105f, .25f, .225f, Muted, TextAnchor.MiddleLeft);
        action = MakeButton(gameplay.transform, "Start or retry", "", .75f, .12f, .96f, .22f, Advance, out actionCaption);
        stageSelect = MakeButton(gameplay.transform, "Choose another stage", Copy("ステージ選択", "Stages"),
            .04f, .25f, .23f, .34f, () => { selecting = true; transcript = ""; Render(); }, out _, true);
        correct = MakeButton(gameplay.transform, "Simulate correct", Copy("仮入力：正解", "Test: correct"),
            .75f, .12f, .85f, .22f, () => SubmitTranscript(round.Answer), out _);
        incorrect = MakeButton(gameplay.transform, "Simulate incorrect", Copy("仮入力：不正解", "Test: wrong"),
            .86f, .12f, .96f, .22f, () => SubmitTranscript("[unk]"), out _, true);
#if UNITY_ANDROID && !UNITY_EDITOR
        voice = gameObject.AddComponent<AndroidVoskInput>();
        finish = MakeButton(gameplay.transform, "Check answer", Copy("判定する", "Check answer"),
            .75f, .12f, .96f, .22f, () => PollVoice(true), out _);
#endif
        results = Container(root, "Results", 0, 0, 1, .82f).gameObject;
        resultTitle = Label(results.transform, "", 30, .04f, .84f, .96f, .98f, Ink, TextAnchor.MiddleLeft);
        var sealArea = Container(results.transform, "Grade seal", .055f, .29f, .245f, .72f);
        Artwork(sealArea, "seal", 0, 0, 1, 1);
        resultGrade = Label(sealArea, "", 84, .1f, .08f, .9f, .84f, Paper, expressive: false);
        Label(sealArea, Copy("評価", "RANK"), 18, .2f, .72f, .8f, .88f, Paper);
        resultScore = Label(results.transform, "", 44, .31f, .63f, .70f, .80f, Accent, TextAnchor.MiddleLeft);
        resultStats = Label(results.transform, "", 26, .31f, .27f, .72f, .62f, Ink, TextAnchor.MiddleLeft, expressive: false);
        CharacterSlot(results.transform, .78f, .29f, .96f, .76f);
        MakeButton(results.transform, "Replay", Copy("もう一度", "Replay"), .04f, .08f, .23f, .21f, Advance, out _, true);
        MakeButton(results.transform, "Back to stages", Copy("ステージ選択", "Stages"), .25f, .08f, .46f, .21f,
            () => { selecting = true; Render(); }, out _, true);
        nextStage = MakeButton(results.transform, "Next stage", Copy("次のステージ", "Next stage"), .70f, .08f, .96f, .21f,
            () => SelectStage(stageIndex + 1), out _);
        if (EventSystem.current == null)
        {
            var events = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
        }
        Render();
    }

    private void UpdateSafeArea()
    {
        var area = Screen.safeArea;
        if (area == lastSafeArea || Screen.width == 0 || Screen.height == 0) return;
        lastSafeArea = area;
        safeArea.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
        safeArea.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
    }

    private void Update()
    {
        UpdateSafeArea();
        if (selecting) return;
        round.Tick(Now);
#if UNITY_ANDROID && !UNITY_EDITOR
        if (round.State == RecitationRound.Phase.Listening) PollVoice(false);
        else voice.StopRecording();
#endif
        Render();
    }

    private void SelectStage(int index)
    {
        if (index < 0 || index >= stages.Length) return;
        stageIndex = selectedIndex = index;
        round = new RecitationRound(stages[index]);
        transcript = "";
        selecting = false;
        feedbackPhase = RecitationRound.Phase.Ready;
#if UNITY_ANDROID && !UNITY_EDITOR
        voiceError = false;
        recognitionTiming = "";
#endif
        Render();
    }

    public void SubmitTranscript(string finalTranscript)
    {
        if (selecting) return;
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
        if (round.State == RecitationRound.Phase.Completed) round.Restart();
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
        else round.Next();
        Render();
    }

    private void Render()
    {
        bool completed = round.State == RecitationRound.Phase.Completed;
        selection.SetActive(selecting);
        gameplay.SetActive(!selecting && !completed);
        results.SetActive(!selecting && completed);
        for (int i = 0; i < selectionMarkers.Length; i++) selectionMarkers[i].gameObject.SetActive(i == selectedIndex);
        if (selecting) return;
        if (completed)
        {
            resultTitle.text = Copy($"{stageIndex + 1}. {stages[stageIndex].title} — ステージクリア", $"Stage {stageIndex + 1} complete");
            resultGrade.text = round.Grade;
            resultScore.text = Copy($"スコア  {round.Score:N0}", $"Score  {round.Score:N0}");
            resultStats.text = Copy($"正解率       {round.Accuracy:0}%\n最大コンボ   {round.MaxCombo}\n失敗回数     {round.Failures}",
                $"Accuracy     {round.Accuracy:0}%\nBest combo   {round.MaxCombo}\nMisses       {round.Failures}");
            nextStage.gameObject.SetActive(stageIndex + 1 < stages.Length);
            return;
        }
        bool listening = round.State == RecitationRound.Phase.Listening;
        bool ready = round.State == RecitationRound.Phase.Ready;
        RenderFeedback(listening);
        progressLabel.text = Copy($"{stageIndex + 1:00}  {stages[stageIndex].title}  /  {round.RoundNumber:00} — {round.RoundCount:00}",
            $"Stage {stageIndex + 1}  /  {round.RoundNumber} of {round.RoundCount}");
        scoreLabel.text = Copy($"スコア {round.Score:N0}\nコンボ {round.Combo}", $"Score {round.Score:N0}\nCombo {round.Combo}");
        instructionLabel.text = round.RightToLeft ? Copy("右から左へ、つなげて唱える", "Read from right to left")
            : Copy("左から右へ、つなげて唱える", "Read from left to right");
        if (ready && !string.IsNullOrEmpty(round.Introduction))
            instructionLabel.text = Copy(round.Introduction, round.RightToLeft ? "Read from right to left" : "Read from left to right");
        RenderCues();
        countdown.text = ready || listening ? Copy($"あと {round.Remaining(Now):0.0} 秒", $"{round.Remaining(Now):0.0} s remaining") : "";
        timerFill.rectTransform.anchorMax = new Vector2((float)(round.Remaining(Now) / round.TimeLimitSeconds), 1);
        timerFill.gameObject.SetActive(ready || listening);
        microphone.gameObject.SetActive(listening);
        status.text = round.State switch
        {
            RecitationRound.Phase.Ready => Copy("準備ができたら始める", "Start when ready"),
            RecitationRound.Phase.Listening => Copy("仮入力で判定を確認", "Choose a test answer"),
            RecitationRound.Phase.Correct => Copy("次のお題へ進めます", "Continue to the next step"),
            RecitationRound.Phase.Incorrect => Copy("加点なし。次のお題へ", "No points. Continue to the next step"),
            _ => Copy("時間切れ。加点なし", "Time is up. No points")
        };
        transcriptLabel.text = string.IsNullOrWhiteSpace(transcript) ? "" :
            Copy("聞き取った内容  " + transcript.Trim(), "Heard: " + RecitationRound.Romanize(transcript));
        actionCaption.text = ready ? Copy("始める", "Begin") :
            round.RoundNumber == round.RoundCount ? Copy("結果へ", "Results") : Copy("次へ", "Next");
        stageSelect.gameObject.SetActive(ready);
#if UNITY_ANDROID && !UNITY_EDITOR
        if (preparing) status.text = Copy("マイクを準備中", "Preparing microphone");
        else if (voiceError) status.text = Copy("マイクを使えません。権限を確認してください", "Microphone unavailable. Check permissions.");
        else if (listening) status.text = Copy("録音中", "Listening");
        stageSelect.gameObject.SetActive(ready && !preparing);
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

    private void RenderFeedback(bool listening)
    {
        if (feedbackPhase != round.State)
        {
            feedbackPhase = round.State;
            feedbackStarted = Now;
            if (listening) listeningStarted = Now;
        }
        bool answered = round.State is RecitationRound.Phase.Correct or RecitationRound.Phase.Incorrect or RecitationRound.Phase.TimedOut;
        double elapsed = Now - feedbackStarted;
        feedback.gameObject.SetActive(answered && elapsed < 1.2);
        bool success = round.State == RecitationRound.Phase.Correct;
        feedback.text = success ? Copy("見事", "Well done") : Copy("無念", "Failed");
        var tint = success ? Accent : Ink;
        tint.a = 1 - Mathf.InverseLerp(.85f, 1.2f, (float)elapsed);
        feedback.color = tint;
        recordingPulse.gameObject.SetActive(listening);
        if (listening) recordingPulse.ShowProgress((float)((Now - listeningStarted) / 1.6));
    }

    private void RenderCues()
    {
        var step = round.CurrentStageRound;
        if (step == displayedStageRound) return;
        displayedStageRound = step;
        foreach (Transform child in cueRow)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        for (int i = 0; i < step.cues.Length; i++)
        {
            var cue = step.cues[i];
            var slot = new GameObject("Reading tile", typeof(RectTransform), typeof(LayoutElement)).GetComponent<RectTransform>();
            slot.SetParent(cueRow, false);
            slot.GetComponent<LayoutElement>().flexibleWidth = 1;
            PaperCard(slot, 0, 0, 1, .82f);
            int order = round.RightToLeft ? step.cues.Length - i : i + 1;
            Label(slot, order.ToString("00"), 17, .05f, .84f, .30f, 1, Accent);
            if (i + 1 < step.cues.Length)
            {
                var arrow = Artwork(slot, "arrow", .55f, .88f, .95f, .96f);
                if (round.RightToLeft) arrow.uvRect = new Rect(1, 0, -1, 1);
            }
            string reading = Copy(cue.reading, RecitationRound.Romanize(cue.reading));
            var photo = string.IsNullOrEmpty(cue.image) ? null : Resources.Load<Texture2D>(cue.image);
            if (photo == null) Label(slot, reading, 60, .12f, .08f, .88f, .76f, Ink);
            else
            {
                var area = Container(slot, "Photo area", .08f, cue.showReading ? .27f : .08f, .92f, .75f);
                var image = new GameObject("Photo", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter)).GetComponent<RawImage>();
                Place(image.rectTransform, area, Vector2.zero, Vector2.one);
                image.texture = photo;
                image.raycastTarget = false;
                var fit = image.GetComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = (float)photo.width / photo.height;
                if (cue.showReading) Label(slot, reading, 22, .05f, .04f, .95f, .24f, Ink);
            }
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

    private void CharacterSlot(Transform parent, float left, float bottom, float right, float top)
    {
        var slot = Container(parent, "Kuya artwork slot", left, bottom, right, top);
        Box(slot, "Artwork guide", .08f, .15f, .92f, .155f, Line);
        Label(slot, Copy("空也上人", "KUYA"), 24, .08f, .40f, .92f, .59f, Muted);
        Label(slot, Copy("立ち絵を配置予定", "Artwork to come"), 14, .03f, .27f, .97f, .39f, Muted);
    }

    private string Copy(string ja, string en) => japanese ? ja : en;

    private static RectTransform Container(Transform parent, string name, float left, float bottom, float right, float top)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        Place(rect, parent, new Vector2(left, bottom), new Vector2(right, top));
        return rect;
    }

    private static Image Box(Transform parent, string name, float left, float bottom, float right, float top, Color color)
    {
        var rect = Container(parent, name, left, bottom, right, top);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static AgedPaperCard PaperCard(Transform parent, float left, float bottom, float right, float top)
    {
        var rect = Container(parent, "Aged paper card", left, bottom, right, top);
        var card = rect.gameObject.AddComponent<AgedPaperCard>();
        card.Configure();
        return card;
    }

    private RawImage Artwork(Transform parent, string name, float left, float bottom, float right, float top)
    {
        var rect = Container(parent, name, left, bottom, right, top);
        var image = rect.gameObject.AddComponent<RawImage>();
        image.texture = Resources.Load<Texture2D>("UI/" + name);
        if (name == "seal")
        {
            var fit = rect.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 1;
        }
        image.raycastTarget = false;
        return image;
    }

    private Text Label(Transform parent, string caption, int size, float left, float bottom, float right, float top,
        Color color, TextAnchor alignment = TextAnchor.MiddleCenter, bool expressive = true)
    {
        var rect = Container(parent, "Label", left, bottom, right, top);
        var label = rect.gameObject.AddComponent<Text>();
        label.font = expressive && size >= 24 && RecitationTypography.Display != null ? RecitationTypography.Display : font;
        label.text = caption;
        label.color = color;
        label.fontStyle = size >= 24 && !RecitationTypography.IsDisplay(label.font) ? FontStyle.Bold : FontStyle.Normal;
        label.alignment = alignment;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 12;
        label.resizeTextMaxSize = size;
        label.raycastTarget = false;
        return label;
    }

    private Button MakeButton(Transform parent, string name, string caption, float left, float bottom, float right, float top,
        UnityEngine.Events.UnityAction clicked, out Text label, bool secondary = false)
    {
        var rect = Container(parent, name, left, bottom, right, top);
        var component = rect.gameObject.AddComponent<BrushButton>();
        component.Initialize(RecitationTypography.Display != null ? RecitationTypography.Display : font, caption,
            secondary ? BrushButton.Variant.Secondary : BrushButton.Variant.Primary, clicked);
        label = component.CaptionLabel;
        return component.Control;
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
