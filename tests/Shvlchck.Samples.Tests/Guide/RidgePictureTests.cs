// 270101_code
// 270101_documentation
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Looks at the example of the guide for a fight that is seen from the side, with pictures of the library.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class RidgePictureTests : IDisposable
{
    private readonly GuideGameData folder = new(["ridge-game", "ridge-pictures"]);

    public RidgePictureTests()
    {
        folder.AddPictures("side-ground", "far-hills", "side-beetle", "smith");
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheRidgeLooksLikeTheSavedPicture()
    {
        Image picture = SavedPicture.Draw(() =>
        {
            using HeadlessGame<RidgeGame> game = Start();
            game.Play("hold move-right for 30 steps\npress throw\nwait 6 steps");
            return game.TakeScreenshot();
        });

        SavedPicture.AssertLooksLike("RidgeFight.png", picture);
    }

    /// <summary>The beetle beats the hero, and the pictures go on with the next fight.</summary>
    [Fact]
    public void TheHeroCanBeDrivenOffAndBeginAgain()
    {
        _ = SavedPicture.Draw(() =>
        {
            using HeadlessGame<RidgeGame> game = Start();
            game.Play("hold move-right for 50 steps\nhold move-right and jump for 25 steps\nhold move-right for 20 steps");

            for (int look = 0; look < 40; look++)
            {
                game.Play("wait 50 steps");
                _ = game.TakeScreenshot();
            }

            return game.TakeScreenshot();
        });
    }

    private HeadlessGame<RidgeGame> Start()
    {
        return HeadlessGame.Start(start => new RidgeGame(start), data: folder.Data, screenSize: new(640, 360), canTakeScreenshots: true);
    }
}
