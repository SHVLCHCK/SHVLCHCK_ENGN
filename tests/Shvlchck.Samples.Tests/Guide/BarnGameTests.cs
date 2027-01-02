// 270101_code
// 270101_documentation
using System.Text.Json.Nodes;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Plays the example of the guide for a battle with pictures, and compares how it looks.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class BarnGameTests : IDisposable
{
    private readonly GuideGameData folder = new("barn-game");

    public BarnGameTests()
    {
        folder.AddPictures("village-ground", "wooden-fence", "apple-tree", "smith", "beekeeper", "rat");
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheBattleLooksLikeTheSavedPicture()
    {
        Image picture = SavedPicture.Draw(() =>
        {
            using HeadlessGame<BarnGame> game = Start();
            game.Play("press next-person\nwait 10 steps");
            return game.TakeScreenshot();
        });

        SavedPicture.AssertLooksLike("BarnBattle.png", picture);
    }

    [Fact]
    public void TheBattleGoesOnUntilItsEnd()
    {
        _ = SavedPicture.Draw(() =>
        {
            using HeadlessGame<BarnGame> game = Start();

            for (int turn = 0; turn < 300 && GetEnd(game) == "none"; turn++)
            {
                game.Play("press end-turn\nwait 30 steps");
            }

            Assert.NotEqual("none", GetEnd(game));
            return game.TakeScreenshot();
        });
    }

    [Fact]
    public void TheLineBelowSaysWhoIsChosen()
    {
        _ = SavedPicture.Draw(() =>
        {
            using HeadlessGame<BarnGame> game = Start();
            game.Play("press next-person\nwait 1 step");
            Assert.Matches("^(Smith|Beekeeper): ", (string)Read(game)["choice"]!);
            Assert.Equal("Keep the rats out.   Round 1 of 4.   Your turn", (string)Read(game)["top"]!);
            return game.TakeScreenshot();
        });
    }

    private HeadlessGame<BarnGame> Start()
    {
        return HeadlessGame.Start(start => new BarnGame(start), data: folder.Data, screenSize: new(640, 360), canTakeScreenshots: true);
    }

    private static string GetEnd(HeadlessGame<BarnGame> game)
    {
        return (string)Read(game)["battle"]!["end"]!;
    }

    private static JsonNode Read(HeadlessGame<BarnGame> game)
    {
        return JsonNode.Parse(game.GetState().ToJson())!;
    }
}
