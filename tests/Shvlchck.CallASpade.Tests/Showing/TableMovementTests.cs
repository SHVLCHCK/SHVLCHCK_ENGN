// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.CallASpade;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Moving;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Games.CallASpade.Showing;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CallASpade.Tests.Showing;

/// <summary>Plays the real game without a window and looks at where the picture shows everything.</summary>
public sealed class TableMovementTests
{
    private const int Seed = 3;
    private const float StepSeconds = 1f / 120f;

    [Fact]
    public void DealtCardsComeFromThePileAndTurnOverOnTheWay()
    {
        using HeadlessGame<CallASpadeGame> game = StartBothSides();
        TableMovement movement = game.Game.Movement;
        Vector3 pile = game.Game.Desk.Layout.GetDeckPlace();
        MovingCard last = movement.GetHand(Side.Near).Cards[^1];

        Assert.True(movement.IsMoving);
        Assert.InRange(Vector3.Distance(last.Pose.Value.Position, pile), 0f, 1f);
        Assert.Equal(-1f, FindUp(last.Pose.Value), 0.01f);
        Assert.True(movement.CountDeck(game.Game.Desk) > game.Game.Desk.Duel.DeckCount);

        game.Play("wait 300 steps");

        AssertEverythingLiesInItsPlace(game);
        Assert.True(FindUp(last.Pose.Value) > 0.8f);
    }

    [Theory]
    [InlineData("grab")]
    [InlineData("choose")]
    [InlineData("next")]
    [InlineData("previous")]
    public void WhateverThePlayerDoesNextFinishesTheMovement(string action)
    {
        using HeadlessGame<CallASpadeGame> game = StartBothSides();
        PlayACard(game);
        game.Play("wait 2 steps");
        Assert.True(game.Game.Movement.Falling.Count > 0);

        game.Play($"hold {action} for 1 step");

        Assert.Empty(game.Game.Movement.Falling);
        Assert.Equal(Vector2.Zero, game.Game.Movement.GetShake(1f));
        AssertHandLiesInItsPlace(game, game.Game.Desk.Duel.Turn.GetOther());
        AssertHolesAndHoneyAreAsInTheDuel(game);
    }

    [Fact]
    public void APlayedCardChangesTheHoleWhenItHitsTheGround()
    {
        using HeadlessGame<CallASpadeGame> game = StartBothSides();
        game.Play("wait 300 steps");
        TableMovement movement = game.Game.Movement;
        PlayACard(game);
        int hole = game.Game.Desk.LastPlayed!.Value.Hole;
        int dug = game.Game.Desk.Duel.GetHole(hole).Dug;
        Assert.Equal((false, 0), (movement.Falling[0].HasHit, movement.GetHole(hole).Seen.Dug));
        Assert.True(dug > 0);

        PlayUntil(game, () => movement.Falling[0].HasHit);
        Assert.Equal(dug, movement.GetHole(hole).Seen.Dug);
        Assert.True(movement.Bits.Count > 0);

        PlayUntil(game, () => !movement.IsMoving);
        AssertEverythingLiesInItsPlace(game);
    }

    [Fact]
    public void TheCardOfTheComputerComesFromTheMiddleOfItsHandWithItsBackUp()
    {
        using HeadlessGame<CallASpadeGame> game = StartAgainstTheComputer(calm: false);

        for (int turn = 0; turn < 4; turn++)
        {
            PlayACard(game);
            TableMovement movement = game.Game.Movement;
            Pose middle = default;
            PlayUntil(game, () =>
            {
                HandMovement hand = movement.GetHand(ComputerPlayer.ItsSide);
                bool isShown = movement.Shown is not null;
                middle = isShown ? middle : hand.Cards[hand.Cards.Count / 2].Pose.Value;
                return isShown;
            });

            Assert.True(movement.Shown!.Pose.IsNear(middle, 0.5f), $"The card begins at {movement.Shown.Pose.Value}, not at {middle}.");
            // The guest holds the cards upright, so the back shows to the player and up.
            Assert.True(FindUp(movement.Shown.Pose.Value) < -0.6f, "The card must not show its front at once.");
            PlayUntil(game, () => !game.Game.Desk.IsComputersTurn);
        }
    }

