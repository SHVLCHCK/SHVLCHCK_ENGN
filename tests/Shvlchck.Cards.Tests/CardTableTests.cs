// 270102_code
// 270102_documentation
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cards.Tests;

public sealed class CardTableTests
{
    [Fact]
    public void NoCardIsLostOrThereTwiceAfterThousandsOfMoves()
    {
        RandomNumbers random = new(7);
        CardTable table = TestTable.CreateDealt();
        int[] all = [.. Enumerable.Range(0, table.Deck.Count)];

        for (int move = 0; move < 20_000; move++)
        {
            TestTable.DoSomething(table, random);
            List<int> found = [];

            for (int place = 0; place < TestTable.Places.Count; place++)
            {
                Assert.Equal(table.Count(place), table.GetCards(place).Length);

                foreach (int card in table.GetCards(place))
                {
                    Assert.Equal(place, table.FindPlace(card));
                    found.Add(card);
                }
            }

            Assert.Equal(all, found.Order());
        }
    }

    [Fact]
    public void TheSameNumberShufflesTheSameWay()
    {
        int[] first = TestTable.CreateDealt(seed: 3).GetCards(TestTable.Deck).ToArray();
        Assert.Equal(first, TestTable.CreateDealt(seed: 3).GetCards(TestTable.Deck).ToArray());
        Assert.NotEqual(first, TestTable.CreateDealt(seed: 4).GetCards(TestTable.Deck).ToArray());
    }

    /// <summary>A deck that was played with is as good as a new one, or a recording would go another way after the first round.</summary>
    [Fact]
    public void GatheredCardsAreInTheOrderOfTheDeck()
    {
        CardTable table = TestTable.CreateDealt();
        table.SetSight(table.GetTop(TestTable.Deck)!.Value, CardSight.Everybody);
        table.Gather(TestTable.Deck);

        Assert.Equal(Enumerable.Range(0, 52), table.GetCards(TestTable.Deck).ToArray());
        Assert.All(Enumerable.Range(0, 52), card => Assert.Equal(CardSight.Nobody, table.GetSight(card)));
    }

