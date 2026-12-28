// 261228_code
// 261228_documentation
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Scenes;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Plays the example of the guide with a scene and two large figures, in a game seen from above, without voices and without art files.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class MarketGameTests : IDisposable
{
    private const string WalkToTheSmith = "hold move-right for 30 steps\npress use\n";

    private readonly GuideGameData folder = new("market-game");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void ASceneBeginsBesideTheSmithAndTheGameRemembersHowItEnded()
    {
        using HeadlessGame<MarketGame> game = Start();
        game.Play("press use");
        Assert.Null(Read(game)["scene"]);

        game.Play(WalkToTheSmith + "wait 60 steps");
        Assert.Equal("Smith", (string?)Read(game)["scene"]!["who"]);
        Assert.Equal("glad", (string?)Read(game)["scene"]!["smithFeels"]);

        ReadToTheChoice(game);
        Assert.Equal("sad", (string?)Read(game)["scene"]!["smithFeels"]);
        game.Play("press use\nwait 60 steps");
        Assert.Contains("girl", (string?)Read(game)["scene"]!["stage"]);
        game.Play("press use\nwait 30 steps");
        Assert.Null(Read(game)["scene"]);
        Assert.True((bool)Read(game)["hasBucket"]!);

        game.Play("press use\nwait 60 steps");
        Assert.Contains("lost its bottom", game.GetState().ToJson(), StringComparison.Ordinal);
    }

    [Fact]
    public void TheLastChoiceCanBeTakenBack()
    {
        using HeadlessGame<MarketGame> game = Start();
        game.Play(WalkToTheSmith + "wait 60 steps");
        ReadToTheChoice(game);
        game.Play("press use\nwait 10 steps\npress go-back\nwait 30 steps\npress move-down\npress use\nwait 5 steps");

        Assert.Null(Read(game)["scene"]);
        Assert.False((bool)Read(game)["hasBucket"]!);
    }

    [Fact]
    public void EveryWayThroughTheSceneEnds()
    {
        StorySettings settings = new()
        {
            Cast = new Dictionary<string, SceneCastMember> { ["girl"] = new("Girl", StageSpot.Left), ["smith"] = new("Smith", StageSpot.Right) },
            Looks = [new SceneLook(folder.Data.Read("market.json", MarketFile.Format).Box)],
        };
        Story story = Story.Load(folder.Data, "story.json", settings, SceneFormat.Create(MarketJson.Default.SceneFile));

        // The second set of facts is that of a player who has the bucket already.
        StoryReport report = StoryExplorer.Explore(story, startingFacts: [["has-bucket"]]);

        Assert.True(report.Mistakes.Count == 0, string.Join(Environment.NewLine, report.Mistakes));
    }

    [Fact]
    public void TheMarketLooksLikeTheSavedPicture()
    {
        Image picture = SavedPicture.Draw(() =>
        {
            using HeadlessGame<MarketGame> game = Start(canTakeScreenshots: true);
            game.Play(WalkToTheSmith + "wait 120 steps");
            return game.TakeScreenshot();
        });

        SavedPicture.AssertLooksLike("Market.png", picture);
    }

    private static void ReadToTheChoice(HeadlessGame<MarketGame> game)
    {
        for (int press = 0; press < 10 && Read(game)["scene"]!["choices"]!.AsArray().Count == 0; press++)
        {
            game.Play("press use\nwait 30 steps");
        }

        Assert.NotEmpty(Read(game)["scene"]!["choices"]!.AsArray());
    }

    private HeadlessGame<MarketGame> Start(bool canTakeScreenshots = false)
    {
        return HeadlessGame.Start(start => new MarketGame(start), canTakeScreenshots: canTakeScreenshots, data: folder.Data);
    }

    private static JsonNode Read(HeadlessGame<MarketGame> game)
    {
        return JsonNode.Parse(game.GetState().ToJson())!;
    }
}
