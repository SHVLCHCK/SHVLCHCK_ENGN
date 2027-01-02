// 270101_code
// 270101_documentation
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.TheComputersTurn.WhatEachSideHasSeen;
using Shvlchck.Grids;

namespace Shvlchck.Spaces.Tests.TheComputersTurn;

/// <summary>Plays the board game in which nobody sees everything, with the real data.</summary>
public sealed class WhatEachSideHasSeenTests
{
    private const string Name = "the-computers-turn/what-each-side-has-seen";

    [Fact]
    public void AtFirstThePlayerKnowsOnlyWhatIsNear()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        HiddenGameSpace space = game.Get<HiddenGameSpace>();
        SideView<BoardTile, BoardPiece> view = space.Game.Views[HiddenGame.Player];

        Assert.Equal(1, view.Pieces.Length);
        Assert.Equal(TileKnowledge.Hidden, view.GetTile(new GridPlace(14, 9)).Sight);
        Assert.Equal(TileKnowledge.Seen, view.GetTile(new GridPlace(2, 0)).Sight);
        Assert.DoesNotContain("{", space.TopText);
        Assert.Contains("secret", space.TopText, StringComparison.Ordinal);
    }

    [Fact]
    public void ADoorTakesAStepAndThenTheRoomBehindItCanBeSeen()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        HiddenGameSpace space = game.Get<HiddenGameSpace>();
        SideView<BoardTile, BoardPiece> view = space.Game.Views[HiddenGame.Player];
        game.Play("press move-up\npress move-right\npress move-right");
        Assert.Equal(TileKnowledge.Hidden, view.GetTile(new GridPlace(6, 1)).Sight);

        game.Play("press move-right");

        Assert.Equal(BoardGround.OpenDoor, view.GetTile(new GridPlace(4, 1)).Tile.Ground);
        Assert.Equal(TileKnowledge.Seen, view.GetTile(new GridPlace(6, 1)).Sight);
        Assert.Equal(new GridPlace(3, 1), view.FindPiece(HiddenGame.Player)!.Value.Area.Place);
        Assert.Equal(HiddenGame.Computer, space.Game.Side);
    }

    [Fact]
    public void AClickGoesOneStepAndWallsAreInTheWay()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        HiddenGameSpace space = game.Get<HiddenGameSpace>();
        game.Play("press move-down");
        Assert.Equal(4, space.Game.StepsLeft);

        // The tile three to the right, in a board of 16 x 10 tiles that stands in the middle of a window of 1280 x 720.
        game.Play("move mouse to 409 591\npress press");

        Assert.Equal(new GridPlace(2, 0), space.Game.Views[HiddenGame.Player].FindPiece(HiddenGame.Player)!.Value.Area.Place);
        Assert.Equal(3, space.Game.StepsLeft);
    }

    /// <summary>The computer finds everything, although it gets only its own view.</summary>
    [Fact]
    public void TheGameEndsWithTheLastBlockAndBeginsAgain()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        HiddenGameSpace space = game.Get<HiddenGameSpace>();
        game.PlayUntil("press end-turn\nwait 75 steps", () => space.Game.IsOver, mostTimes: 200);

        Assert.Equal(9, space.Game.CountBlocks(HiddenGame.Computer));
        Assert.Equal("The last block is gone. You have 0, and the computer has 9.", space.TopText);

        game.Play("press use");
        Assert.False(space.Game.IsOver);
        Assert.Equal(1, space.Game.Views[HiddenGame.Player].Pieces.Length);
    }

    [Fact]
    public void WhatTheComputerTakesOutOfSightStaysInTheMemoryAndMakesNoSound()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        HiddenGameSpace space = game.Get<HiddenGameSpace>();
        game.PlayUntil("press end-turn\nwait 75 steps", () => space.Game.CountBlocks(HiddenGame.Computer) == 1, mostTimes: 50);

        // A game that copied this place can have music of its own.
        Assert.DoesNotContain(game.PlayedSounds, sound => !sound.IsMusic);
        Assert.DoesNotContain("1", space.TopText.Split('\n')[1]);
        Assert.Null(space.Game.Views[HiddenGame.Player].FindPiece(HiddenGame.Computer));
    }

    /// <summary>When the two meet, each sees the other, but not how many blocks the other has.</summary>
    [Fact]
    public void TheNumberOfBlocksOfTheOtherSideIsNeverInAView()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        HiddenGameSpace space = game.Get<HiddenGameSpace>();
        int meetings = 0;

        for (int turn = 0; turn < 60 && !space.Game.IsOver; turn++)
        {
            foreach (SideView<BoardTile, BoardPiece> view in space.Game.Views)
            {
                foreach (SeenPiece<BoardPiece> piece in view.Pieces)
                {
                    meetings += piece.Side == view.Side ? 0 : 1;
                    Assert.Equal(piece.Side == view.Side ? space.Game.CountBlocks(view.Side) : null, piece.What.Blocks);
                }
            }

            game.Play("press end-turn\nwait 75 steps");
        }

        Assert.True(meetings > 0, "The two never met.");
    }

    [Fact]
    public void ThePictureCanShowWhatTheComputerKnows()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        HiddenGameSpace space = game.Get<HiddenGameSpace>();
        game.Play("press next-attack");
        Assert.True(space.ShowsComputer);
        Assert.StartsWith("This is what the computer knows", space.TopText, StringComparison.Ordinal);
    }
}
