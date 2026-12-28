// 261227_code
// 261227_documentation
using Shvlchck.Animation;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.CallASpade;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Games.CallASpade.Showing;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CallASpade.Tests.Showing;

/// <summary>Looks at the face behind the table: when it changes, how, and that it tells no secret.</summary>
public sealed class GuestMovementTests
{
    private const int StepsPerSecond = 120;
    private const float StepSeconds = 1f / StepsPerSecond;
    private const float ReactionSeconds = 1f;

    private static readonly AnimationSheet Pictures = TestFiles.Game.Pictures.Guests[0];

    [Theory]
    [InlineData(Side.Far, HoleChangeKind.Takes, GuestMood.Pleased)]
    [InlineData(Side.Far, HoleChangeKind.CavesIn, GuestMood.Shocked)]
    [InlineData(Side.Near, HoleChangeKind.Takes, GuestMood.Shocked)]
    [InlineData(Side.Near, HoleChangeKind.CavesIn, GuestMood.Pleased)]
    [InlineData(Side.Near, HoleChangeKind.Digs, GuestMood.Waiting)]
    internal void TheGuestLikesHoneyAndDislikesWhatThePlayerGets(Side side, HoleChangeKind kind, GuestMood expected)
    {
        GuestMovement guest = CreateGuest();

        guest.React(CreateOutcome(side, kind));
        Step(guest);

        Assert.Equal(expected, guest.Mood);
    }

    [Fact]
    public void AReactionEndsAndTheGuestWaitsAgain()
    {
        GuestMovement guest = CreateGuest();
        guest.React(CreateOutcome(Side.Far, HoleChangeKind.Takes));

        List<string> names = CollectNames(guest, steps: 3 * StepsPerSecond, isThinking: false);

        Assert.Equal(["pleased-in", "pleased", "pleased-out", "waiting"], names);
    }

    [Fact]
    public void ThinkingEndsInTheResultOfTheGame()
    {
        GuestMovement guest = CreateGuest();

        Assert.Equal(["thinking-in", "thinking"], CollectNames(guest, StepsPerSecond, isThinking: true));
        Assert.Equal(["thinking-out", "waiting", "winning-in", "winning"], CollectNames(guest, StepsPerSecond, isThinking: false, winner: Side.Far));
        Assert.Equal(["losing-in", "losing"], CollectNames(CreateGuest(), StepsPerSecond, isThinking: false, winner: Side.Near));
    }

    /// <summary>A way that is interrupted goes back from the picture that shows now, so no face jumps.</summary>
    [Fact]
    public void AnInterruptedChangeTurnsAround()
    {
        GuestMovement guest = CreateGuest();

        for (int step = 0; step < 15; step++)
        {
            Step(guest, isThinking: true);
        }

        Assert.Equal("thinking-in", guest.AnimationName);
        int cell = guest.Cell;
        IReadOnlyList<int> wayIn = GetCells("thinking-in");
        Assert.InRange(wayIn.ToList().IndexOf(cell), 1, wayIn.Count - 2);

        Step(guest);

        Assert.Equal("thinking-out", guest.AnimationName);
        Assert.Equal(cell, guest.Cell);
    }

    [Fact]
    public void EveryGuestLeavesAMoodTheWayTheyCame()
    {
        foreach (AnimationSheet pictures in TestFiles.Game.Pictures.Guests)
        {
            foreach (GuestMood mood in Enum.GetValues<GuestMood>().Where(mood => mood != GuestMood.Waiting))
            {
                string name = mood.ToString().ToLowerInvariant();
                Assert.Equal(GetCells($"{name}-in", pictures).Reverse(), GetCells($"{name}-out", pictures));
                Assert.Equal(GetCells($"{name}-in", pictures)[^1], GetCells(name, pictures)[0]);
            }
        }
    }

    [Fact]
    public void ACalmGuestShowsTheMoodButDoesNotBob()
    {
        GuestMovement guest = CreateGuest();
        guest.React(CreateOutcome(Side.Far, HoleChangeKind.Takes));
        HashSet<int> cells = [];

        for (int step = 0; step < StepsPerSecond; step++)
        {
            guest.Step(isThinking: false, winner: null, StepSeconds, isCalm: true);

            if (guest.AnimationName == "pleased")
            {
                cells.Add(guest.Cell);
            }
        }

        Assert.Single(cells);
    }

    [Fact]
    public void MovingMakesNoGarbage()
    {
        GuestMovement guest = CreateGuest();
        PlayOutcome outcome = CreateOutcome(Side.Far, HoleChangeKind.Takes);

        GarbageCheck.AssertMakesNone(() =>
        {
            guest.React(outcome);
            Step(guest);
        });
    }

    /// <summary>
    /// The computer gets another hand each time, and everything that the player sees stays the same. Until it shows a card, the face and the
    /// time must be the same too, or they would tell something about the hand.
    /// </summary>
    [Fact]
    public void TheFaceTellsNothingAboutTheHiddenHand()
    {
        List<int> expected = WatchThinking(firstCardOfGuest: 0);

        Assert.True(expected.Distinct().Count() > 5, "The guest does not move.");

        foreach (int firstCard in (int[])[8, 16, 24, 32])
        {
            Assert.Equal(expected, WatchThinking(firstCard));
        }
    }

