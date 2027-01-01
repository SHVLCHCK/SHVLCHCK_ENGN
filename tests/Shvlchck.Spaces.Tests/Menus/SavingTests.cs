// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Menus.SavingAndBestResults;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.SavedGames;
using Shvlchck.TileMaps;

namespace Shvlchck.Spaces.Tests.Menus;

/// <summary>A game that is saved, loaded and finished, also after a restart of the program.</summary>
public sealed class SavingTests
{
    [Fact]
    public void ASavedGameIsThereAfterARestart()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        Vector2 place;
        double seconds;

        using (HeadlessGame<SpacesGame> game = SpaceGames.Start("menus/saving-and-best-results", files))
        {
            SavingSpace space = game.Get<SavingSpace>();
            TakeNearest(game, space);
            ChooseLine(game, SavingLine.SaveFirst);
            (place, seconds) = (space.Player.Feet, space.Seconds);
            Assert.Equal(SlotState.Used, space.Slots.GetState(0));
            Assert.Equal(SlotState.Empty, space.Slots.GetState(1));
        }

        using HeadlessGame<SpacesGame> restarted = SpaceGames.Start("menus/saving-and-best-results", files);
        SavingSpace later = restarted.Get<SavingSpace>();
        Assert.Equal(5, later.BlocksLeft.Count());

        // An empty slot changes nothing.
        ChooseLine(restarted, SavingLine.LoadSecond);
        Assert.Equal(5, later.BlocksLeft.Count());

        ChooseLine(restarted, SavingLine.LoadFirst);
        Assert.Equal(4, later.BlocksLeft.Count());

        // After saving, the player still came to a stop.
        Assert.InRange(Vector2.Distance(place, later.Player.Feet), 0f, 0.2f);
        Assert.Equal(seconds, later.Seconds, 0.1);
    }

    [Fact]
    public void AllBlocksMakeAResultThatIsKept()
    {
        PlayerFiles files = PlayerFiles.InMemory();

        using (HeadlessGame<SpacesGame> game = SpaceGames.Start("menus/saving-and-best-results", files))
        {
            SavingSpace space = game.Get<SavingSpace>();

            for (int block = 0; block < 5; block++)
            {
                TakeNearest(game, space);
            }

            Assert.True(space.AreResultsOpen);
            Assert.Single(space.GetResults());

            // Escape closes the list, and a new game has begun.
            game.Play($"hold menu-back and {SpaceGames.LeaveActions} for 1 step\nwait 2 steps");
            Assert.False(space.AreResultsOpen);
            Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
            Assert.Equal(5, space.BlocksLeft.Count());
        }

        using HeadlessGame<SpacesGame> restarted = SpaceGames.Start("menus/saving-and-best-results", files);
        Assert.Single(restarted.Get<SavingSpace>().GetResults());
        ChooseLine(restarted, SavingLine.Results);
        Assert.True(restarted.Get<SavingSpace>().AreResultsOpen);
    }

    private static void TakeNearest(HeadlessGame<SpacesGame> game, SavingSpace space)
    {
        TileMark block = space.BlocksLeft.MinBy(block => Vector2.Distance(block.BottomCenter, space.Player.Feet))!;
        int left = space.BlocksLeft.Count();
        int after = left == 1 ? 5 : left - 1;

        // The walls in the middle are open in the middle of each side, so the way goes along the cross there first.
        Vector2 middle = new(9.5f, 6f);

        foreach (Vector2 stop in (Vector2[])[new(middle.X, space.Player.Feet.Y), new(middle.X, block.BottomCenter.Y), block.BottomCenter])
        {
            for (int step = 0; step < 600 && space.BlocksLeft.Count() != after && Vector2.Distance(space.Player.Feet, stop) > 0.15f; step++)
            {
                game.Play($"hold {SpaceGames.FindDirection(space.Player.Feet, stop)} for 1 step");
            }
        }

        Assert.Equal(after, space.BlocksLeft.Count());
    }

    private static void ChooseLine(HeadlessGame<SpacesGame> game, SavingLine line)
    {
        game.Play("press use\nwait 1 step");
        Assert.True(game.Get<SavingSpace>().IsPageOpen);

        for (int press = 0; press < (int)line; press++)
        {
            game.Play("press menu-down");
        }

        game.Play("press menu-select\nwait 1 step");
        Assert.False(game.Get<SavingSpace>().IsPageOpen);
    }
}
