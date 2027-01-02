// 270102_code
// 270102_documentation
using Shvlchck.Core;

namespace Shvlchck.CardMatches.Tests;

/// <summary>Nothing that a side gets may tell it which cards it does not see.</summary>
public sealed class SecretTests
{
    [Fact]
    public void AGuessLooksTheSameButMostlyIsNot()
    {
        int different = 0;
        int guesses = 0;

        ForManyMoments((match, view) =>
        {
            CardMatch guess = view.CreateGuess(guesses);
            guesses++;
            Assert.Equal(TestText.Describe(view), TestText.Describe(guess.CreateView(view.Side)));
            different += TestText.DescribeAll(match) == TestText.DescribeAll(guess) ? 0 : 1;
        });

        Assert.InRange(different, guesses * 9 / 10, guesses);
    }

    /// <summary>If the guess depended on how the hidden cards really lie, a computer player could learn that from many guesses.</summary>
    [Fact]
    public void AGuessDoesNotDependOnWhatIsHidden()
    {
        ForManyMoments((match, view) =>
        {
            CardMatch other = view.CreateGuess(77);
            CardMatch fromTruth = view.CreateGuess(5);
            CardMatch fromOther = other.CreateView(view.Side).CreateGuess(5);
            Assert.Equal(TestText.DescribeAll(fromTruth), TestText.DescribeAll(fromOther));
        });
    }

    /// <summary>A deck in order is often one from a lesson. The numbers of its cards follow the list, so they must not say what is on them.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void AGuessDoesNotTellTheOrderOfADeckThatWasNotShuffled(int sideOfDeck)
    {
        string[] deck = [.. TestGames.AllCards.Concat(TestGames.AllCards).Take(40)];

        // Only what nobody has drawn yet is the other way round.
        string[] turned = [.. deck.Take(30).Reverse(), .. deck.Skip(30)];

        string[] guesses = [.. new[] { deck, turned }.Select(hidden => TestText.DescribeAll(Begin(hidden).CreateView(0).CreateGuess(5)))];
        Assert.Equal(guesses[0], guesses[1]);

        CardMatch Begin(string[] hidden)
        {
            return new CardMatch(TestGames.Forest, new MatchStart
            {
                Deck = sideOfDeck == 0 ? hidden : deck,
                OtherDeck = sideOfDeck == 1 ? hidden : deck,
                AreDecksInOrder = true,
                FirstSide = 0,
                Seed = 2,
            });
        }
    }

    [Fact]
    public void AViewNamesNoHiddenCard()
    {
        ForManyMoments((match, view) =>
        {
            int other = 1 - view.Side!.Value;

            foreach (int place in new[] { view.Places.GetDeck(0), view.Places.GetDeck(1), view.Places.GetHand(other), view.Places.GetShards(other) })
            {
                Assert.DoesNotContain(view.Cards.GetCards(place).ToArray(), card => card is not null);

                foreach (int card in match.State.Table.GetCards(place))
                {
                    Assert.Null(view.GetCard(card));
                }
            }

            for (int shard = 0; shard < view.Cards.Count(view.Places.GetShards(other)); shard++)
            {
                Assert.Null(view.GetShard(other, shard).Card);
            }
        });
    }

    [Fact]
    public void EventsDoNotNameWhatTheOtherSideDrawsOrPutsDown()
    {
        ForManyMoments((match, view) =>
        {
            for (int number = 0; number < view.EventCount; number++)
            {
                MatchEvent seen = view.GetEvent(number);
                MatchEvent truth = match.Events[number].Event;
                bool isSecret = truth.Kind is MatchEventKind.CardDrawn or MatchEventKind.ShardPut or MatchEventKind.CardFound or MatchEventKind.ShardAddedFromDeck
                    && truth.Side != view.Side;
                Assert.Equal(isSecret ? truth with { Card = null, Printed = null } : truth, seen);
            }
        });
    }

    [Fact]
    public void EverybodySeesTheGroupOfAShardAndNothingElse()
    {
        TestMatch game = new();
        int wolf = game.PutInHand(0, "wolf");
        game.Do(MatchChoice.PutShard(wolf));
        MatchView other = game.Match.CreateView(1);
        MatchEvent happened = other.GetEvent(other.EventCount - 1);

        Assert.Equal(new MatchShard("oak", IsSpent: false, Card: null), other.GetShard(0, 0));
        Assert.Equal(new MatchShard("oak", IsSpent: false, Card: wolf), game.Match.CreateView(0).GetShard(0, 0));
        Assert.Equal(new MatchEvent { Kind = MatchEventKind.ShardPut, Side = 0, Group = "oak" }, happened);
        Assert.Null(game.Match.CreateView(side: null).GetShard(0, 0).Card);
    }

