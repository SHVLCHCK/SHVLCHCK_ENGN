// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Tests.Shared;
using static Shvlchck.CallASpade.Tests.Rules.TestDuels;

namespace Shvlchck.CallASpade.Tests.Rules;

/// <summary>Plays thousands of duels with any allowed cards, and checks after each card what must always be true.</summary>
public sealed class RandomDuelTests
{
    private const int DuelsWithEachGuest = 1000;

    /// <summary>With each guest's cards, and without any.</summary>
    public static TheoryData<int> GuestCards =>
    [
        (int)CardKind.HoneyCake,
        (int)CardKind.Bees,
        (int)CardKind.Hammer,
        (int)CardKind.Spectacles,
        (int)CardKind.Claw,
        (int)CardKind.Heap,
    ];

    [Theory]
    [MemberData(nameof(GuestCards))]
    public void EveryDuelEndsAndKeepsAllCards(int guestCard)
    {
        DuelSetup setup = CreateFullSetup((CardKind)guestCard);

        for (int seed = 1; seed <= DuelsWithEachGuest; seed++)
        {
            Duel duel = Duel.Deal(setup, seed, (Side)(seed % 2));
            RandomNumbers choices = new(seed);
            AssertEverythingIsInOnePlace(duel);

            // Each card is played once, so a duel cannot take more commands than there are cards.
            for (int count = 0; count < setup.Cards.Count && !duel.IsOver; count++)
            {
                PlayAnyCard(duel, choices);
                AssertEverythingIsInOnePlace(duel);
            }

            Assert.True(duel.IsOver);
            Assert.NotNull(duel.Winner);
        }
    }

    [Theory]
    [MemberData(nameof(GuestCards))]
    public void ThePreviewIsAlwaysWhatHappensAndACopyNeverChangesItsOriginal(int guestCard)
    {
        DuelSetup setup = CreateFullSetup((CardKind)guestCard);
        Duel original = new(setup);
        Duel attempt = new(setup);

        for (int seed = 1; seed <= DuelsWithEachGuest / 10; seed++)
        {
            Duel duel = Duel.Deal(setup, seed, Side.Near);
            RandomNumbers choices = new(seed);

            while (!duel.IsOver)
            {
                original.CopyFrom(duel);

                foreach (DuelCommand command in ListCommands(duel))
                {
                    PlayOutcome preview = DuelRules.Foresee(duel, command);
                    Assert.True(duel.IsSameAs(original));
                    attempt.CopyFrom(duel);
                    DuelRules.Play(attempt, command);
                    AssertHappened(preview, duel, attempt);
                    Assert.True(duel.IsSameAs(original));
                    Assert.False(attempt.IsSameAs(original));
                }

                PlayAnyCard(duel, choices);
            }
        }
    }

    [Theory]
    [MemberData(nameof(GuestCards))]
    public void TheSameNumberAndCommandsGiveTheSameDuel(int guestCard)
    {
        DuelSetup setup = CreateFullSetup((CardKind)guestCard);

        for (int seed = 1; seed <= DuelsWithEachGuest / 10; seed++)
        {
            Duel first = Duel.Deal(setup, seed, Side.Far);
            Duel second = Duel.Deal(setup, seed, Side.Far);
            RandomNumbers choices = new(seed);

            while (!first.IsOver)
            {
                Assert.True(first.IsSameAs(second));
                DuelCommand command = PlayAnyCard(first, choices);
                DuelRules.Play(second, command);
            }

            Assert.True(first.IsSameAs(second));
            Assert.False(first.IsSameAs(Duel.Deal(setup, seed, Side.Far)));
        }
    }

    [Theory]
    [MemberData(nameof(GuestCards))]
    public void ASideNeverKnowsWhatIsHidden(int guestCard)
    {
        DuelSetup setup = CreateFullSetup((CardKind)guestCard);
        SideView view = new(setup, Side.Near);

        for (int seed = 1; seed <= DuelsWithEachGuest / 10; seed++)
        {
            Duel duel = Duel.Deal(setup, seed, Side.Near);
            RandomNumbers choices = new(seed);

            while (!duel.IsOver)
            {
                view.Update(duel);
                bool maySeeOtherHand = duel.IsOtherHandSeen && duel.Turn == Side.Near;
                Assert.Equal(duel.GetHand(Side.Near), view.GetHand());
                Assert.Equal(maySeeOtherHand ? duel.GetHand(Side.Far) : [], view.GetOtherHand());
                Assert.Equal(duel.GetHand(Side.Far).Length, view.OtherHandCount);
                Assert.Equal(duel.GetPlayed(), view.GetPlayed());
                PlayAnyCard(duel, choices);
            }

            view.Update(duel);
            Assert.True(view.IsOver);
            Assert.Equal(duel.Winner, view.Winner);
        }
    }