    [Fact]
    public void ACardGoesToTheEndOrToAnIndex()
    {
        CardTable table = new(TestTable.CreateDeck(5), TestTable.Places);
        Assert.Equal(4, table.Draw(TestTable.Deck, TestTable.Pile));
        table.Move(0, TestTable.Pile);
        table.Move(2, TestTable.Pile, index: 0);
        Assert.Equal([2, 4, 0], table.GetCards(TestTable.Pile).ToArray());

        // In the same place, the index counts without the card itself.
        table.Move(2, TestTable.Pile, index: 2);
        Assert.Equal([4, 0, 2], table.GetCards(TestTable.Pile).ToArray());
        Assert.Equal(2, table.GetTop(TestTable.Pile));
        Assert.Equal([1, 3], table.GetCards(TestTable.Deck).ToArray());
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => table.Move(1, TestTable.Pile, index: 4));
        Assert.Equal(TestTable.Deck, table.FindPlace(1));
    }

    [Fact]
    public void AnEmptyPlaceGivesNothing()
    {
        CardTable table = new(TestTable.CreateDeck(1), TestTable.Places);
        Assert.Null(table.Draw(TestTable.Pile, TestTable.NearHand));
        Assert.Null(table.GetTop(TestTable.Pile));
    }

    [Fact]
    public void SightFollowsThePlaceUnlessTheGameSaysOtherwise()
    {
        CardTable table = new(TestTable.CreateDeck(5), TestTable.Places);
        Assert.False(table.CanSee(0, TestTable.Near));

        table.Move(0, TestTable.NearHand);
        Assert.Equal((true, false, false), (table.CanSee(0, TestTable.Near), table.CanSee(0, TestTable.Far), table.CanSee(0, side: null)));

        table.Move(0, TestTable.Pile, sight: CardSight.Nobody);
        Assert.False(table.CanSee(0, TestTable.Near));
        table.SetSight(0, CardSight.Everybody);
        Assert.True(table.CanSee(0, side: null));

        // The next place begins with what is usual there.
        table.Move(0, TestTable.Deck);
        Assert.False(table.CanSee(0, TestTable.Near));
    }

    [Fact]
    public void OnlyAPlaceWithAnOwnerCanBeSeenByItsOwner()
    {
        Assert.Contains(
            "'chest' needs an owner",
            Assert.Throws<ArgumentException>(() => new CardTable(TestTable.CreateDeck(), [new CardPlace("chest", CardSight.Owner)])).Message);
        CardTable table = new(TestTable.CreateDeck(), TestTable.Places);
        Assert.Contains("'pile' has no owner", Assert.Throws<ArgumentException>(() => table.Move(0, TestTable.Pile, sight: CardSight.Owner)).Message);
        Assert.Equal(TestTable.Deck, table.FindPlace(0));
        _ = Assert.Throws<ArgumentException>(() => new CardTable(TestTable.CreateDeck(), []));
    }

    [Fact]
    public void TwoCardsChangePlacesAndTheSightStays()
    {
        CardTable table = TestTable.CreateDealt();
        int inHand = table.GetCards(TestTable.NearHand)[1];
        int inDeck = table.GetCards(TestTable.Deck)[7];
        int beside = table.GetCards(TestTable.NearHand)[3];
        table.SetSight(inHand, CardSight.Everybody);
        CardView view = new(table, TestTable.Far);
        int moves = view.MoveCount;

        table.Exchange(inHand, inDeck);
        view.Look(table);
        Assert.Equal((inDeck, inHand), (table.GetCards(TestTable.NearHand)[1], table.GetCards(TestTable.Deck)[7]));
        Assert.Equal((TestTable.NearHand, TestTable.Deck), (table.FindPlace(inDeck), table.FindPlace(inHand)));
        Assert.Equal((CardSight.Everybody, CardSight.Nobody), (table.GetSight(inDeck), table.GetSight(inHand)));
        Assert.Equal((moves, 5), (view.MoveCount, table.Count(TestTable.NearHand)));

        table.Exchange(inDeck, beside);
        Assert.Equal([beside, inDeck], [table.GetCards(TestTable.NearHand)[1], table.GetCards(TestTable.NearHand)[3]]);
        int[] before = table.GetCards(TestTable.NearHand).ToArray();
        table.Exchange(beside, beside);
        Assert.Equal(before, table.GetCards(TestTable.NearHand).ToArray());
    }

    [Fact]
    public void ACopyIsTheSameAndThenGoesItsOwnWay()
    {
        CardTable table = TestTable.CreateDealt();
        CardTable copy = new(table.Deck, TestTable.Places);
        copy.CopyFrom(table);
        Assert.All(Enumerable.Range(0, 4), place => Assert.Equal(table.GetCards(place).ToArray(), copy.GetCards(place).ToArray()));

        _ = copy.Draw(TestTable.Deck, TestTable.Pile);
        Assert.Equal(0, table.Count(TestTable.Pile));
        _ = Assert.Throws<ArgumentException>(() => copy.CopyFrom(new CardTable(TestTable.CreateDeck(), TestTable.Places)));
    }

    [Fact]
    public void ATableThatFollowsShowsTheMovesToo()
    {
        CardTable table = TestTable.CreateDealt();
        CardTable later = new(table.Deck, TestTable.Places);
        later.Follow(table);
        CardView view = new(later, TestTable.Near);
        int before = view.MoveCount;
        _ = table.Draw(TestTable.Deck, TestTable.NearHand);
        view.Look(later);
        Assert.Equal(before, view.MoveCount);

        later.Follow(table);
        view.Look(later);
        Assert.Equal((before + 1, TestTable.NearHand), (view.MoveCount, view.GetMove(before).To));
        Assert.All(Enumerable.Range(0, 4), place => Assert.Equal(table.GetCards(place).ToArray(), later.GetCards(place).ToArray()));
    }

    [Fact]
    public void PlayingMakesNoGarbage()
    {
        CardTable table = TestTable.CreateDealt();
        CardTable copy = new(table.Deck, TestTable.Places);
        CardView view = new(table, TestTable.Near);
        RandomNumbers random = new(5);

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int move = 0; move < 200; move++)
            {
                TestTable.DoSomething(table, random);
                view.Look(table);
                copy.CopyFrom(table);
                copy.FillWithGuess(view, random);
            }
        });
    }
}
