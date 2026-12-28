// 261228_code
// 261228_documentation
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Scenes;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>Every way through the real story, but not those that differ only in the sentences in the last jar. There it is always the first one.</summary>
internal static class TestWays
{
    private const string LastJarScene = "story/the-last-jar.json";

    public static IReadOnlyList<StoryWay> All { get; } = StoryWays.ReadAll(
        TestFiles.Game.Story, new StoryWaysSettings { MeasureSeconds = MeasureSeconds, ScenesWithOneAnswer = [LastJarScene] });

    /// <summary>Measures the directions, the voice or the silent words, and the rest before the story goes on by itself.</summary>
    private static float MeasureSeconds(StoryLine line)
    {
        GameFiles files = TestFiles.Game;
        float directions = line.Directions.Sum(direction => direction.Wait ?? 0f);
        SelfReadingStyle rules = files.Reading.SelfReading;
        float words = (line.Voice ?? line.Who) is string voice
            ? files.Bank.MeasureSeconds(voice, line.Says, line.Feeling is string name ? files.Feelings.Feelings[name] : null)
            : line.Says.Length * ((1f / files.Reading.Box.Typing.LettersPerSecond) + rules.SecondsPerSilentLetter);
        return directions + words + rules.SecondsAfterLine;
    }
}
