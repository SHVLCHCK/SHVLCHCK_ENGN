// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Cards.Tests;

/// <summary>A side never gets to know more than it may. Everything that shows or plays cards relies on it.</summary>
public sealed class CardViewTests
{
    [Theory]
    [InlineData(TestTable.Near)]
    [InlineData(TestTable.Far)]
    [InlineData(null)]
    public void AHiddenCardHasNoName(int? side)
    {
        RandomNumbers random = new(11);
        CardTable table = TestTable.CreateDealt();
        CardView view = new(table, side);

        for (int move = 0; move < 5_000; move++)
        {
            TestTable.DoSomething(table, random);
            view.Look(table);

            for (int place = 0; place < TestTable.Places.Count; place++)
            {
                int[] cards = table.GetCards(place).ToArray();
                Assert.Equal(cards.Select(card => table.CanSee(card, side) ? card : (int?)null), view.GetCards(place).ToArray());
                Assert.Equal(cards.Length, view.Count(place));
            }
        }
    }

    /// <summary>Two games that differ only in what is hidden have to look the same in everything that the view says.</summary>
    [Fact]
    public void WhatIsHiddenChangesNothingInAView()
    {
        CardTable table = new(TestTable.CreateDeck(), TestTable.Places);
        CardTable other = new(table.Deck, TestTable.Places);
        other.Move(51, TestTable.Deck, index: 0);

        foreach (CardTable each in new[] { table, other })
        {
            _ = each.Draw(TestTable.Deck, TestTable.FarHand);
            _ = each.Draw(TestTable.Deck, TestTable.Pile, CardSight.Nobody);
        }

        CardView view = new(table, TestTable.Near);
        CardView otherView = new(other, TestTable.Near);
        Assert.NotEqual(table.GetCards(TestTable.FarHand).ToArray(), other.GetCards(TestTable.FarHand).ToArray());
        Assert.Equal(WriteDown(view), WriteDown(otherView));
    }

    [Fact]
    public void AViewKeepsWhatItSawUntilItLooksAgain()
    {
        CardTable table = TestTable.CreateDealt();
        CardView view = new(table, TestTable.Near);
        int? drawn = table.Draw(TestTable.Deck, TestTable.NearHand);
        Assert.Equal(5, view.Count(TestTable.NearHand));
        view.Look(table);
        Assert.Equal(drawn, view.GetTop(TestTable.NearHand));
        Assert.Null(view.GetTop(TestTable.Deck));
        Assert.Null(view.GetTop(TestTable.Pile));
        _ = Assert.Throws<ArgumentException>(() => view.Look(TestTable.CreateDealt()));
    }

