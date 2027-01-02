// 270101_code
// 270101_documentation
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Plays the example of the guide for pictures from the library.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class FarmGameTests
{
    [Fact]
    public void TheFarmLooksLikeTheSavedPicture()
    {
        using GuideGameData folder = new("farm-game");
        folder.AddPictures("village-ground", "red-house", "wooden-fence", "apple-tree", "child");

        Image picture = SavedPicture.Draw(() =>
        {
            using HeadlessGame<FarmGame> game = HeadlessGame.Start(
                start => new FarmGame(start), data: folder.Data, screenSize: new(640, 384), canTakeScreenshots: true);
            game.Play("wait 10 steps");
            return game.TakeScreenshot();
        });

        SavedPicture.AssertLooksLike("Farm.png", picture);
    }
}
