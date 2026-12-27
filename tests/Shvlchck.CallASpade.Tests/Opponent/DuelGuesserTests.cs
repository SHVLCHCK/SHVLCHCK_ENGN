// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Games.CallASpade.Rules;
using static Shvlchck.CallASpade.Tests.Rules.TestDuels;

namespace Shvlchck.CallASpade.Tests.Opponent;

public sealed class DuelGuesserTests
{
    /// <summary>A guess that could not be true would mean that the computer knows too much, or has forgotten what it has seen.</summary>
    [Theory]
    [InlineData((int)CardKind.Spectacles)]
    [InlineData((int)CardKind.Bees)]
    public void EveryGuessLooksExactlyLikeTheRealDuelFromItsSide(int guestCard)
    {
        DuelSetup setup = CreateFullSetup((CardKind)guestCard);
        DuelGuesser guesser = new(setup);
        Duel[] guesses = [new(setup), new(setup), new(setup)];

        for (int seed = 1; seed <= 60; seed++)
        {
            Duel duel = Duel.Deal(setup, seed, (Side)(seed % 2));
            RandomNumbers choices = new(seed);

            while (!duel.IsOver)
            {
                SideView view = See(duel, duel.Turn);
                guesser.Guess(view, choices, guesses);
                Assert.All(guesses, guess =>
                {
                    AssertSame(view, See(guess, duel.Turn));
                    AssertHasEverythingOnce(guess);
                });
                DuelRules.Play(duel, choices.Pick(ListCommands(duel)));
            }
        }
    }

    [Fact]
    public void AGuessCanBePlayedToItsEnd()
    {
        DuelSetup setup = CreateFullSetup(CardKind.Hammer);
        Duel duel = Duel.Deal(setup, seed: 4, Side.Near);
        RandomNumbers random = new(9);
        Duel guess = new(setup);

        for (int count = 0; count < 20; count++)
        {
            DuelRules.Play(duel, random.Pick(ListCommands(duel)));
            new DuelGuesser(setup).Guess(See(duel, duel.Turn), random, [guess]);

            while (!guess.IsOver)
            {
                DuelRules.Play(guess, random.Pick(ListCommands(guess)));
                AssertHasEverythingOnce(guess);
            }
        }
    }

    [Fact]
    public void GuessesAreDifferentAndDoNotTellTheRealNumber()
    {
        DuelSetup setup = CreateFullSetup(CardKind.Claw);
        Duel duel = Duel.Deal(setup, seed: 7, Side.Near);
        Duel[] guesses = [.. Enumerable.Range(0, 20).Select(_ => new Duel(setup))];

        new DuelGuesser(setup).Guess(See(duel, Side.Near), new RandomNumbers(1), guesses);

        Assert.True(guesses.Select(guess => string.Join(' ', guess.GetHand(Side.Far).ToArray())).Distinct().Count() > 15);
        Assert.All(guesses, guess => Assert.Equal(0, guess.Seed));
    }

    [Fact]
    public void AGuessWithTheWrongNumberOfCardsIsRefused()
    {
        DuelSetup setup = CreateFullSetup(CardKind.Claw);
        SideView view = See(Duel.Deal(setup, seed: 7, Side.Near), Side.Near);

        Assert.Throws<ArgumentException>(() => new Duel(setup).Imagine(view, [1, 2, 3], new byte[view.HiddenTreasureCount]));
    }

    private static SideView See(Duel duel, Side side)
    {
        SideView view = new(duel.Setup, side);
        view.Update(duel);
        return view;
    }

    private static void AssertSame(SideView expected, SideView actual)
    {
        Assert.Equal(expected.GetHand(), actual.GetHand());
        Assert.Equal(expected.GetOtherHand(), actual.GetOtherHand());
        Assert.Equal(expected.GetPlayed(), actual.GetPlayed());
        Assert.Equal(
            (expected.Turn, expected.Beginner, expected.TurnNumber, expected.MustPlayOnceMore, expected.IsOtherHandSeen, expected.Winner),
            (actual.Turn, actual.Beginner, actual.TurnNumber, actual.MustPlayOnceMore, actual.IsOtherHandSeen, actual.Winner));
        Assert.Equal(
            (expected.OtherHandCount, expected.DeckCount, expected.HiddenTreasureCount, expected.GetHoney(Side.Near), expected.GetHoney(Side.Far)),
            (actual.OtherHandCount, actual.DeckCount, actual.HiddenTreasureCount, actual.GetHoney(Side.Near), actual.GetHoney(Side.Far)));

        for (int hole = 0; hole < Duel.HoleCount; hole++)
        {
            Assert.Equal((expected.GetHole(hole), expected.IsOpen(hole)), (actual.GetHole(hole), actual.IsOpen(hole)));
        }

        for (int treasure = 0; treasure < expected.Setup.Treasures.Count; treasure++)
        {
            Assert.Equal(expected.GetOwner(treasure), actual.GetOwner(treasure));
        }
    }

    private static void AssertHasEverythingOnce(Duel duel)
    {
        List<byte> cards = [.. duel.GetHand(Side.Near), .. duel.GetHand(Side.Far), .. duel.GetPlayed(), .. duel.GetDeck()];
        Assert.Equal(duel.Setup.Cards.Count, cards.Distinct().Count());
        Assert.Equal(duel.Setup.Cards.Count, cards.Count);
    }
}
