// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Races.Tests;

public sealed class RaceSettingsTests
{
    private static readonly string FileText = File.ReadAllText(Path.Combine(TestTrack.DataFolder, "race.json"));

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((RaceSettings.Format.CreateSchema(), "schemas/race.schema.json"));
    }

    [Theory]
    [InlineData("\"playerStartPlace\": 4", "\"playerStartPlace\": 5", "line 9", "4 is the last place")]
    [InlineData("\"name\": \"hard\"", "\"name\": \"easy\"", "line 20", "two levels with the name 'easy'")]
    [InlineData("\"name\": \"Rose\"", "\"name\": \"Red\"", "line 25", "The name 'Red' is there twice")]
    [InlineData("\"name\": \"Ruby\"", "\"name\": \"You\"", "line 24", "The name 'You' is there twice")]
    public void WhatDoesNotFitTogetherIsRefusedWithItsLine(string oldText, string newText, string line, string expected)
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => LoadText(FileText.Replace(oldText, newText, StringComparison.Ordinal)));

        Assert.Equal("SHV37001", exception.Code);
        Assert.Contains("race.json, " + line, exception.Message, StringComparison.Ordinal);
        Assert.Contains(expected, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ARaceWithoutLevelsIsRefused()
    {
        RaceSettings settings = RaceLab.UsualSettings with { Levels = [] };
        Assert.Contains("'levels' is empty", Assert.Throws<ArgumentException>(settings.ThrowIfWrong).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnknownLevelNamesThoseThatThereAre()
    {
        string message = Assert.Throws<ArgumentException>(() => new RaceLab("meadow-loop", level: "impossible")).Message;
        Assert.Contains("'easy', 'medium', 'hard'", message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnknownStartPointIsNamed()
    {
        TestTrack track = TestTrack.All["meadow-loop"];
        ShvlchckException exception = Assert.Throws<ShvlchckException>(
            () => TestTrack.CreateTrack(track.Track.Land, track.Settings with { StartPoint = "nowhere" }));
        Assert.Equal("SHV37001", exception.Code);
        Assert.Contains("'nowhere'", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>The limits are written down for the schema and for settings made in code. Both must be the same.</summary>
    [Fact]
    public void TheLimitsInCodeAreThoseOfTheSchema()
    {
        RaceSettings settings = RaceLab.UsualSettings;
        SettingsLimits.AssertSameAsInAFile(settings.Rules, rules => rules.ThrowIfWrong());
        SettingsLimits.AssertSameAsInAFile(settings.Habits, habits => habits.ThrowIfWrong());
        SettingsLimits.AssertSameAsInAFile(settings.Levels[0], level => level.ThrowIfWrong());
        SettingsLimits.AssertSameAsInAFile(settings.Drivers[0], driver => driver.ThrowIfWrong());
        SettingsLimits.AssertSameAsInAFile(
            new CatchUpSettings { FullDistance = 120f, Slower = 0.1f, Faster = 0.1f }, catchUp => catchUp.ThrowIfWrong());
        SettingsLimits.AssertSameAsInAFile(TestTrack.All["old-town"].Settings, track => track.ThrowIfWrong());
    }

    private static RaceSettings LoadText(string text)
    {
        string folder = Directory.CreateTempSubdirectory("shvlchck-race-").FullName;

        try
        {
            File.WriteAllText(Path.Combine(folder, "race.json"), text);
            using GameData data = GameData.OpenFolder(folder);
            return RaceSettings.Load(data, "race.json");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
