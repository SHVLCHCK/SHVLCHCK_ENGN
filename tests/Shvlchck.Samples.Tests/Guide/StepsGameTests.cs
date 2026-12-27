// 261227_code
// 261227_documentation
using System.Numerics;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Plays the example of the guide for games in which everybody stands on tiles.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class StepsGameTests : IDisposable
{
    private readonly GuideGameData folder = new("steps-game");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheWalkerGoesWhereThePlayerPoints()
    {
        using HeadlessGame<StepsGame> game = Start();
        game.Play("press move-right\npress move-up\npress move-up");
        Assert.Equal("4,4", (string)Read(game)["pointer"]!);
        Assert.Equal(3, (int)Read(game)["stepsToPointer"]!);

        game.Play("press go");

        Assert.Equal("4,4", (string)Read(game)["walker"]!);
    }

    [Fact]
    public void NobodyGoesFartherThanTheirSteps()
    {
        using HeadlessGame<StepsGame> game = Start();
        game.Play("hold move-right for 90 steps\npress go");

        Assert.Equal("3,2", (string)Read(game)["walker"]!);
        Assert.Equal(-1, (int)Read(game)["stepsToPointer"]!);
    }

    [Fact]
    public void WhoeverPointsWithTheMouseFindsTheTileBelowIt()
    {
        using HeadlessGame<StepsGame> game = Start();

        // It counts as used once it moves from one place to another. The picture shows 16 by 9 tiles from the lower left corner of the map.
        game.Play("move mouse to 200 200\nwait 1 step\nmove mouse to 40 460\nwait 1 step");

        Assert.Equal("0,3", (string)Read(game)["pointer"]!);
    }

    [Fact]
    public void TheViewGoesWithTheKeysAndStopsAtTheEdge()
    {
        using HeadlessGame<StepsGame> game = Start();
        game.Play("hold view-right for 200 steps");

        Assert.Equal(24f - 8f, (float)Read(game)["view"]!["x"]!, 0.001f);
    }

    [Fact]
    public void AMapWithARowThatIsTooShortIsRefused()
    {
        string path = Path.Combine(folder.FolderPath, StepsFile.FileName);
        File.WriteAllText(path, File.ReadAllText(path).Replace("\"#......#...............#\"", "\"#......#\"", StringComparison.Ordinal));

        Assert.Equal("STEPS1", Assert.Throws<ShvlchckException>(() => Start()).Code);
    }

    [Fact]
    public void TheMapLooksLikeTheSavedPicture()
    {
        Image picture = SavedPicture.Draw(() =>
        {
            using HeadlessGame<StepsGame> game = Start(canTakeScreenshots: true);
            game.Play("press move-right\npress move-up\npress move-up\npress move-up\npress go\nhold move-right for 34 steps\npress move-down");
            return game.TakeScreenshot();
        });

        SavedPicture.AssertLooksLike("Steps.png", picture);
    }

    private HeadlessGame<StepsGame> Start(bool canTakeScreenshots = false)
    {
        return HeadlessGame.Start(start => new StepsGame(start), canTakeScreenshots: canTakeScreenshots, data: folder.Data);
    }

    private static JsonNode Read(HeadlessGame<StepsGame> game)
    {
        return JsonNode.Parse(game.GetState().ToJson())!;
    }
}