    /// <summary>A picture of a hidden hand that knows its cards could tell the player something by mistake.</summary>
    [Fact]
    public void AHiddenHandNeverKnowsItsCards()
    {
        using HeadlessGame<CallASpadeGame> game = StartAgainstTheComputer(calm: false);
        AutomaticPlayer player = new(game, usesMouse: false);

        for (int turn = 0; turn < 5; turn++)
        {
            player.PlayACard();

            for (int step = 0; step < 60 || game.Game.Desk.IsComputersTurn; step++)
            {
                game.Play("wait 1 step");
                Assert.Equal(0, game.Game.Desk.GetOpenHand(Side.Far).Length);
                Assert.All(game.Game.Movement.GetHand(Side.Far).Cards, card => Assert.Null(card.Card));
            }
        }
    }

    /// <summary>Whoever plays fast, whoever waits, and whoever wants it calm get the same game.</summary>
    [Fact]
    public void MovementNeverChangesTheGame()
    {
        using HeadlessGame<CallASpadeGame> lively = StartAgainstTheComputer(calm: false);
        using HeadlessGame<CallASpadeGame> calm = StartAgainstTheComputer(calm: true);
        bool hasThrownEarth = false;

        while (lively.Game.Flow.Screen == GameScreen.Playing)
        {
            if (lively.Game.Desk.IsComputersTurn)
            {
                lively.Play("wait 3 steps");
                calm.Play("wait 3 steps");
            }
            else
            {
                new AutomaticPlayer(lively, usesMouse: false).PlayACard();
                new AutomaticPlayer(calm, usesMouse: false).PlayACard();
            }

            hasThrownEarth |= lively.Game.Movement.Bits.Count > 0;
            Assert.Equal(Vector2.Zero, calm.Game.Movement.GetShake(1f));
            Assert.Equal(0, calm.Game.Movement.Bits.Count);
            Assert.True(lively.Game.Desk.Duel.IsSameAs(calm.Game.Desk.Duel));
        }

        Assert.True(lively.Game.Desk.Duel.IsOver);
        Assert.True(hasThrownEarth);
        Assert.Equal(lively.Game.Desk.History, calm.Game.Desk.History);

        // Behind the result, everything still comes to its place.
        lively.Play("wait 400 steps");
        calm.Play("wait 400 steps");
        AssertHolesAndHoneyAreAsInTheDuel(lively);
        AssertHolesAndHoneyAreAsInTheDuel(calm);
        Assert.False(lively.Game.Movement.IsMoving);
    }

    [Fact]
    public void TheViewShakesWhenAHoleCavesIn()
    {
        using HeadlessGame<CallASpadeGame> game = StartBothSides();
        TableMovement movement = game.Game.Movement;
        bool hasCavedIn = false;

        while (!hasCavedIn)
        {
            DropFirstCardInto(game, hole: 0);
            PlayUntil(game, () => movement.Falling[0].HasHit);
            hasCavedIn = game.Game.Desk.LastPlayed!.Value.Outcome.Holes[0].Kind == HoleChangeKind.CavesIn;
            game.Play("wait 3 steps");
            Assert.Equal(hasCavedIn, movement.GetShake(1f) != Vector2.Zero);
        }

        Assert.NotNull(movement.GetHole(0).LeavingHole);
        PlayUntil(game, () => !movement.IsMoving);
        AssertEverythingLiesInItsPlace(game);
    }

    [Fact]
    public void CalmMovementsAreShorter()
    {
        Assert.True(CountStepsOfDealing(calm: true) < 0.6f * CountStepsOfDealing(calm: false));
    }

    [Fact]
    public void MovingMakesNoGarbage()
    {
        using HeadlessGame<CallASpadeGame> game = StartBothSides();
        game.Play("wait 300 steps");
        PlayACard(game);
        PlayUntil(game, () => game.Game.Movement.Falling[0].HasHit);

        GarbageCheck.AssertMakesNone(() => game.Game.Movement.Step(game.Game.Desk, StepSeconds));
    }

    private static int CountStepsOfDealing(bool calm)
    {
        using HeadlessGame<CallASpadeGame> game = StartAgainstTheComputer(calm);
        game.Play("wait 1 step");
        return PlayUntil(game, () => !game.Game.Movement.IsMoving);
    }

    private static HeadlessGame<CallASpadeGame> StartBothSides()
    {
        HeadlessGame<CallASpadeGame> game = HeadlessGame.Start(start => new CallASpadeGame(start), Seed);
        TestMatches.BeginFreeGame(game);
        game.Play("press play-both-sides");
        return game;
    }

