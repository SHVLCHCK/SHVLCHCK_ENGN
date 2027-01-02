// 270102_code
// 270102_documentation
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The example of the guide for a JPG picture that lives.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class LivingPictureGameTests : IDisposable
{
    private readonly GuideGameData folder = new("living-pictures");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TwoPicturesLiveAndAreNotInStep()
    {
        SavedPicture.AssertLooksLike("LivingPictures.png", Draw(isCalm: false, steps: 90));
    }

    [Fact]
    public void ACalmPictureHasOnlyItsGlow()
    {
        SavedPicture.AssertLooksLike("CalmPictures.png", Draw(isCalm: true, steps: 90));
    }

    private Image Draw(bool isCalm, int steps)
    {
        return SavedPicture.Draw(() =>
        {
            using HeadlessGame<LivingPictureGame> game = HeadlessGame.Start(
                start => new LivingPictureGame(start) { IsCalm = isCalm }, data: folder.Data, screenSize: new(840, 420), canTakeScreenshots: true);
            game.Play($"wait {steps} steps");
            return game.TakeScreenshot();
        });
    }
}
