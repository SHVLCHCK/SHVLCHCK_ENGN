// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Roadworks;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Scenery;

namespace Shvlchck.Roadworks.Tests;

/// <summary>Mistakes that no schema finds must still say which file and which value to correct.</summary>
public sealed class DataMistakeTests
{
    [Theory]
    [InlineData("car.json", "\"slidingSlip\": 0.5", "\"slidingSlip\": 0.1", "'tires.slidingSlip'")]
    [InlineData("car.json", "\"shiftDownAt\": 0.6", "\"shiftDownAt\": 0.9", "'engine.shiftDownAt'")]
    [InlineData("car.json", "\"topSpeed\": 25", "\"topSpeed\": 12", "'engine.gears[1].topSpeed'")]
    public void TwoValuesThatDoNotFitTogetherAreRefused(string fileName, string oldText, string newText, string expected)
    {
        using TemporaryGameFolder folder = new();
        folder.Replace(fileName, oldText, newText);
        using GameData data = GameData.OpenFolder(folder.Path);

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => GameFiles.Read(data));

        Assert.Equal("ROADWORKS1", exception.Code);
        Assert.Contains(fileName, exception.Message, StringComparison.Ordinal);
        Assert.Contains(expected, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ARaceNeedsADriverAndThePlaceOfThePlayer()
    {
        using TemporaryGameFolder folder = new();
        folder.Replace("race.json", "\"playerStartPlace\": 4", "\"playerStartPlace\": 5");
        using GameData data = GameData.OpenFolder(folder.Path);
        Assert.Contains("only 4 places", Assert.Throws<ShvlchckException>(() => GameFiles.Read(data)).Message, StringComparison.Ordinal);

        folder.Replace("race.json", "\"playerStartPlace\": 5", "\"playerStartPlace\": 4");
        string drivers = File.ReadAllText(Path.Combine(folder.Path, "drivers.json"));
        int start = drivers.IndexOf('[', StringComparison.Ordinal) + 1;
        int end = drivers.IndexOf(']', StringComparison.Ordinal);
        File.WriteAllText(Path.Combine(folder.Path, "drivers.json"), drivers.Remove(start, end - start));
        Assert.Contains("'drivers' is empty", Assert.Throws<ShvlchckException>(() => GameFiles.Read(data)).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("tracks/old-town.json", "\"width\": 10, \"radius\": 15", "\"width\": 10, \"radius\": 5", "point 'fountain' is too tight")]
    [InlineData("tracks/meadow-loop.json", "\"after\": \"gate\"", "\"after\": \"nowhere\"", "The start needs a point with the name 'nowhere'")]
    [InlineData("tracks/ridge-road.json", "\"surface\": \"gravel\"", "\"surface\": \"lava\"", "no surface with the name 'lava'")]
    [InlineData("tracks/old-town.json", "\"sky\": \"market-day\"", "\"sky\": \"midnight\"", "no sky with the name 'midnight'")]
    [InlineData("tracks/old-town.json", "\"fence\": \"town-wall\"", "\"fence\": \"river\"", "no fence with the name 'river'")]
    [InlineData("tracks/old-town.json", "\"kind\": \"steeple\"", "\"kind\": \"rocket\"", "no kind of thing with the name 'rocket'")]
    [InlineData("tracks/meadow-loop.json", "\"to\": \"poplars\"", "\"to\": \"nowhere\"", "no point of the road with the name 'nowhere'")]
    [InlineData("tracks/meadow-loop.json", "\"kinds\": [ \"hay-bale\" ]", "\"kinds\": []", "an empty list of kinds")]
    [InlineData("tracks.json", "tracks/ridge-road.json", "tracks/meadow-loop.json", "more than once")]
    [InlineData("roads.json", "\"fenceSurface\": \"concrete\"", "\"fenceSurface\": \"lava\"", "no surface with the name 'lava'")]
    [InlineData("menus.json", "\"text\": \"Back\", \"action\": \"back\"", "\"text\": \"Back\", \"action\": \"startTrack\"", "Use 'race' or 'timeTrial'")]
    public void AMistakeInATrackIsFoundWhenTheGameStarts(string fileName, string oldText, string newText, string expected)
    {
        using TemporaryGameFolder folder = new();
        folder.Replace(fileName, oldText, newText);
        using GameData data = GameData.OpenFolder(folder.Path);

        ShvlchckException exception = Assert.Throws<ShvlchckException>(
            () => HeadlessGame.Start(start => new RoadworksGame(start), data: data).Dispose());

        Assert.Equal("ROADWORKS1", exception.Code);
        Assert.Contains(fileName, exception.Message, StringComparison.Ordinal);
        Assert.Contains(expected, exception.Message, StringComparison.Ordinal);
    }

    /// <summary>Only building the track shows this mistake, so it appears when the track is chosen.</summary>
    [Fact]
    public void AThingOnTheRoadIsRefused()
    {
        TrackEntry entry = TestFiles.Game.Tracks[0];
        Vector3 road = TestFiles.CreateTrack(entry).Start.Ground;
        SceneryPlan plan = entry.File.Scenery with { Things = [new SingleThing { Kind = "oak", X = road.X, Z = road.Z }] };

        ShvlchckException exception = Assert.Throws<ShvlchckException>(
            () => _ = TestFiles.CreateTrack(entry with { File = entry.File with { Scenery = plan } }));

        Assert.Equal("ROADWORKS1", exception.Code);
        Assert.Contains("The 'oak' at x", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AllMistakesOfATrackAreInOneMessage()
    {
        using TemporaryGameFolder folder = new();
        folder.Replace("tracks/old-town.json", "\"after\": \"market\"", "\"after\": \"nowhere\"");
        folder.Replace("tracks/old-town.json", "\"width\": 10, \"radius\": 15", "\"width\": 10, \"radius\": 5");
        using GameData data = GameData.OpenFolder(folder.Path);

        string message = Assert.Throws<ShvlchckException>(() => GameFiles.Read(data)).Message;

        Assert.Contains("'fountain' is too tight", message, StringComparison.Ordinal);
        Assert.Contains("The start needs a point", message, StringComparison.Ordinal);
    }

    [Fact]
    public void ACameraWithoutAViewIsRefused()
    {
        using TemporaryGameFolder folder = new();
        File.WriteAllText(Path.Combine(folder.Path, "camera.json"), "{ \"formatVersion\": 1, \"views\": [] }");
        using GameData data = GameData.OpenFolder(folder.Path);

        Assert.Equal("ROADWORKS1", Assert.Throws<ShvlchckException>(() => GameFiles.Read(data)).Code);
    }
}
