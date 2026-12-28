// 261228_code
// 261228_documentation
using Shvlchck.Conversations;

namespace Shvlchck.Scenes;

/// <summary>One way through a whole story.</summary>
public sealed record StoryWay
{
    /// <summary>Gets the part of each choice and the part that was chosen there, such as <c>spoon: tell-grandmother</c>.</summary>
    public required IReadOnlyList<string> Answers { get; init; }

    /// <summary>Gets all facts at the end.</summary>
    public required IReadOnlySet<string> Facts { get; init; }

    /// <summary>Gets the name of the ending.</summary>
    public required string Ending { get; init; }

    /// <summary>Gets how many words were read, without the choices.</summary>
    public required int Words { get; init; }

    /// <summary>Gets how long it takes in seconds, by the measure of the game. The time for choosing is not in it.</summary>
    public required float Seconds { get; init; }

    /// <summary>Gets the longest time in seconds from one choice to the next, or to the beginning or the end.</summary>
    public required float LongestSecondsWithoutChoice { get; init; }

    /// <summary>Gets the part where that time ends.</summary>
    public required string PartAfterLongest { get; init; }
}

/// <summary>What <see cref="StoryWays"/> has to know about a story.</summary>
public sealed record StoryWaysSettings
{
    /// <summary>Gets a measure of how long a line takes in seconds, such as with <c>VoiceBank.MeasureSeconds</c>, or null when nobody asks for times.</summary>
    public Func<StoryLine, float>? MeasureSeconds { get; init; }

    /// <summary>
    /// Gets the names of scenes where only the first open answer of each choice is taken, because the others change nothing that matters. Each
    /// choice that is left out divides the number of ways.
    /// </summary>
    public IReadOnlyCollection<string> ScenesWithOneAnswer { get; init; } = [];

    /// <summary>Gets the facts that the story begins with.</summary>
    public IReadOnlyList<string> StartingFacts { get; init; } = [];

    /// <summary>Gets how many ways there may be. Twenty choices with two answers are already a million.</summary>
    public int MostWays { get; init; } = 100_000;
}

/// <summary>
/// Reads a story in every single way and measures each, for tests that ask how long it is, how often there is something to choose, and which
/// choices lead to which ending.
/// </summary>
/// <remarks>
/// Unlike <see cref="StoryExplorer"/> it never leaves out a way because it is like another one, so it takes longer with each choice. It finds no
/// mistakes: let <see cref="StoryExplorer"/> look for them first. A story in which the player can go around in a circle has endlessly many ways,
/// so it cannot be read here. A circle that closes when a fact is set is no trouble.
/// </remarks>
public sealed class StoryWays
{
    private readonly Story story;
    private readonly StoryWaysSettings settings;
    private readonly List<StoryWay> ways = [];
    private readonly Stack<Reading> unread = new();
    private readonly Dictionary<(string Scene, string Part), (int Words, float Seconds)> measured = [];

    private StoryWays(Story story, StoryWaysSettings settings)
    {
        this.story = story;
        this.settings = settings;
    }

    /// <summary>Reads a story in every way.</summary>
    /// <param name="story">The story.</param>
    /// <param name="settings">How to measure, and what to leave out, or null for the usual settings.</param>
    /// <returns>All ways.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when there are more ways than <see cref="StoryWaysSettings.MostWays"/>, or when a way comes back to a part without any new fact, so
    /// that it could go around forever.
    /// </exception>
    public static IReadOnlyList<StoryWay> ReadAll(Story story, StoryWaysSettings? settings = null)
    {
        ArgumentNullException.ThrowIfNull(story);
        return new StoryWays(story, settings ?? new StoryWaysSettings()).ReadAll();
    }

    /// <summary>Counts the words of a text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>How many words it has.</returns>
    public static int CountWords(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
    }

    private List<StoryWay> ReadAll()
    {
        unread.Push(new Reading(story.FirstScene, null, [], story.CreateFacts(settings.StartingFacts), null, 0, 0f, 0f, 0f, ""));

        while (unread.TryPop(out Reading? reading))
        {
            Read(reading);
        }

        return ways;
    }