    [Fact]
    public void TheGuestReactsWhenTheCardHitsTheGround()
    {
        using HeadlessGame<CallASpadeGame> game = HeadlessGame.Start(start => new CallASpadeGame(start), seed: 3);
        TestMatches.BeginFreeGame(game);
        AutomaticPlayer player = new(game, usesMouse: false);
        int reactions = 0;

        while (game.Game.Flow.Screen == GameScreen.Playing && reactions < 3)
        {
            if (game.Game.Desk.IsComputersTurn)
            {
                game.Play("wait 20 steps");
                continue;
            }

            // Everything before is over, so only the new card can change the face.
            game.Play("wait 600 steps");
            player.PlayACard();
            HoleChanges changes = game.Game.Desk.LastPlayed!.Value.Outcome.Holes;
            bool takes = Enumerable.Range(0, Duel.HoleCount).Any(hole => changes[hole].Kind == HoleChangeKind.Takes);

            for (int step = 0; takes && step < 600 && !game.Game.Movement.Falling.Any(card => card.HasHit); step++)
            {
                Assert.NotEqual(GuestMood.Shocked, game.Game.Movement.Guest.Mood);
                game.Play("wait 1 step");
            }

            if (takes && game.Game.Flow.Screen == GameScreen.Playing)
            {
                game.Play("wait 60 steps");
                Assert.Equal(GuestMood.Shocked, game.Game.Movement.Guest.Mood);
                reactions++;
            }
        }

        Assert.True(reactions > 0, "The player got no treasure, so this test has seen nothing.");
    }

    private static GuestMovement CreateGuest()
    {
        return new GuestMovement(Pictures, ReactionSeconds, StepsPerSecond);
    }

    private static PlayOutcome CreateOutcome(Side side, HoleChangeKind kind)
    {
        PlayOutcome outcome = new() { Side = side };
        outcome.Holes[1] = new HoleChange(kind, Dug: 5, Depth: 5, Worth: 3);
        return outcome;
    }

    private static void Step(GuestMovement guest, bool isThinking = false)
    {
        guest.Step(isThinking, winner: null, StepSeconds, isCalm: false);
    }

    private static List<string> CollectNames(GuestMovement guest, int steps, bool isThinking, Side? winner = null)
    {
        List<string> names = [];

        for (int step = 0; step < steps; step++)
        {
            guest.Step(isThinking, winner, StepSeconds, isCalm: false);

            if (names.Count == 0 || names[^1] != guest.AnimationName)
            {
                names.Add(guest.AnimationName);
            }
        }

        return names;
    }

    private static IReadOnlyList<int> GetCells(string name, AnimationSheet? pictures = null)
    {
        SpriteAnimation animation = (pictures ?? Pictures)[name];
        return [.. Enumerable.Range(0, animation.FrameCount).Select(animation.GetCell)];
    }

    /// <summary>Lets the computer begin with a hand, and writes down every picture of its face until it shows a card.</summary>
    private static List<int> WatchThinking(int firstCardOfGuest)
    {
        const int handSize = 4;
        MatchSetup match = new(Opponent: 0, Cards: 0, Lender: null, IsEvening: false, IsLesson: false);
        DuelSetup setup = TestFiles.Game.Setups[0];
        byte[] cards = [.. Enumerable.Range(0, setup.Cards.Count).Select(card => (byte)card)];

        // The one who begins gets the first cards. The rest of the order hardly changes, and nobody sees it.
        for (int card = 0; card < handSize; card++)
        {
            (cards[card], cards[firstCardOfGuest + card]) = (cards[firstCardOfGuest + card], cards[card]);
        }

        byte[] treasures = [.. Enumerable.Range(0, setup.Treasures.Count).Select(treasure => (byte)treasure)];
        Duel duel = Duel.DealPrepared(setup, cards, treasures, Side.Far);
        DuelDesk desk = new(TestFiles.Game, match, duel, new OpponentChoice(IsComputer: true, ComputerLevel.Normal, Seed: 1), []);
        TableMovement movement = new(TestFiles.Game, StepsPerSecond, desk, isDealt: false);
        List<int> cells = [];
        using HeadlessGame<ThinkingGame> game = HeadlessGame.Start(
            start => new ThinkingGame(start, desk, movement), data: GameData.OpenFolder(TestFiles.GameFolder));

        while (movement.Shown is null)
        {
            Assert.True(cells.Count < 5000, "The computer shows no card.");
            game.Play("wait 1 step");
            cells.Add(movement.Guest.Cell);
        }

        return cells;
    }

    /// <summary>Lets only the duel and its picture go on.</summary>
    private sealed class ThinkingGame(GameStart start, DuelDesk desk, TableMovement movement) : Game
    {
        /// <summary>A game must have its start, even when it does not need it.</summary>
        public GameStart Start { get; } = start;

        protected override void Update(StepTime time, InputState input)
        {
            desk.Step(input, time.StepSeconds);
            movement.Step(desk, time.StepSeconds);
        }

        protected override void Draw(Frame frame)
        {
        }
    }
}