    /// <summary>Everybody sees the way of a card, but not where it was in the hand of somebody else.</summary>
    [Fact]
    public void AMoveSaysOnlyWhatEverybodySaw()
    {
        CardTable table = TestTable.CreateDealt();
        CardView near = new(table, TestTable.Near);
        CardView far = new(table, TestTable.Far);
        int before = near.MoveCount;
        table.Move(table.GetCards(TestTable.FarHand)[3], TestTable.Pile);
        _ = table.Draw(TestTable.Deck, TestTable.FarHand);
        near.Look(table);
        far.Look(table);

        Assert.Equal(before + 2, near.MoveCount);
        Assert.Equal(new CardMove(TestTable.FarHand, null, TestTable.Pile, 0), near.GetMove(before));
        Assert.Equal(new CardMove(TestTable.Deck, 41, TestTable.FarHand, null), near.GetMove(before + 1));
        Assert.Equal(new CardMove(TestTable.FarHand, 3, TestTable.Pile, 0), far.GetMove(before));
        Assert.Equal(new CardMove(TestTable.Deck, 41, TestTable.FarHand, 4), far.GetMove(before + 1));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => near.GetMove(before + 2));
    }

    /// <summary>A table with other owners would name cards that the side must not see.</summary>
    [Fact]
    public void ATableWithOtherPlacesIsRefusedEverywhere()
    {
        CardTable table = TestTable.CreateDealt();
        CardView view = new(table, TestTable.Near);

        foreach (CardPlace[] places in (CardPlace[][])
        [
            [.. TestTable.Places.Select(place => place.Name == "near hand" ? place with { Owner = TestTable.Far } : place)],
            [.. TestTable.Places.Select(place => place.Name == "far hand" ? place with { Sight = CardSight.Everybody } : place)],
            [.. TestTable.Places.Reverse()],
        ])
        {
            CardTable other = new(table.Deck, places);
            string before = WriteDown(view);

            _ = Assert.Throws<ArgumentException>(() => view.Look(other));
            _ = Assert.Throws<ArgumentException>(() => other.CopyFrom(table));
            _ = Assert.Throws<ArgumentException>(() => other.FillWithGuess(view, new RandomNumbers(1)));
            Assert.Equal(before, WriteDown(view));
            Assert.Equal(52, other.Count(0));
        }

        // The same places in another list are the same.
        view.Look(new CardTable(table.Deck, [.. TestTable.Places]));
    }

    /// <summary>The new game can have as many moves as the old one had, or more, before anybody looks.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    public void AfterATableIsFilledAnewOnlyItsNewMovesCount(int newMoves)
    {
        CardTable table = new(TestTable.CreateDeck(10), TestTable.Places);
        table.Move(0, TestTable.Pile);
        table.Move(1, TestTable.Pile);
        CardView view = new(table, TestTable.Near);

        table.CopyFrom(new CardTable(table.Deck, TestTable.Places));

        for (int move = 0; move < newMoves; move++)
        {
            table.Move(9 - move, TestTable.Pile);
        }

        view.Look(table);
        CardView fresh = new(table, TestTable.Near);
        Assert.Equal((newMoves, 0), (view.MoveCount, view.OldestMove));
        Assert.All(Enumerable.Range(0, newMoves), move => Assert.Equal(fresh.GetMove(move), view.GetMove(move)));
    }

    [Fact]
    public void OnlyTheLastMovesAreKept()
    {
        CardTable table = new(TestTable.CreateDeck(2), TestTable.Places);
        CardView view = new(table, TestTable.Near);

        for (int move = 0; move < 50; move++)
        {
            table.Move(0, move % 2 == 0 ? TestTable.Pile : TestTable.Deck);
        }

        view.Look(table);
        Assert.Equal((50, 42), (view.MoveCount, view.OldestMove));
        Assert.Equal(TestTable.Pile, view.GetMove(49).From);
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => view.GetMove(41));
    }

    [Fact]
    public void AGuessHasEverythingThatIsSeenAndMixesTheRest()
    {
        CardTable table = TestTable.CreateDealt();
        table.Move(table.GetCards(TestTable.FarHand)[0], TestTable.Pile);
        table.SetSight(table.GetCards(TestTable.FarHand)[2], CardSight.Everybody);
        CardView view = new(table, TestTable.Near);
        CardTable guess = new(table.Deck, TestTable.Places);
        RandomNumbers random = new(9);
        HashSet<int> guessedInHand = [];

        for (int attempt = 0; attempt < 300; attempt++)
        {
            guess.FillWithGuess(view, random);
            Assert.Equal(WriteDown(view), WriteDown(new CardView(guess, TestTable.Near)));
            Assert.Equal(Enumerable.Range(0, 52), Enumerable.Range(0, 4).SelectMany(place => guess.GetCards(place).ToArray()).Order());
            guessedInHand.UnionWith(guess.GetCards(TestTable.FarHand).ToArray());
        }

        // Any card could be in the other hand that the side does not see elsewhere: 52 without its own five and the one on the pile.
        Assert.Equal(52 - 6, guessedInHand.Count);
    }

    private static string WriteDown(CardView view)
    {
        IEnumerable<string> places = Enumerable.Range(0, view.Places.Count).Select(place => string.Join(
            ' ', view.GetCards(place).ToArray().Select((card, index) => $"{card?.ToString() ?? "?"}{view.GetSight(place, index)}")));
        return string.Join('\n', places);
    }
}
