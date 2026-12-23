using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Phase = RecitationRound.Phase;

static class Program
{
    private static int checks;
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++;
    }

    private static void CheckScoring(RecitationRound.Stage stage)
    {
        var play = new RecitationRound(stage);
        play.Start(0);
        play.Submit(play.Prompt, 1);
        Check(play.Score == 1000 && play.Combo == 1, "First success earns base points");
        play.Reset();
        Check(play.State == Phase.Correct, "Judged steps cannot be reset and retried");
        play.Start(0);
        play.Submit(play.Prompt, 1);
        Check(play.Score == 1000 && play.ClearedRounds == 1, "Replaying an awarded step cannot farm points");
        play.Next();
        play.Start(0);
        play.Submit(play.Prompt, 1);
        Check(play.Score == 2100 && play.Combo == 2 && play.MaxCombo == 2, "Consecutive success earns combo bonus");
        play.Next();
        play.Start(0);
        play.Submit("[unk]", 1);
        Check(play.Failures == 1 && play.Combo == 0 && play.MaxCombo == 2, "A miss breaks the combo and preserves its best");
        play.Next();
        play.Start(0);
        play.Tick(8);
        play.Tick(9);
        Check(play.Failures == 2, "Timeout is counted once");
        play.Next();
        play.Start(0);
        play.Submit(play.Prompt, 1);
        Check(play.Score == 3100 && play.Combo == 1, "Success after a miss earns base points");
        Check(play.Accuracy == 60, "Accuracy counts successful and failed questions");
        play.Next();
        while (play.State != Phase.Completed)
        {
            play.Start(0);
            play.Submit(play.Prompt, 1);
            play.Next();
        }
        Check(play.Grade == "A", "Result grade reflects failed attempts");
        Check(play.Score == 10900, "Combo bonus caps at 400 points");
        play.Restart();
        Check(play.Score == 0 && play.Combo == 0 && play.MaxCombo == 0 && play.Failures == 0 &&
            play.ClearedRounds == 0 && play.Accuracy == 0 && play.Grade == "", "Replay clears all results");
    }

    private static void Main()
    {
        var stage = JsonSerializer.Deserialize<RecitationRound.Stage>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Stage01.json")),
            new JsonSerializerOptions { IncludeFields = true });
        var round = new RecitationRound(stage);
        Check(round.RoundCount == 11, "The tutorial has eleven steps");
        Check(round.Introduction.Contains("なむ"), "New readings are introduced before recording");
        round.Next();
        Check(round.RoundNumber == 1, "Ready steps cannot be skipped");
        round.Start(10);
        round.Start(15);
        Check(round.Remaining(15) == 3, "Repeated start cannot extend the deadline");
        round.Submit("", 16);
        Check(round.State == Phase.Listening, "Silence does not count as success");
        round.Submit("[unk]", 17);
        Check(round.State == Phase.Incorrect, "Unknown speech is incorrect");
        round.Next();
        Check(round.RoundNumber == 2 && round.State == Phase.Ready, "Failure advances to the next step");
        round.Start(20);
        round.Submit(round.Prompt, 28);
        Check(round.State == Phase.TimedOut, "Answers at the deadline are too late");
        round.Next();
        Check(round.RoundNumber == 3 && round.State == Phase.Ready, "Timeout advances to the next step");

        round.Restart();
        string[] learned = { "なむ", "あみ", "だ", "ぶつ" };
        string[] reordered = { "あみ なむ", "だ なむ あみ", "ぶつ だ あみ なむ" };
        foreach (string reading in learned)
        {
            int first = Array.FindIndex(stage.rounds, step => step.cues.Any(c => c.reading == reading));
            Check(first >= 0 && stage.rounds[first].cues.Length == 1 &&
                stage.rounds[first].introduction.Contains(reading), "Each new reading is introduced and practiced alone");
        }
        foreach (string prompt in reordered)
            Check(stage.rounds.Any(step => string.Join(" ", step.cues.Select(c => c.reading)) == prompt),
                "The tutorial includes a reorder for each sequence length");

        for (int i = 0; i < stage.rounds.Length; i++)
        {
            Check(round.RoundNumber == i + 1, "Success advances exactly one step");
            var candidates = JsonSerializer.Deserialize<string[]>(round.Grammar);
            Check(candidates.Contains("[unk]") && stage.rounds[i].cues.All(c => candidates.Contains(c.reading)),
                "Grammar contains the displayed readings and unknown speech");
            if (reordered.Contains(round.Prompt))
            {
                string canonical = string.Join(" ", learned.Where(reading =>
                    stage.rounds[i].cues.Any(cue => cue.reading == reading)));
                Check(i > 0 && string.Join(" ", stage.rounds[i - 1].cues.Select(c => c.reading)) == canonical,
                    "Reordering follows the cumulative sequence with the same readings");
                Check(!string.IsNullOrEmpty(round.Introduction), "Reordering is explained before recording");
                foreach (string wrong in new[] { canonical,
                    string.Join(" ", stage.rounds[i].cues.Skip(1).Select(c => c.reading)),
                    round.Prompt + " " + stage.rounds[i].cues[0].reading })
                {
                    var probe = new RecitationRound(new RecitationRound.Stage { rounds = new[] { stage.rounds[i] } });
                    probe.Start(100);
                    probe.Submit(wrong, 101);
                    Check(probe.State == Phase.Incorrect, "Reordered steps reject learned order, omissions and duplicates");
                    probe.Next();
                    Check(probe.State == Phase.Completed, "A final failed question still completes the stage");
                }
            }
            round.Start(100);
            round.Submit(round.Prompt.Replace(" ", ""), 101);
            Check(round.State == Phase.Correct, "Every tutorial step accepts its reading");
            round.Submit("[unk]", 102);
            Check(round.State == Phase.Correct, "A second result cannot overwrite a final answer");
            round.Next();
        }
        Check(round.State == Phase.Completed, "The stage ends instead of entering kana diagnostics");
        round.Start(200);
        round.Next();
        Check(round.State == Phase.Completed, "Completion remains until replay");
        round.Restart();
        Check(round.State == Phase.Ready && round.RoundNumber == 1, "Replay starts at the first step");

        var sequence = new RecitationRound(new RecitationRound.Stage
        {
            rounds = new[] { new RecitationRound.StageRound
            {
                timeLimitSeconds = 8,
                cues = new[] { new RecitationRound.Cue { reading = "なむ" }, new RecitationRound.Cue { reading = "ぶつ" } }
            } }
        });
        foreach (string answer in new[] { "ぶつ なむ", "なむ", "なむ ぶつ ぶつ", "[unk]" })
        {
            sequence.Restart();
            sequence.Start(0);
            sequence.Submit(answer, 1);
            Check(sequence.State == Phase.Incorrect, "Reject wrong order, missing, duplicate and unknown readings");
            sequence.Next();
        }
        sequence.Restart();
        sequence.Start(0);
        sequence.Submit(" なむ\tぶつ\n", 1);
        Check(sequence.State == Phase.Correct, "Whitespace from the recognizer is ignored");
        try
        {
            _ = new RecitationRound(new RecitationRound.Stage { rounds = new[] { new RecitationRound.StageRound() } });
            throw new Exception("Invalid stage was accepted");
        }
        catch (ArgumentException) { checks++; }

        var diagnostic = new RecitationRound();
        for (int i = 0; i < 200; i++)
        {
            _ = diagnostic.Prompt;
            _ = diagnostic.Hint;
            _ = diagnostic.Grammar;
            diagnostic.Next();
        }
        Check(!diagnostic.HasStage, "The original diagnostic mode remains available");
        CheckScoring(stage);
        foreach (string name in new[] { "Stage02.json", "Stage03.json" })
        {
            var extra = JsonSerializer.Deserialize<RecitationRound.Stage>(
                File.ReadAllText(Path.Combine(AppContext.BaseDirectory, name)),
                new JsonSerializerOptions { IncludeFields = true });
            Check(!string.IsNullOrWhiteSpace(extra.title) && !string.IsNullOrWhiteSpace(extra.difficulty),
                "Selectable stages have titles and difficulty");
            var play = new RecitationRound(extra);
            Check(play.RightToLeft == (name == "Stage02.json"), "Only stage two is read right to left");
            foreach (var step in extra.rounds)
            {
                if (play.RightToLeft)
                {
                    string display = string.Join(" ", step.cues.Select(c => c.reading));
                    Check(play.Prompt == display, "Right-to-left mode preserves visual tile order");
                    Check(play.Answer == string.Concat(step.cues.Reverse().Select(c => c.reading)),
                        "Right-to-left answer reverses chunks without reversing letters");
                    var probe = new RecitationRound(new RecitationRound.Stage { rightToLeft = true, rounds = new[] { step } });
                    probe.Start(100);
                    probe.Submit(display, 101);
                    Check(probe.State == Phase.Incorrect, "Right-to-left mode rejects left-to-right answers");
                    probe.Next();
                    Check(probe.State == Phase.Completed, "Wrong direction completes the judged question");
                }
                Check(step.cues.All(c => learned.Contains(c.reading)), "Advanced stages use introduced vocabulary");
                Check(play.Remaining(100) == step.timeLimitSeconds, "Stage sets the answer duration");
                play.Start(100);
                play.Submit(play.Answer, 101);
                play.Next();
            }
            Check(play.State == Phase.Completed, "Each additional stage can be cleared");
            Check(play.Grade == "S", "All correct answers earn S");
            Check(play.ClearedRounds == extra.rounds.Length, "Every completed step is counted once");
        }
        foreach (var expected in new[] { (4, "S"), (3, "A"), (2, "B"), (1, "C"), (0, "C") })
        {
            var play = new RecitationRound(new RecitationRound.Stage { rounds = stage.rounds.Take(4).ToArray() });
            for (int i = 0; i < 4; i++)
            {
                play.Start(0);
                if (i < expected.Item1) play.Submit(play.Answer, 1);
                else if (i % 2 == 0) play.Submit("[unk]", 1);
                else play.Tick(8);
                int failures = play.Failures;
                play.Submit(play.Answer, 9);
                play.Tick(10);
                Check(play.Failures == failures, "Judgement cannot be counted twice");
                play.Next();
            }
            Check(play.State == Phase.Completed && play.Grade == expected.Item2, "Grade follows accuracy thresholds");
            Check(play.ClearedRounds + play.Failures == 4 && play.Accuracy == expected.Item1 * 25,
                "Each question has exactly one judgement including timeout");
            if (expected.Item1 == 0) Check(play.Score == 0 && play.Combo == 0, "All failures complete with zero points");
        }
        var interrupted = new RecitationRound(stage);
        interrupted.Start(0);
        interrupted.Submit(interrupted.Answer, 1);
        interrupted.Next();
        interrupted.Start(10);
        interrupted.Reset();
        Check(interrupted.State == Phase.Ready && interrupted.RoundNumber == 2 && interrupted.Score == 1000 &&
            interrupted.Combo == 1 && interrupted.Failures == 0, "Recording interruption preserves results and retries unjudged question");
        Console.WriteLine($"PASS: {checks} checks");
    }
}
