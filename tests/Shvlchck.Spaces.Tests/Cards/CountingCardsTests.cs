// 270101_code
// 270101_documentation
using Shvlchck.Cards;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Cards.CountingCards;

namespace Shvlchck.Spaces.Tests.Cards;

/// <summary>Plays the small game of 21 in the space Cards, with its real data.</summary>
public sealed class CountingCardsTests
{
    private const string Name = "cards/counting-cards";

    private static readonly CountingRules Rules = new() { Goal = 21, MostOfCard = 10, MoreForAce = 10, DealerStopsAt = 17, LeastInDeck = 16 };

    /// <summary>Each card is a number. The deck has four of every kind.</summary>
    private static readonly CardDeck Deck = new(
        Enumerable.Range(0, 52).Select(card => new CardKind($"{card / 13}-{(card % 13) + 1}", $"{card / 13}", (card % 13) + 1)));

    [Theory]
    [InlineData(new[] { 1 }, 11)]
    [InlineData(new[] { 1, 13 }, 21)]
    [InlineData(new[] { 1, 1 }, 12)]
    [InlineData(new[] { 1, 1, 9 }, 21)]
    [InlineData(new[] { 1, 5, 10 }, 16)]
    [InlineData(new[] { 1, 9, 11 }, 20)]
    [InlineData(new[] { 1, 1, 1, 1 }, 14)]
    [InlineData(new[] { 11, 12, 13 }, 30)]
    [InlineData(new[] { 7, 8 }, 15)]
    [InlineData(new int[0], 0)]
    public void AnAceCountsMoreWhenThereIsRoom(int[] numbers, int expected)
    {
        int?[] cards = [.. numbers.Select((number, index) => (int?)((index * 13) + number - 1))];
        Assert.Equal(expected, CountingRound.Count(Deck, Rules, cards));
        Assert.Equal(expected, CountingRound.Count(Deck, Rules, [.. cards, null]));
    }

    [Fact]
    public void EveryRoundEndsAndIsJudgedRight()
    {
        RandomNumbers random = new(5);
        CountingRound round = new(Deck, Rules, random);
        Dictionary<RoundEnd, int> ends = new() { [RoundEnd.Won] = 0, [RoundEnd.Lost] = 0, [RoundEnd.Even] = 0 };

        for (int number = 0; number < 5_000; number++)
        {
            round.Clear();
            Assert.True(round.Table.Count(CountingRound.Deck) >= Rules.LeastInDeck);
            round.Deal();

            for (int turn = 0; round.End == RoundEnd.None; turn++)
            {
                Assert.True(turn < 20, "The round does not end.");
                (Action play, int before) = (random.NextBool(0.7f) ? round.TakeCard : round.Stop, Count(round, CountingRound.Player));
                Assert.True(before < Rules.Goal);
                play();
            }

            (int own, int dealer) = (Count(round, CountingRound.Player), Count(round, CountingRound.Dealer));
            RoundEnd end = own > 21 ? RoundEnd.Lost : dealer > 21 ? RoundEnd.Won : own == dealer ? RoundEnd.Even : own > dealer ? RoundEnd.Won : RoundEnd.Lost;
            ends[end]++;
            Assert.Equal(end, round.End);
            Assert.True(own > 21 || dealer >= 17, $"The dealer stopped at {dealer}.");
            Assert.Equal(52, Enumerable.Range(0, 4).Sum(round.Table.Count));

            // Nothing changes after the end.
            round.TakeCard();
            round.Stop();
            Assert.Equal(own, Count(round, CountingRound.Player));
        }

        Assert.All(ends.Values, count => Assert.True(count > 100));
    }

    /// <summary>A player who never stops and a tiny deck use up all cards in the middle of a round.</summary>
    [Fact]
    public void AnEmptyDeckIsFilledWithTheUsedCards()
    {
        CardDeck small = new(Enumerable.Range(0, 20).Select(card => new CardKind($"card-{card}", Number: 2)));
        CountingRound round = new(small, Rules with { LeastInDeck = 4 }, new RandomNumbers(1));

        for (int number = 0; number < 50; number++)
        {
            round.Clear();
            round.Deal();

            while (round.End == RoundEnd.None && Count(round, CountingRound.Player) < 8)
            {
                round.TakeCard();
            }

            round.Stop();
            Assert.NotEqual(RoundEnd.None, round.End);
            Assert.Equal(20, Enumerable.Range(0, 4).Sum(round.Table.Count));
        }
    }

    [Fact]
    public void TheHiddenCardOfTheDealerIsNowhereToBeSeen()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        CountingSpace space = game.Get<CountingSpace>();
        game.Play("wait 3 steps");
        game.PlayUntil("wait 1 step", () => !space.Cards.Movement.IsMoving, mostTimes: 200);
        int[] dealer = space.Round.Table.GetCards(CountingRound.Dealer).ToArray();