    /// <summary>Somebody who asks for a card of the other side always gets the same answer, whatever it is.</summary>
    [Fact]
    public void AskingForAHiddenCardTellsNothing()
    {
        TestMatch game = new();
        int[] hidden = [game.PutInHand(1, "fog"), game.PutInHand(1, "giant"), game.PutInHand(1, "feast")];
        MatchView view = game.Match.CreateView(0);

        Assert.All(hidden, card =>
        {
            Assert.Equal(MatchRefusal.NotInHand, view.Check(MatchChoice.Play(card)));
            Assert.Equal(MatchRefusal.NotInHand, view.Check(MatchChoice.PutShard(card)));
            Assert.Equal(MatchRefusal.NotOnOwnTable, view.Check(MatchChoice.Attack(card)));
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => game.Do(MatchChoice.Play(card)));
            Assert.Equal($"'Play {card}' is not allowed now: NotInHand. Ask Check before Do.", exception.Message);
        });
        Assert.All(game.Match.CreateView(1).Cards.Deck[0].Name, letter => Assert.Contains(letter, "card"));
    }

    /// <summary>What an ability takes from a deck is hidden like a card that is drawn. What is put away is open.</summary>
    [Fact]
    public void AbilitiesDoNotTellWhatTheyTakeFromADeck()
    {
        TestMatch game = new(
            TestCards.Trick("map", """{ "do": "findInDeck", "kinds": ["captain"] }, { "do": "addShardsFromDeck", "amount": 1 }, { "do": "putAwayFromDeck", "amount": 1, "player": "you" }"""));
        int before = game.Match.CreateView(1).EventCount;
        _ = game.Play(0, "map");
        MatchView own = game.Match.CreateView(0);
        MatchView other = game.Match.CreateView(1);
        MatchEvent Find(MatchView view, MatchEventKind kind)
        {
            return Enumerable.Range(before, view.EventCount - before).Select(view.GetEvent).Single(happened => happened.Kind == kind);
        }

        Assert.Equal("captain", Find(own, MatchEventKind.CardFound).Printed!.Kind);
        Assert.Equal(new MatchEvent { Kind = MatchEventKind.CardFound, Side = 0 }, Find(other, MatchEventKind.CardFound) with { Group = null });
        Assert.NotNull(Find(own, MatchEventKind.ShardAddedFromDeck).Card);
        Assert.Equal((null, null), (Find(other, MatchEventKind.ShardAddedFromDeck).Card, Find(other, MatchEventKind.ShardAddedFromDeck).Printed));
        Assert.Equal(Find(own, MatchEventKind.CardPutAwayFromDeck), Find(other, MatchEventKind.CardPutAwayFromDeck));
        Assert.Equal(Find(own, MatchEventKind.DeckShuffled), Find(other, MatchEventKind.DeckShuffled));
    }

    [Fact]
    public void OnlyTheSideThatChoosesIsToldWhatItCanDo()
    {
        TestMatch game = new();
        int wolf = game.PutOnTable(0, "wolf");
        MatchView own = game.Match.CreateView(0);
        MatchView other = game.Match.CreateView(1);
        MatchView watcher = game.Match.CreateView(side: null);
        List<int> found = [1];

        Assert.True(own.IsChoosing);
        Assert.NotEmpty(own.ListChoices());
        Assert.Empty(other.ListChoices());
        Assert.Empty(watcher.ListChoices());
        Assert.Equal(MatchRefusal.OtherSideChooses, other.Check(MatchChoice.EndTurn()));
        other.ListAttackers(found);
        Assert.Empty(found);
        own.ListAttackers(found);
        Assert.Equal([wolf], found);
        _ = Assert.Throws<InvalidOperationException>(() => watcher.CreateGuess(1));
        _ = Assert.Throws<ArgumentException>(() => game.Match.CreateCopy(1).FillWithGuess(watcher, new RandomNumbers(1)));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => game.Match.CreateView(2));
    }

    private static void ForManyMoments(Action<CardMatch, MatchView> check)
    {
        for (int number = 0; number < 12; number++)
        {
            CardMatch match = RandomMatches.Begin(number);
            RandomNumbers random = new(number);
            MatchView[] views = [match.CreateView(0), match.CreateView(1)];

            for (int choice = 0; !match.IsOver; choice++)
            {
                if (choice % 7 == 0)
                {
                    check(match, views[choice % 2]);
                }

                match.Do(RandomMatches.Choose(match, random));
            }
        }
    }
}
