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

    private static void Main()
    {
        var stage = JsonSerializer.Deserialize<RecitationRound.Stage>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Stage01.json")),
            new JsonSerializerOptions { IncludeFields = true });
        var round = new RecitationRound(stage);
        Check(round.RoundCount == 8, "The tutorial has eight steps");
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

        for (int i = 0; i < stage.rounds.Length; i++)
        {
            Check(round.RoundNumber == i + 1, "Success advances exactly one step");
            var candidates = JsonSerializer.Deserialize<string[]>(round.Grammar);
            Check(candidates.Contains("[unk]") && stage.rounds[i].cues.All(c => candidates.Contains(c.reading)),
                "Grammar contains the displayed readings and unknown speech");
            round.Start(100);
            round.Submit(round.Prompt, 101);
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
        Console.WriteLine($"PASS: {checks} checks");
    }
}
