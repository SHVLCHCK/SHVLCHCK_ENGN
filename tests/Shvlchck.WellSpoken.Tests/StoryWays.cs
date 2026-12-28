// 261227_code
// 261227_documentation
using Shvlchck.Conversations;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Telling;
using Shvlchck.Voices;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>One way through the whole story.</summary>
/// <param name="Answers">The part of each choice and what was chosen there, such as <c>"spoon: tell-grandmother"</c>.</param>
/// <param name="Facts">All facts at the end.</param>
/// <param name="Ending">The name of the ending.</param>
/// <param name="Words">How many words were read, without the choices.</param>
/// <param name="Seconds">How long it takes for somebody who lets the story go on by itself.</param>
/// <param name="LongestSecondsWithoutChoice">The longest time between two choices.</param>
/// <param name="PartAfterLongest">The part where that time ends.</param>
internal sealed record StoryWay(
    IReadOnlyList<string> Answers,
    IReadOnlySet<string> Facts,
    string Ending,
    int Words,
    float Seconds,
    float LongestSecondsWithoutChoice,
    string PartAfterLongest);

/// <summary>
/// Reads the real story in every single way and measures each. Unlike <see cref="StoryExplorer"/> it never leaves out a way that is like
/// another one, so only the choices that can matter are varied: the sentences in the last jar are always the first ones.
/// </summary>
internal static class StoryWays
{
    private const string LastJarScene = "story/the-last-jar.json";

    private static readonly GameFiles Files = TestFiles.Game;
    private static readonly Dictionary<ScenePart, (int Words, float Seconds)> Measured = [];

    public static IReadOnlyList<StoryWay> All { get; } = ReadAll();

    public static int CountWords(string text)
    {
        return text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
    }

    private static List<StoryWay> ReadAll()
    {
        List<StoryWay> ways = [];
        Stack<Reading> unread = new();
        unread.Push(new Reading(Files.Story.FirstScene, null, [], [], 0, 0f, 0f, 0f, ""));

        while (unread.TryPop(out Reading? reading))
        {
            Read(reading, ways, unread);
        }

        return ways;
    }

    private static void Read(Reading reading, List<StoryWay> ways, Stack<Reading> unread)
    {
        SceneFile scene = Files.Story.Scenes[reading.Scene].File;
        HashSet<string> facts = [.. reading.Facts];
        string partName = reading.Part ?? scene.Beginnings.First(way => IsOpen(way.Needs, way.Unless, facts)).GoTo;
        ScenePart part = scene.Parts[partName];

        foreach (string fact in part.Sets ?? [])
        {
            StoryFacts.Add(facts, fact, Files.Story.Rules);
        }

        (int words, float seconds) = Measure(part);
        float sinceChoice = reading.SecondsSinceChoice + seconds;
        Reading read = reading with
        {
            Facts = facts,
            Words = reading.Words + words,
            Seconds = reading.Seconds + seconds,
            SecondsSinceChoice = sinceChoice,
            Longest = Math.Max(reading.Longest, sinceChoice),
            LongestUntil = sinceChoice > reading.Longest ? partName : reading.LongestUntil,
        };

        if (part.Choices is { Count: > 0 } choices)
        {
            IEnumerable<ConversationChoice> open = choices.Where(choice => IsOpen(choice.Needs, choice.Unless, facts));

            foreach (ConversationChoice choice in reading.Scene == LastJarScene ? open.Take(1) : open)
            {
                GoOn(
                    read with { Answers = [.. read.Answers, $"{partName}: {choice.GoTo}"], SecondsSinceChoice = 0f }, scene, choice.GoTo, ways, unread);
            }

            return;
        }

        GoOn(read, scene, part.GoTo ?? part.Ways!.First(way => IsOpen(way.Needs, way.Unless, facts)).GoTo, ways, unread);
    }

    private static void GoOn(Reading read, SceneFile scene, string goal, List<StoryWay> ways, Stack<Reading> unread)
    {
        if (goal != ConversationFile.End)
        {
            unread.Push(read with { Part = goal });
        }
        else if (scene.Next is IReadOnlyList<SceneWay> next)
        {
            unread.Push(read with { Scene = next.First(way => way.IsOpen(read.Facts)).Scene, Part = null });
        }
        else
        {
            ways.Add(new StoryWay(read.Answers, read.Facts, scene.Ending!, read.Words, read.Seconds, read.Longest, read.LongestUntil));
        }
    }

    private static bool IsOpen(IReadOnlyList<string>? needs, IReadOnlyList<string>? unless, HashSet<string> facts)
    {
        return (needs?.All(facts.Contains) ?? true) && !(unless?.Any(facts.Contains) ?? false);
    }

    private static (int Words, float Seconds) Measure(ScenePart part)
    {
        if (!Measured.TryGetValue(part, out (int, float) measured))
        {
            measured = (part.Lines.Sum(line => CountWords(line.Says)), part.Lines.Sum(MeasureSeconds));
            Measured.Add(part, measured);
        }

        return measured;
    }

    /// <summary>Measures the directions, the voice or the silent words, and the rest before the story goes on by itself.</summary>
    private static float MeasureSeconds(SceneLine line)
    {
        float directions = (line.Before ?? []).Sum(direction => direction.Wait ?? 0f);
        SelfReadingStyle rules = Files.Reading.SelfReading;
        float words = (line.Voice ?? line.Who) is string voice
            ? Files.Bank.MeasureSeconds(voice, line.Says, line.Feeling is string name ? Files.Feelings.Feelings[name] : null)
            : line.Says.Length * ((1f / Files.Reading.Box.Typing.LettersPerSecond) + rules.SecondsPerSilentLetter);
        return directions + words + rules.SecondsAfterLine;
    }

    private sealed record Reading(
        string Scene,
        string? Part,
        IReadOnlyList<string> Answers,
        HashSet<string> Facts,
        int Words,
        float Seconds,
        float SecondsSinceChoice,
        float Longest,
        string LongestUntil);
}
