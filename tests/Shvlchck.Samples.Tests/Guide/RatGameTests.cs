// 270101_code
// 270101_documentation
using System.Text.Json.Nodes;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Plays the example of the guide for a fight that is seen from above, and compares how it looks.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class RatGameTests : IDisposable
{
    private readonly GuideGameData folder = new("rat-game");

    public RatGameTests()
    {
        folder.AddPictures("village-ground", "wooden-fence", "apple-tree", "barrel", "smith", "rat", "toad", "boar");
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheFightLooksLikeTheSavedPicture()
    {
        Image picture = SavedPicture.Draw(() =>
        {
            using HeadlessGame<RatGame> game = Start(canTakeScreenshots: true);
            game.Play("wait 50 steps");
            return game.TakeScreenshot();
        });

        SavedPicture.AssertLooksLike("RatFight.png", picture);
    }

    /// <summary>A movement that is missing in a picture would stop the game here.</summary>
    [Fact]
    public void EveryMoveHasAPictureAlsoAfterTheFightBeganAgain()
    {
        _ = SavedPicture.Draw(() =>
        {
            using HeadlessGame<RatGame> game = Start(canTakeScreenshots: true);
            HashSet<int> seenHealth = [];

            for (int turn = 0; turn < 400 && (int)Read(game)["fight"]! < 3; turn++)
            {
                game.Play("hold move-left for 4 steps\npress swing\nwait 20 steps\nhold move-right for 4 steps\npress swing\nwait 20 steps");
                seenHealth.Add((int)Read(game)["health"]!);
                _ = game.TakeScreenshot();
            }

            Assert.Equal(3, (int)Read(game)["fight"]!);
            Assert.True(seenHealth.Count > 2);
            return game.TakeScreenshot();
        });
    }

    private HeadlessGame<RatGame> Start(bool canTakeScreenshots)
    {
        return HeadlessGame.Start(
            start => new RatGame(start), seed: 3, data: folder.Data, screenSize: new(640, 360), canTakeScreenshots: canTakeScreenshots);
    }

    private static JsonNode Read(HeadlessGame<RatGame> game)
    {
        return JsonNode.Parse(game.GetState().ToJson())!;
    }
}
