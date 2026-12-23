using System;
using System.Linq;

public sealed class RecitationRound
{
    public const double DurationSeconds = 8;
    private const int BasicKanaCount = 46;

    private const string Recognizable =
        "あ い う え お か き く け こ さ し す せ そ た ち つ て と な に ぬ ね の " +
        "は ひ ふ へ ほ ま み む め も や ゆ よ ら り る れ ろ わ を ん " +
        "が ぎ ぐ げ ご ざ じ ず ぜ ぞ だ ぢ づ で ど ば び ぶ べ ぼ ぱ ぴ ぷ ぺ ぽ ヴ " +
        "きゃ きゅ きょ しゃ しゅ しょ ちゃ ちゅ ちょ にゃ にゅ にょ ひゃ ひゅ ひょ " +
        "みゃ みゅ みょ りゃ りゅ りょ ぎゃ ぎゅ ぎょ じゃ じゅ じょ びゅ びょ ぴゅ " +
        "ふぁ ふぃ ふぇ ふぉ てぃ でぃ うぃ うぇ うぉ しぇ じぇ ちぇ つぁ つぇ つぉ くゎ";

    private static readonly string[] SpokenTokens = Recognizable.Split(' ');
    private static readonly string[] Romanized = (
        "a i u e o ka ki ku ke ko sa shi su se so ta chi tsu te to na ni nu ne no " +
        "ha hi fu he ho ma mi mu me mo ya yu yo ra ri ru re ro wa wo n " +
        "ga gi gu ge go za ji zu ze zo da ji zu de do ba bi bu be bo pa pi pu pe po vu " +
        "kya kyu kyo sha shu sho cha chu cho nya nyu nyo hya hyu hyo " +
        "mya myu myo rya ryu ryo gya gyu gyo ja ju jo byu byo pyu " +
        "fa fi fe fo ti di wi we wo she je che tsa tse tso kwa").Split(' ');

    private static readonly (string Display, string Spoken, string Dictionary)[] ContextPrompts =
    {
        ("ぁ", "ふぁ", "ふぁ"), ("ぃ", "ふぃ", "ふぃ"), ("ぅ", "とぅ", "とぅ"),
        ("ぇ", "ふぇ", "ふぇ"), ("ぉ", "ふぉ", "ふぉ"),
        ("ゃ", "きゃ", "きゃ"), ("ゅ", "きゅ", "きゅ"), ("ょ", "きょ", "きょ"),
        ("っ", "いった", "いった"), ("ゎ", "くゎ", "くゎ"),
        ("びゃ", "さんびゃく", "三百"), ("ぴゃ", "はっぴゃく", "八百"), ("ぴょ", "ぴょん", "ぴょん"),
        ("ぢゃ", "ぢゃ", "じゃ"), ("ぢゅ", "ぢゅ", "じゅ"), ("ぢょ", "ぢょ", "じょ"),
    };

    private static readonly string[] SequencePrompts =
    {
        "だ む な",
        "きゃ ぶつ だ",
        "なむ だ あみ ぶつ",
        "ぶつ しょ なむ み ちゃ",
        "きゃ ぶつ ぎょ あみ なむ"
    };

    [Serializable]
    public sealed class Stage
    {
        public string title;
        public string difficulty;
        public bool rightToLeft;
        public StageRound[] rounds;
    }

    [Serializable]
    public sealed class StageRound
    {
        public string introduction;
        public Cue[] cues;
        public float timeLimitSeconds;
    }

    [Serializable]
    public sealed class Cue
    {
        public string reading;
        public string image;
        public bool showReading;
    }

    private readonly StageRound[] stageRounds;

    public RecitationRound(Stage stage = null)
    {
        RightToLeft = stage?.rightToLeft ?? false;
        stageRounds = stage?.rounds ?? Array.Empty<StageRound>();
        foreach (var item in stageRounds)
        {
            if (item == null || item.cues == null || item.cues.Length == 0 ||
                item.cues.Any(cue => cue == null || string.IsNullOrWhiteSpace(cue.reading)) ||
                float.IsNaN(item.timeLimitSeconds) || float.IsInfinity(item.timeLimitSeconds) ||
                item.timeLimitSeconds <= 0)
                throw new ArgumentException("Each stage round needs readings and a positive time limit.", nameof(stage));
        }
    }

