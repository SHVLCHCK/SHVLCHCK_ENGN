// 270101_code
// 270101_documentation
using System.Globalization;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Racing.ARace;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Spaces.Tests.Recordings;

/// <summary>Plays recorded runs through the spaces where things move, and compares them with how they went before.</summary>
/// <remarks>
/// They notice when somebody changes physics, cars, jumping, walking or fights by accident. Each run has two files beside this one:
/// its keys in <c>.keys.txt</c>, and how it went in <c>.txt</c>. Every test writes how the run goes now into <c>artifacts/recorded-runs</c>.
/// When a change is right, also one of the data of the space, copy that file over the old one.
/// </remarks>
public sealed class RecordedRunTests
{
    private const int StepsPerLine = 30;

    /// <summary>
    /// How far a number may be off. The recordings have every digit, but nobody knows whether every computer calculates the same last one.
    /// </summary>
    private const double Tolerance = 0.01;

    /// <summary>The runs that were played already, because most tests only look at one.</summary>
    private static readonly Dictionary<string, List<string>> PlayedRuns = [];

    private static readonly string Folder = Path.Combine(SavedSchema.FindRepository(), "tests/Shvlchck.Spaces.Tests/Recordings");

    /// <summary>The spaces with a recording. The name of its files is that of the space, with a dot for the slash.</summary>
    public static TheoryData<string> Spaces =>
    [
        "moving/run-and-jump", "moving/from-above", "physics/balls-and-platforms", "physics/floating",
        "racing/driving", "racing/a-race", "fights/from-above", "fights/from-the-side",
    ];

    [Theory]
    [MemberData(nameof(Spaces))]
    public void ARunGoesTheWayItDidWhenItWasRecorded(string space)
    {
        string[] now = [.. GetRun(space).Where((_, index) => (index + 1) % StepsPerLine == 0)];
        string path = Path.Combine(SavedSchema.FindRepository(), "artifacts/recorded-runs", $"{NameFile(space)}.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, string.Join('\n', now) + "\n");

        string[] recorded = File.ReadAllLines(Path.Combine(Folder, $"{NameFile(space)}.txt"));

        for (int line = 0; line < Math.Min(recorded.Length, now.Length); line++)
        {
            Assert.True(
                IsSame(recorded[line], now[line]),
                $"""
                The run through '{space}' goes another way than it did when it was recorded. Was the change meant? Then copy {path} over the old file.
                Recorded: {recorded[line]}
                Now:      {now[line]}
                """);
        }

        Assert.Equal(recorded.Length, now.Length);
    }

    [Theory]
    [MemberData(nameof(Spaces))]
    public void EveryStepIsExactlyTheSameEachTime(string space)
    {
        Assert.Equal(GetRun(space), Play(space));
    }

    /// <summary>A recording that misses something says nothing about it.</summary>
    [Theory]
    [InlineData("moving/run-and-jump", "on the ground", "in the air")]
    [InlineData("physics/balls-and-platforms", "ground", "ball", "bumper", "platform")]
    [InlineData("racing/driving", "gear 2", "gear 3", "beside the road")]
    [InlineData("fights/from-above", "sword", "arrow", "fireball", "lightning", "red-sword", "beaten 1", "health 5")]
    [InlineData("fights/from-the-side", "sword", "arrow", "fireball", "red-shot", "beaten 1", "health 5", "in the air")]
    public void ARunUsesWhatTheSpaceHas(string space, params string[] parts)
    {
        List<string> steps = GetRun(space);

        Assert.All(parts, part => Assert.Contains(steps, step => step.Contains($" {part}", StringComparison.Ordinal)));
    }

    private static List<string> GetRun(string space)
    {
        if (!PlayedRuns.TryGetValue(space, out List<string>? steps))
        {
            steps = Play(space);
            PlayedRuns.Add(space, steps);
        }

        return steps;
    }

    /// <returns>What moves in the space after each step, with every digit.</returns>
    private static List<string> Play(string space)
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(space);

        if (game.Game.Space is RaceSpace race)
        {
            race.Race.IsPlayerDrivenByComputer = true;
        }

        List<string> steps = [];
        game.Play(
            File.ReadAllText(Path.Combine(Folder, $"{NameFile(space)}.keys.txt")),
            afterStep: () => steps.Add(
                string.Create(CultureInfo.InvariantCulture, $"step {steps.Count + 1} {RecordedStep.Describe(game.Game.Space!)}")));
        return steps;
    }

    private static string NameFile(string space)
    {
        return space.Replace('/', '.');
    }

    /// <summary>Compares two lines word by word. Words must be equal, and numbers nearly.</summary>
    private static bool IsSame(string recorded, string now)
    {
        string[] recordedWords = recorded.Split(' ');
        string[] words = now.Split(' ');
        return recordedWords.Length == words.Length && recordedWords.Zip(words).All(pair => IsSameWord(pair.First, pair.Second));
    }

    private static bool IsSameWord(string recorded, string now)
    {
        return recorded == now
            || (double.TryParse(recorded, CultureInfo.InvariantCulture, out double recordedNumber)
                && double.TryParse(now, CultureInfo.InvariantCulture, out double number)
                && Math.Abs(recordedNumber - number) <= Tolerance);
    }
}
