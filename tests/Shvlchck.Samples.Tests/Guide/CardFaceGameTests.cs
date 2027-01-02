// 270102_code
// 270102_documentation
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The example of the guide for a card whose face is put together from a data file.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class CardFaceGameTests : IDisposable
{
    private readonly GuideGameData folder = new(["living-pictures", "card-faces"]);

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void ACardShowsItsPictureItsTextsAndACheaperCost()
    {
        SavedPicture.AssertLooksLike("CardFace.png", Draw("move mouse to 210 280\nwait 30 steps"));
    }

    [Fact]
    public void ACardTurnsTowardTheMouse()
    {
        SavedPicture.AssertLooksLike("CardFaceLeaning.png", Draw("move mouse to 380 110\nwait 30 steps"));
    }

    private Image Draw(string script)
    {
        return SavedPicture.Draw(() =>
        {
            using HeadlessGame<CardFaceGame> game = HeadlessGame.Start(
                start => new CardFaceGame(start), data: folder.Data, screenSize: new(420, 560), canTakeScreenshots: true);
            game.Play(script);
            return game.TakeScreenshot();
        });
    }
}
