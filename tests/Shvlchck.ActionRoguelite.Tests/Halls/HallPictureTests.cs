// 261231_code
// 261231_documentation
using Shvlchck.ActionRoguelite.Tests.Nights;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests.Halls;

/// <summary>Pictures of the Landlord in each of his stages, and of what only his hall has.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class HallPictureTests
{
    private static readonly ScreenSize Size = new(640, 360);

    [Theory]
    [InlineData("LandlordThrows.png", 0, "throw-chairs", 0, 30)]
    [InlineData("LandlordPounces.png", 0, "pounce", 0, 45)]
    [InlineData("LandlordSendsAWall.png", 1, "send-one-wall", 1, 130)]
    [InlineData("LandlordComesUp.png", 1, "burrow", 2, 45)]
    [InlineData("LandlordSendsBothWalls.png", 2, "send-both-walls", 1, 50)]
    [InlineData("LandlordThrowsEverything.png", 2, "throw-everything", 1, 14)]
    public void EachStageLooksLikeItsPicture(string picture, int stage, string move, int part, int steps)
    {
        using HeadlessGame<ActionRogueliteGame> game = Begin();
        PlayUntilPart(game, stage, move, part);
        game.Play($"wait {steps} steps");
        SavedPicture.AssertLooksLike(picture, game.TakeScreenshot());
    }

    [Fact]
    public void TheDazedLandlordLooksLikeHisPicture()
    {
        using HeadlessGame<ActionRogueliteGame> game = Begin();
        PlayUntilPart(game, stage: 0, "bell-dazed", part: 0);
        game.Play("wait 12 steps");
        SavedPicture.AssertLooksLike("LandlordIsDazed.png", game.TakeScreenshot());
    }

    [Fact]
    public void TheWonNightHasAMenuOfItsOwn()
    {
        using HeadlessGame<ActionRogueliteGame> game = Begin();
        NightRun run = game.Game.Flow.Run;
        run.PlayUntil(new NightPlayer(1), () =>
        {
            run.Visit.Heroine.Heal(run.MostHealth);
            return run.Visit.IsWon && run.Visit.IsAtRope;
        });
        game.Play("wait 60 steps");
        SavedPicture.AssertLooksLike("HallIsWon.png", game.TakeScreenshot());

        game.Play("press swing\nwait 100 steps");
        Assert.Equal(GameScreen.NightWon, game.Game.Flow.Screen);
        SavedPicture.AssertLooksLike("NightIsWon.png", game.TakeScreenshot());
    }

    /// <summary>The player fights without a picture, which is much faster. The last steps then bring all figures and effects into the picture.</summary>
    private static void PlayUntilPart(HeadlessGame<ActionRogueliteGame> game, int stage, string move, int part)
    {
        NightRun run = game.Game.Flow.Run;
        run.PlayUntil(new NightPlayer(1), () =>
        {
            run.Visit.Heroine.Heal(run.MostHealth);
            Fighter landlord = run.Visit.Hall!.Landlord!;
            return landlord.Stage == stage && landlord.Move == move && landlord.PartIndex == part;
        });
    }

    private static HeadlessGame<ActionRogueliteGame> Begin()
    {
        HeadlessGame<ActionRogueliteGame> game = HeadlessGame.Start(start => new ActionRogueliteGame(start), canTakeScreenshots: true, screenSize: Size);
        game.Play("press menu-select\npress pause\npress menu-select\npress menu-select");
        game.Game.Flow.Run.TryRoom(TestHall.RoomName);
        return game;
    }
}