    [Fact]
    public void CopyingListingAndPlayingMakesNoGarbage()
    {
        DuelSetup setup = CreateFullSetup(CardKind.Claw);
        Duel duel = Duel.Deal(setup, seed: 5, Side.Near);
        Duel copy = new(setup);
        SideView view = new(setup, Side.Near);
        List<DuelCommand> commands = new(200);

        GarbageCheck.AssertMakesNone(() =>
        {
            copy.CopyFrom(duel);

            while (!copy.IsOver)
            {
                commands.Clear();
                DuelRules.ListCommands(copy, commands);
                DuelRules.Play(copy, commands[commands.Count / 2]);
                view.Update(copy);
            }
        });
    }

    [Fact]
    public void OtherNumbersGiveOtherDuels()
    {
        DuelSetup setup = CreateFullSetup(CardKind.Bees);
        HashSet<string> hands = [];

        for (int seed = 1; seed <= 100; seed++)
        {
            hands.Add(string.Join(' ', Duel.Deal(setup, seed, Side.Near).GetHand(Side.Near).ToArray()));
        }

        Assert.True(hands.Count > 90);
    }

    [Fact]
    public void ADuelGoesOnWithOtherNumbersForItsCards()
    {
        DuelSetup setup = CreateFullSetup(CardKind.Hammer);
        DuelSetup deeper = setup with { Numbers = setup.Numbers with { HammerDepth = 3 } };
        Duel duel = Duel.Deal(setup, seed: 3, Side.Near);
        PlayAnyCard(duel, new RandomNumbers(1));

        Assert.True(deeper.CanTakeOver(setup));
        Duel continued = duel.ContinueWith(deeper);

        Assert.True(continued.IsSameAs(duel));
        Assert.Equal(3, continued.Setup.Numbers.HammerDepth);
        Assert.False(CreateFullSetup(CardKind.Claw).CanTakeOver(setup));
    }

    private static DuelCommand PlayAnyCard(Duel duel, RandomNumbers choices)
    {
        List<DuelCommand> commands = ListCommands(duel);
        Assert.NotEmpty(commands);
        DuelCommand command = commands[choices.NextInteger(0, commands.Count - 1)];
        DuelRules.Play(duel, command);
        return command;
    }

    private static void AssertEverythingIsInOnePlace(Duel duel)
    {
        List<byte> cards = [.. duel.GetHand(Side.Near), .. duel.GetHand(Side.Far), .. duel.GetPlayed(), .. duel.GetDeck()];
        cards.Sort();
        Assert.Equal(duel.Setup.Cards.Count, cards.Count);
        Assert.All(cards.Index(), entry => Assert.Equal(entry.Index, entry.Item));

        int inHoles = Enumerable.Range(0, Duel.HoleCount).Count(hole => duel.GetHole(hole).HasTreasure);
        int[] owned = [.. Enumerable.Range(0, duel.Setup.Treasures.Count).Where(treasure => duel.GetOwner(treasure) is not null)];
        Assert.Equal(duel.Setup.Treasures.Count, inHoles + owned.Length + duel.HiddenTreasureCount);
        Assert.DoesNotContain(owned, treasure => Enumerable.Range(0, Duel.HoleCount).Any(hole => duel.GetHole(hole).Treasure == treasure));
    }

    /// <summary>Compares what was promised with what is different on the table.</summary>
    private static void AssertHappened(in PlayOutcome preview, Duel before, Duel after)
    {
        int[] honey = [before.GetHoney(Side.Near), before.GetHoney(Side.Far)];

        for (int number = 0; number < Duel.HoleCount; number++)
        {
            HoleChange change = preview.Holes[number];
            Hole hole = after.GetHole(number);

            if (change.EmptiesHole)
            {
                Side owner = change.Kind == HoleChangeKind.Takes ? preview.Side : preview.Side.GetOther();
                honey[(int)owner] += change.Worth;
                Assert.Equal(owner, after.GetOwner(before.GetHole(number).Treasure));
                Assert.NotEqual(before.GetHole(number).Treasure, hole.Treasure);
                Assert.Equal(0, hole.Dug);
            }
            else if (change.Kind == HoleChangeKind.None)
            {
                Assert.Equal(before.GetHole(number), hole);
            }
            else
            {
                Assert.Equal((change.Dug, change.Depth, change.Worth), (hole.Dug, hole.Depth, hole.Worth));
            }
        }

        Assert.Equal(honey[0], after.GetHoney(Side.Near));
        Assert.Equal(honey[1], after.GetHoney(Side.Far));
        Assert.Equal(preview.EndsDuel, after.IsOver);
        Assert.Equal(preview.PlaysOnceMore, after.MustPlayOnceMore);
        Assert.Equal(preview.PlaysOnceMore, !after.IsOver && after.TurnNumber == before.TurnNumber);
    }
}