    private void Read(Reading reading)
    {
        StoryScene scene = story.Scenes[reading.Scene];
        HashSet<string> facts = new(reading.Facts, StringComparer.Ordinal);
        string partName = reading.Part ?? FindOpen(scene.Conversation.Beginnings, facts).First().GoTo;
        ConversationPart part = scene.Conversation.Parts[partName];

        foreach (string fact in part.Sets ?? [])
        {
            story.AddFact(facts, fact);
        }

        ThrowIfCircle(reading.LastPart, scene.Name, partName, facts.Count);
        (int words, float seconds) = Measure(scene, partName);
        float sinceChoice = reading.SecondsSinceChoice + seconds;
        Reading read = reading with
        {
            Facts = facts,
            LastPart = new PartRead(scene.Name, partName, facts.Count, reading.LastPart),
            Words = reading.Words + words,
            Seconds = reading.Seconds + seconds,
            SecondsSinceChoice = sinceChoice,
            Longest = Math.Max(reading.Longest, sinceChoice),
            LongestUntil = sinceChoice > reading.Longest ? partName : reading.LongestUntil,
        };

        if (part.Choices is not { Count: > 0 } choices)
        {
            GoOn(read, scene, part.GoTo ?? FindOpen(part.Ways!, facts).First().GoTo);
            return;
        }

        int most = settings.ScenesWithOneAnswer.Contains(scene.Name, StringComparer.Ordinal) ? 1 : int.MaxValue;

        foreach (ConversationWay choice in FindOpen(choices, facts).Take(most))
        {
            GoOn(read with { Answers = [.. read.Answers, $"{partName}: {choice.GoTo}"], SecondsSinceChoice = 0f }, scene, choice.GoTo);
        }
    }

    /// <summary>Facts only ever get more. So a part that comes again with as many facts as before has the same ones, and leads to itself forever.</summary>
    private static void ThrowIfCircle(PartRead? last, string scene, string part, int factCount)
    {
        for (PartRead? read = last; read is not null && read.FactCount == factCount; read = read.Before)
        {
            if (read.Part == part && read.Scene == scene)
            {
                throw new InvalidOperationException(
                    $"{scene}: parts.{part}: The story can come back here without any new fact, so it has endlessly many ways. Let a part of the "
                        + "circle set a fact that closes it, or name the scene in 'ScenesWithOneAnswer' when its first answer leads out.");
            }
        }
    }

    private void GoOn(Reading read, StoryScene scene, string goal)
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
            AddWay(read, scene.Ending!);
        }
    }

    private void AddWay(Reading read, string ending)
    {
        if (ways.Count == settings.MostWays)
        {
            throw new InvalidOperationException(
                $"The story has more than {settings.MostWays} ways. Name scenes whose choices do not matter in 'ScenesWithOneAnswer', or allow more "
                    + "with 'MostWays'.");
        }

        ways.Add(new StoryWay
        {
            Answers = read.Answers,
            Facts = read.Facts,
            Ending = ending,
            Words = read.Words,
            Seconds = read.Seconds,
            LongestSecondsWithoutChoice = read.Longest,
            PartAfterLongest = read.LongestUntil,
        });
    }

    private static IEnumerable<ConversationWay> FindOpen(IEnumerable<ConversationWay> all, HashSet<string> facts)
    {
        return all.Where(way => (way.Needs?.All(facts.Contains) ?? true) && !(way.Unless?.Any(facts.Contains) ?? false));
    }

    private (int Words, float Seconds) Measure(StoryScene scene, string part)
    {
        if (!measured.TryGetValue((scene.Name, part), out (int Words, float Seconds) found))
        {
            IReadOnlyList<StoryLine> lines = scene.GetLines(part);
            found = (lines.Sum(line => CountWords(line.Says)), lines.Sum(line => settings.MeasureSeconds?.Invoke(line) ?? 0f));
            measured.Add((scene.Name, part), found);
        }

        return found;
    }

    /// <summary>A part on the way, with how many facts there were after it, and the part before it. Ways that part later share what they have in common.</summary>
    private sealed record PartRead(string Scene, string Part, int FactCount, PartRead? Before);

    private sealed record Reading(
        string Scene,
        string? Part,
        IReadOnlyList<string> Answers,
        HashSet<string> Facts,
        PartRead? LastPart,
        int Words,
        float Seconds,
        float SecondsSinceChoice,
        float Longest,
        string LongestUntil);
}