    private static HeadlessGame<CallASpadeGame> StartAgainstTheComputer(bool calm)
    {
        HeadlessGame<CallASpadeGame> game = HeadlessGame.Start(start => new CallASpadeGame(start), Seed);

        if (calm)
        {
            game.Play("press menu-down\npress menu-down\npress menu-down\npress menu-select\npress menu-down\npress menu-down\npress menu-down\npress menu-select\npress menu-back");
            Assert.True(game.Game.Flow.IsCalm);
        }
        else
        {
            // As many steps as the other game, so that both have the same numbers from now on.
            game.Play("press menu-down\npress menu-down\npress menu-down\npress menu-down\npress menu-down\npress menu-down\npress menu-down\npress menu-down\npress menu-down");
        }

        TestMatches.BeginFreeGame(game);
        return game;
    }

    private static void PlayACard(HeadlessGame<CallASpadeGame> game)
    {
        new AutomaticPlayer(game, usesMouse: true).PlayACard();
    }

    private static void DropFirstCardInto(HeadlessGame<CallASpadeGame> game, int hole)
    {
        DuelDesk desk = game.Game.Desk;
        int count = desk.Duel.GetHand(desk.Duel.Turn).Length;
        Vector2 card = FindOnScreen(desk, desk.Layout.GetHandPose(desk.Duel.Turn, 0, count).Position);
        Vector2 goal = FindOnScreen(desk, desk.Layout.GetHoleCenter(hole));
        game.Play(FormattableString.Invariant($"""
            move mouse to {(int)card.X} {(int)card.Y}
            wait 1 step
            hold grab for 1 step
            move mouse to {(int)goal.X} {(int)goal.Y}
            hold grab for 2 steps
            wait 1 step
            """));
    }

    private static Vector2 FindOnScreen(DuelDesk desk, Vector3 place)
    {
        return desk.Layout.Camera.WorldToScreen(place, new ScreenSize(1280, 720))!.Value;
    }

    private static int PlayUntil(HeadlessGame<CallASpadeGame> game, Func<bool> isThere)
    {
        int steps = 0;

        for (; !isThere(); steps++)
        {
            Assert.True(steps < 2000, "It never happens.");
            game.Play("wait 1 step");
        }

        return steps;
    }

    /// <summary>Gives 1 when the front of a card is up, and -1 when its back is up.</summary>
    private static float FindUp(in Pose pose)
    {
        return Vector3.Transform(Vector3.UnitY, pose.Rotation).Y;
    }

    private static void AssertEverythingLiesInItsPlace(HeadlessGame<CallASpadeGame> game)
    {
        AssertHandLiesInItsPlace(game, Side.Near);
        AssertHandLiesInItsPlace(game, Side.Far);
        AssertHolesAndHoneyAreAsInTheDuel(game);
        Assert.Equal(game.Game.Desk.Duel.DeckCount, game.Game.Movement.CountDeck(game.Game.Desk));
        Assert.False(game.Game.Movement.IsMoving);
    }

    private static void AssertHandLiesInItsPlace(HeadlessGame<CallASpadeGame> game, Side side)
    {
        DuelDesk desk = game.Game.Desk;
        List<MovingCard> cards = game.Game.Movement.GetHand(side).Cards;
        Assert.Equal(desk.Duel.GetHand(side).Length, cards.Count);

        for (int index = 0; index < cards.Count; index++)
        {
            Pose place = desk.Layout.GetHandPose(side, index, cards.Count);
            Assert.True(cards[index].Pose.IsNear(place, 0.02f), $"Card {index} is at {cards[index].Pose.Value}, not at {place}.");
        }
    }

    private static void AssertHolesAndHoneyAreAsInTheDuel(HeadlessGame<CallASpadeGame> game)
    {
        Duel duel = game.Game.Desk.Duel;
        TableMovement movement = game.Game.Movement;
        Assert.All(Enumerable.Range(0, Duel.HoleCount), hole => Assert.Equal(duel.GetHole(hole), movement.GetHole(hole).Seen));
        Assert.Equal(duel.GetHoney(Side.Near), movement.GetHoney(Side.Near).Pieces.Count);
        Assert.Equal(duel.GetHoney(Side.Far), movement.GetHoney(Side.Far).Pieces.Count);
    }
}