    public StageRound CurrentStageRound => promptIndex < stageRounds.Length ? stageRounds[promptIndex] : null;
    public bool HasStage => stageRounds.Length > 0;
    public int RoundNumber => promptIndex + 1;
    public int RoundCount => stageRounds.Length;
    public string Introduction => CurrentStageRound?.introduction ?? "";
    public double TimeLimitSeconds => CurrentStageRound?.timeLimitSeconds ?? DurationSeconds;
    private int SequenceIndex => promptIndex - stageRounds.Length;
    private int promptIndex;
    private int KanaIndex => SequenceIndex - SequencePrompts.Length;
    public bool IsSequence => HasStage || SequenceIndex < SequencePrompts.Length;
    private bool IsContextPrompt => KanaIndex >= SpokenTokens.Length;
    private (string Display, string Spoken, string Dictionary) ContextPrompt => ContextPrompts[KanaIndex - SpokenTokens.Length];
    public string Prompt => CurrentStageRound is { } stageRound
        ? string.Join(" ", stageRound.cues.Select(cue => cue.reading))
        : IsSequence ? SequencePrompts[SequenceIndex] :
        IsContextPrompt ? ContextPrompt.Display : SpokenTokens[KanaIndex].Replace('ヴ', 'ゔ');
    public string Hint => IsContextPrompt && ContextPrompt.Display != ContextPrompt.Spoken ? ContextPrompt.Spoken : "";

    public bool RightToLeft { get; }
    public string Answer => CurrentStageRound is { } step
        ? string.Concat((RightToLeft ? step.cues.Reverse() : step.cues).Select(cue => cue.reading))
        : IsSequence ? Prompt.Replace(" ", "") :
            IsContextPrompt ? ContextPrompt.Spoken : SpokenTokens[KanaIndex];

    private string Expected => CurrentStageRound != null ? Answer : IsSequence ? Prompt.Replace(" ", "") :
        IsContextPrompt ? ContextPrompt.Dictionary : SpokenTokens[KanaIndex];

    public string Grammar => "[\"" + string.Join("\",\"", RecognitionCandidates().Append("[unk]")) + "\"]";

    private string[] RecognitionCandidates()
    {
        if (IsSequence)
        {
            // Give the recognizer individual sounds so it can return incorrect orders as well.
            return Prompt.Split(' ').Concat(new[] { "あ", "う" }).Distinct().ToArray();
        }

        string expected = Expected;
        var similar = expected switch
        {
            "いった" => new[] { "いた", "いって" },
            "三百" => new[] { "八百", "二百" },
            "八百" => new[] { "三百", "七百" },
            "ぴょん" => new[] { "ひょん", "ぽん" },
            "とぅ" => new[] { "とう", "と", "つ" },
            "あ" => new[] { "お", "は", "か" },
            "い" => new[] { "え", "ひ", "き" },
            "う" => new[] { "お", "ふ", "く" },
            "え" => new[] { "い", "へ", "け" },
            "お" or "を" => new[] { "お", "を", "う", "ほ" },
            "ん" => new[] { "む", "ぬ", "う" },
            "へ" => new[] { "え", "ひ", "ほ" },
            _ => SimilarKana(expected)
        };
        if (KanaIndex < BasicKanaCount)
            similar = similar.Where(token => WithoutVoicing(token) == token).ToArray();

        return new[] { expected }.Concat(similar).Distinct().ToArray();
    }

    private static string[] SimilarKana(string expected)
    {
        string unvoiced = WithoutVoicing(expected);
        var variants = SpokenTokens.Where(token => WithoutVoicing(token) == unvoiced ||
            Normalize(token) == Normalize(expected));
        string vowel = RomanizeToken(expected)[^1..];
        string vowelKana = vowel switch
        {
            "a" => "あ", "i" => "い", "u" => "う", "e" => "え", _ => "お"
        };
        return variants.Append(vowelKana).ToArray();
    }

    private static string WithoutVoicing(string kana) => kana.Normalize(System.Text.NormalizationForm.FormD)
        .Replace("\u3099", "").Replace("\u309a", "");

