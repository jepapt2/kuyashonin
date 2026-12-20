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
        Check(play.Score == 2600 && play.Combo == 1, "Retried steps earn reduced points");
        Check(play.Accuracy == 60, "Accuracy includes failed attempts");
        play.Next();
        while (play.State != Phase.Completed)
        {
            play.Start(0);
            play.Submit(play.Prompt, 1);
            play.Next();
        }
        Check(play.Grade == "A", "Result grade reflects failed attempts");
        Check(play.Score == 13200, "Combo bonus caps at 400 points");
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
        Check(round.RoundNumber == 1 && round.State == Phase.Ready, "Failure retries the same step");
        round.Start(20);
        round.Submit(round.Prompt, 28);
        Check(round.State == Phase.TimedOut, "Answers at the deadline are too late");
        round.Next();
        Check(round.RoundNumber == 1 && round.State == Phase.Ready, "Timeout retries the same step");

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
                    round.Start(100);
                    round.Submit(wrong, 101);
                    Check(round.State == Phase.Incorrect, "Reordered steps reject learned order, omissions and duplicates");
                    round.Next();
                    Check(round.State == Phase.Ready && round.RoundNumber == i + 1,
                        "Reordered step must be passed before progressing");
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
            sequence.Start(0);
            sequence.Submit(answer, 1);
            Check(sequence.State == Phase.Incorrect, "Reject wrong order, missing, duplicate and unknown readings");
            sequence.Next();
        }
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
            foreach (var step in extra.rounds)
            {
                Check(step.cues.All(c => learned.Contains(c.reading)), "Advanced stages use introduced vocabulary");
                Check(play.Remaining(100) == step.timeLimitSeconds, "Stage sets the answer duration");
                play.Start(100);
                play.Submit(play.Prompt, 101);
                play.Next();
            }
            Check(play.State == Phase.Completed && play.Grade == "S", "Each additional stage can be cleared");
            Check(play.ClearedRounds == extra.rounds.Length, "Every completed step is counted once");
        }
        Console.WriteLine($"PASS: {checks} checks");
    }
}