        Assert.Equal([dealer[0], null], space.Cards.View.GetCards(CountingRound.Dealer).ToArray());
        Assert.Equal([dealer[0], null], space.Cards.Movement.GetCards(CountingRound.Dealer).Select(card => card.Card));
        int shown = CountingRound.Count(space.Round.Table.Deck, Rules, [dealer[0]]);
        Assert.Contains($"the dealer shows {shown}.", space.TopText, StringComparison.Ordinal);
        Assert.Matches("\"dealer\": \"[^ ]+ \\?\"", game.GetState().ToJson());

        game.Play("press card-stop");
        Assert.DoesNotContain(null, space.Cards.View.GetCards(CountingRound.Dealer).ToArray());
    }

    [Fact]
    public void TheEndShowsOnlyAfterTheLastCardLies()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        CountingSpace space = game.Get<CountingSpace>();
        int rounds = 0;

        // Until the dealer had to take a card after the player had stopped.
        while (true)
        {
            game.PlayUntil("wait 1 step", () => !space.Cards.Movement.IsMoving && space.Round.End == RoundEnd.None, mostTimes: 300);
            game.Play("press card-stop");
            rounds++;

            if (space.Round.Table.Count(CountingRound.Dealer) > 2)
            {
                break;
            }

            game.PlayUntil("wait 1 step", () => !space.Cards.Movement.IsMoving, mostTimes: 300);
            game.Play("press card-deal");
        }

        Assert.NotEqual(RoundEnd.None, space.Round.End);
        Assert.Contains("Now the dealer", space.TopText, StringComparison.Ordinal);
        Assert.Equal(rounds - 1, SumOfEnds(space.TopText));
        game.PlayUntil("wait 1 step", () => !space.Cards.Movement.IsMoving, mostTimes: 300);
        game.Play("wait 1 step");
        Assert.DoesNotContain("Now the dealer", space.TopText, StringComparison.Ordinal);
        Assert.Equal(rounds, SumOfEnds(space.TopText));
    }

    /// <summary>A round can already be over when it is dealt, with an ace and a ten. The player has to see these cards first.</summary>
    [Fact]
    public void NoResultIsThereBeforeItsCards()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        CountingSpace space = game.Get<CountingSpace>();
        int dealtWithTheGoal = 0;

        for (int step = 0; step < 40_000 && dealtWithTheGoal < 3; step++)
        {
            bool isOver = space.Round.End != RoundEnd.None;
            bool isShown = space.HelpText.StartsWith("Next round", StringComparison.Ordinal) && !space.TopText.Contains("Now the dealer", StringComparison.Ordinal);

            if (isShown)
            {
                Assert.All([CountingRound.Player, CountingRound.Dealer], side =>
                    Assert.Equal(space.Round.Table.Count(side), space.Cards.Movement.CountLying(side)));
                dealtWithTheGoal += space.Round.Table.Count(CountingRound.Player) == 2 && Count(space.Round, CountingRound.Player) == Rules.Goal ? 1 : 0;
                game.Play("press card-deal");
            }
            else
            {
                game.Play(isOver || space.Cards.IsMoving ? "wait 1 step" : "press card-stop");
            }
        }

        Assert.Equal(3, dealtWithTheGoal);
    }

    [Fact]
    public void ARoundCountsAlsoWhenNobodyWaitsForItsLastCard()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        CountingSpace space = game.Get<CountingSpace>();
        game.Play("press card-stop\npress card-deal");
        Assert.Equal(1, SumOfEnds(space.TopText));
    }

    [Fact]
    public void TheMouseTakesCardsStopsAndBeginsTheNextRound()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        CountingSpace space = game.Get<CountingSpace>();
        int before = space.Round.Table.Count(CountingRound.Player);
        game.PlayUntil("wait 1 step", () => space.Round.End == RoundEnd.None, mostTimes: 1);

        // The deck is at the left, and the cards of the dealer are in the upper middle.
        game.Play("move mouse to 214 360\nwait 1 step\npress press");
        Assert.Equal(before + 1, space.Round.Table.Count(CountingRound.Player));
        game.Play("move mouse to 640 248\nwait 1 step\npress press");
        Assert.NotEqual(RoundEnd.None, space.Round.End);

        game.Play("wait 200 steps\nmove mouse to 214 360\nwait 1 step\npress press");
        game.PlayUntil("wait 1 step", () => space.Round.Table.Count(CountingRound.Player) == 2, mostTimes: 200);
        Assert.True(space.Round.Table.Count(CountingRound.Used) >= 5);
    }

    private static int Count(CountingRound round, int side)
    {
        int?[] cards = [.. round.Table.GetCards(side).ToArray().Select(card => (int?)card)];
        return CountingRound.Count(round.Table.Deck, Rules, cards);
    }

    /// <summary>Adds the numbers of the line "Won 1, lost 2, even 0".</summary>
    private static int SumOfEnds(string text)
    {
        return text.Split('\n')[1].Split(',').Sum(part => int.Parse(part.Split(' ')[^1], System.Globalization.CultureInfo.InvariantCulture));
    }
}
