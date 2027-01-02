// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.TheComputersTurn.Planning;

namespace Shvlchck.Spaces.Tests.TheComputersTurn;

/// <summary>Plays the board game against the computer, with the real data.</summary>
public sealed class PlanningTests
{
    private const string Name = "the-computers-turn/planning";

    [Fact]
    public void TheComputerTakesTheBlocksThatItCanReach()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        PlanningSpace space = game.Get<PlanningSpace>();
        game.Play("press end-turn");
        Assert.Equal(1, space.Situation.Side);
        game.PlayUntil("wait 1 step", () => space.Situation.Turn == 2);

        // One block lies beside it.
        Assert.InRange(space.Situation.Points[1], 1, 3);
        Assert.Equal(0, space.Situation.Points[0]);
        Assert.True(space.SituationsLookedAt > 50);
        game.AssertPlayed("sounds/placeholder_open.wav");
    }

    [Fact]
    public void WallsAndTheEndOfTheTurnCountForThePlayer()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        PlanningSpace space = game.Get<PlanningSpace>();
        int place = space.Situation.Places[0];
        game.Play("press move-left");
        Assert.Equal(place, space.Situation.Places[0]);
        Assert.Equal(3, space.Situation.StepsLeft);

        // Right to the block, back and right again are the three steps.
        game.Play("press move-right\npress move-left");
        Assert.Equal(1, space.Situation.Points[0]);
        Assert.Equal(1, space.Situation.StepsLeft);
        Assert.Equal(0, space.Situation.Turn);
        game.Play("press move-right");
        Assert.Equal(1, space.Situation.Turn);
    }

    [Fact]
    public void TheGameEndsWithTheLastBlockAndBeginsAgain()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        PlanningSpace space = game.Get<PlanningSpace>();
        game.PlayUntil("press end-turn\nwait 10 steps", () => space.Situation.IsOver, mostTimes: 1500);
        Assert.Contains("The computer wins with 10 to 0", space.TopText);

        game.Play("press use");
        Assert.False(space.Situation.IsOver);
        Assert.Equal(0, space.Situation.Points[1]);
    }

    /// <summary>The engine asks only the rules when it plans, so they have to agree with each other.</summary>
    [Fact]
    public void EveryListedMoveIsPossibleAndACopyKeepsTheKey()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        PlanningSpace space = game.Get<PlanningSpace>();
        BlockGame rules = space.Game;
        BlockSituation copy = rules.CreateSituation();
        rules.Copy(space.Situation, copy);
        Assert.Equal(rules.GetKey(space.Situation), rules.GetKey(copy));

        List<BlockMove> moves = [];
        rules.ListMoves(copy, isAnswer: false, moves);
        Assert.Contains(BlockMove.EndTurn, moves);
        Assert.All(moves, move =>
        {
            rules.Copy(space.Situation, copy);
            Assert.True(rules.TryMove(copy, move));
            Assert.NotEqual(rules.GetKey(space.Situation), rules.GetKey(copy));
        });
    }
}