    public static string Romanize(string kana) => string.Join(" ", Array.ConvertAll(
        kana.Split((char[])null, StringSplitOptions.RemoveEmptyEntries), RomanizeToken));

    private static string RomanizeToken(string token)
    {
        int index = Array.IndexOf(SpokenTokens, token.Replace('ゔ', 'ヴ'));
        if (index >= 0) return Romanized[index];

        return token switch
        {
            "ぁ" => "small a", "ぃ" => "small i", "ぅ" => "small u", "ぇ" => "small e", "ぉ" => "small o",
            "ゃ" => "small ya", "ゅ" => "small yu", "ょ" => "small yo", "っ" => "small tsu", "ゎ" => "small wa",
            "かさ" => "kasa", "ぶつ" => "butsu", "なむ" => "namu", "あみ" => "ami",
            "とぅ" => "tu", "いった" => "itta", "びゃ" => "bya", "ぴゃ" => "pya", "ぴょ" => "pyo",
            "三百" or "さんびゃく" => "sanbyaku", "八百" or "はっぴゃく" => "happyaku", "ぴょん" => "pyon",
            "ぢゃ" => "ja", "ぢゅ" => "ju", "ぢょ" => "jo",
            _ => token
        };
    }

    private static string Normalize(string kana) => kana.Replace('を', 'お').Replace('ぢ', 'じ')
        .Replace('づ', 'ず').Replace('ヴ', 'ゔ');

    public enum Phase { Ready, Listening, Correct, Incorrect, TimedOut, Completed }

    public Phase State { get; private set; }
    private double deadline;
    private bool awarded;
    public int Score { get; private set; }
    public int Combo { get; private set; }
    public int MaxCombo { get; private set; }
    public int ClearedRounds { get; private set; }
    public int Failures { get; private set; }
    public double Accuracy => ClearedRounds + Failures == 0 ? 0 :
        100.0 * ClearedRounds / (ClearedRounds + Failures);
    public string Grade => State != Phase.Completed ? "" : Accuracy == 100 ? "S" :
        Accuracy >= 75 ? "A" : Accuracy >= 50 ? "B" : "C";

    private void Fail()
    {
        Failures++;
        Combo = 0;
    }

    public void Start(double now)
    {
        if (State != Phase.Ready)
            return;
        deadline = now + TimeLimitSeconds;
        State = Phase.Listening;
    }

    public double Remaining(double now) =>
        State == Phase.Ready ? TimeLimitSeconds : Math.Max(0, deadline - now);

    public void Tick(double now)
    {
        if (State == Phase.Listening && now >= deadline)
        {
            State = Phase.TimedOut;
            Fail();
        }
    }

    public void Submit(string finalTranscript, double now)
    {
        Tick(now);
        if (State != Phase.Listening || string.IsNullOrWhiteSpace(finalTranscript))
            return;

        string answer = string.Concat(finalTranscript.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
        bool matches = Normalize(answer) == Normalize(Expected) ||
            (IsContextPrompt && Normalize(answer) == Normalize(ContextPrompt.Spoken));
        State = matches ? Phase.Correct : Phase.Incorrect;
        if (!matches)
            Fail();
        else if (!awarded)
        {
            awarded = true;
            ClearedRounds++;
            Combo++;
            MaxCombo = Math.Max(MaxCombo, Combo);
            Score += 1000 + 100 * Math.Min(Combo - 1, 4);
        }
    }

    public void Reset()
    {
        if (State == Phase.Listening || State == Phase.Ready)
            State = Phase.Ready;
    }

    public void Restart()
    {
        promptIndex = 0;
        Score = Combo = MaxCombo = ClearedRounds = Failures = 0;
        awarded = false;
        State = Phase.Ready;
    }

    public void Next()
    {
        if (HasStage)
        {
            if (State == Phase.Correct || State == Phase.Incorrect || State == Phase.TimedOut)
            {
                if (promptIndex + 1 == stageRounds.Length)
                    State = Phase.Completed;
                else
                {
                    promptIndex++;
                    awarded = false;
                    State = Phase.Ready;
                }
            }
            return;
        }
        awarded = false;
        promptIndex = (promptIndex + 1) % (stageRounds.Length + SequencePrompts.Length + SpokenTokens.Length + ContextPrompts.Length);
        State = Phase.Ready;
    }
}
