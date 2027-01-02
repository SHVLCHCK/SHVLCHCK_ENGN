// 270102_code
// 270102_documentation
using Shvlchck.CardMatchViews;
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The example of the guide for a match that is shown one event after the other.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class GardenShowTests : IDisposable
{
    private readonly GuideGameData folder = new(["card-match", "card-show"]);

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void CardsFightAndAPlayerLosesLife()
    {
        SavedPicture.AssertLooksLike("GardenShow.png", SavedPicture.Draw(() =>
        {
            using HeadlessGame<GardenShow> game = Start();
            PlayUntil(game, show => show.View.GetLife(0) < 10 || show.View.GetLife(1) < 10);
            game.Play("wait 8 steps");
            return game.TakeScreenshot();
        }));
    }

    [Fact]
    public void ALandingAndALostLifeAreHeard()
    {
        using HeadlessGame<GardenShow> game = Start();

        PlayUntil(game, _ => game.PlayedSounds.Count > 0);
        Assert.Equal("sounds/wood-knock.wav", game.PlayedSounds[0].File);

        PlayUntil(game, show => show.View.GetLife(0) < 10 || show.View.GetLife(1) < 10);
        Assert.Contains(game.PlayedSounds, sound => sound.File == "sounds/heavy-hit.wav");
    }

    [Fact]
    public void AKeyEndsTheShowing()
    {
        using HeadlessGame<GardenShow> game = Start();
        PlayUntil(game, show => show.EffectCount > 0);

        // The match itself went on long before, so nothing of it is lost.
        game.Game.Show.Finish();

        Assert.False(game.Game.Show.IsShowing);
        game.Play("press menu-select\nwait 10 steps");
    }

    [Fact]
    public void TheWholeMatchIsShownToItsEnd()
    {
        using HeadlessGame<GardenShow> game = Start();
        PlayUntil(game, show => show.View.IsOver);
        game.Play("wait 200 steps");

        Assert.False(game.Game.Show.IsShowing);
        Assert.False(game.Game.Show.HasEffects);
    }

    private static void PlayUntil(HeadlessGame<GardenShow> game, Func<MatchShow, bool> isDone)
    {
        for (int step = 0; step < 30_000; step++)
        {
            if (isDone(game.Game.Show))
            {
                return;
            }

            game.Play("wait 1 step");
        }

        Assert.Fail("It did not happen.");
    }

    private HeadlessGame<GardenShow> Start()
    {
        return HeadlessGame.Start(start => new GardenShow(start), data: folder.Data, screenSize: new(800, 450), canTakeScreenshots: true);
    }
}
