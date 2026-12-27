// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Opponent;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.TurnedEarth.Tests.Rules;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests.Opponent;

/// <summary>How the computer chooses what the badger announces.</summary>
public sealed class BadgerMindTests
{
    private const int TheBadger = 0;

    [Fact]
    public void ItGoesWhereItWouldHitSomebody()
    {
        Battle battle = CreateForRaiders("........\n........\nb....A..\n........", Badger(), Somebody("A"));

        BattleCommand command = Choose(battle);

        Assert.Equal(1, CountVillagersHit(battle, command));
    }

    [Fact]
    public void ItGoesWhereItWouldHitTwo()
    {
        Battle battle = CreateForRaiders("A.......\n........\n.....B..\nb....C..\n........", Badger(), Somebody("A"), Somebody("B"), Somebody("C"));

        Assert.Equal(2, CountVillagersHit(battle, Choose(battle)));
    }

    [Fact]
    public void ItLikesToHitWhoeverOneOfItsRaidersIsNear()
    {
        Battle battle = CreateForRaiders(
            "A.......\n........\n........\nb......B\n........\n........\n.......c", Badger(), Somebody("A"), Somebody("B"), Somebody("c"));

        BadgerHit hit = Assert.Single(FindHits(battle, Choose(battle)));

        Assert.Equal(2, hit.Piece);
    }

    [Fact]
    public void ItKeepsAwayFromADitchThatItSees()
    {
        Battle battle = CreateForRaiders("..........\n..........\nb..-..A...\n..........", Badger(), Somebody("A"));

        foreach (int seed in Enumerable.Range(0, 20))
        {
            BattleCommand command = Choose(battle, seed);
            Assert.False(CarryOut(battle, command, []).IsStuck, $"{command} ends in the ditch.");
        }
    }

    /// <summary>It is proud. So it chooses the same when a digger stands right beside its way.</summary>
    [Fact]
    public void ItNeverThinksOfADitchThatSomebodyCouldDig()
    {
        const string Drawing = "........\n........\nb....A..\n........";
        List<(BattleCommand, int)> withoutDigger = BadgerMind.Judge(CreateForRaiders(Drawing, Badger(), Somebody("A")));
        List<(BattleCommand, int)> withDigger = BadgerMind.Judge(CreateForRaiders(Drawing, Badger(), Digger("A", steps: 3)));

        Assert.NotEmpty(withoutDigger);
        Assert.Equal(withoutDigger, withDigger);
    }

    [Fact]
    public void ItSparesItsOwnRaiders()
    {
        // Both ways hit one villager, but on the left one a raider would be hit first.
        Battle battle = CreateForRaiders("...........\nA..c.b....B\n...........", Badger(), Somebody("A"), Somebody("B"), Somebody("c"));

        Assert.DoesNotContain(FindHits(battle, Choose(battle)), hit => battle.GetSide(hit.Piece) == Side.Raiders);
    }

    [Fact]
    public void ItRestsWhenThereIsNothingToAnnounce()
    {
        Battle battle = CreateForRaiders("======\nb=====\n=====A", Badger(), Somebody("A"));

        Assert.Equal(BattleCommand.Finish(TheBadger), Choose(battle));
    }

    [Fact]
    public void ChanceChoosesOnlyBetweenAlmostEqualOnes()
    {
        // A burst takes 50 less than a charge, because it takes one heart less.
        const int AlmostEqual = 70;
        PieceKind badger = Badger();
        PieceKind undecided = badger with { Badger = badger.Badger! with { Choosing = badger.Badger.Choosing with { AlmostEqual = AlmostEqual } } };
        Battle battle = CreateForRaiders("........\n........\nb....A..\n........", undecided, Somebody("A"));
        List<(BattleCommand Command, int Score)> all = BadgerMind.Judge(battle);
        int best = all.Max(choice => choice.Score);

        BattleCommand[] chosen = [.. Enumerable.Range(0, 100).Select(seed => Choose(battle, seed)).Distinct()];

        Assert.True(chosen.Length > 1);
        Assert.All(chosen, command => Assert.True(all.Single(choice => choice.Command == command).Score >= best - AlmostEqual));
    }

    /// <summary>What it chooses never depends on something that its side does not see.</summary>
    [Fact]
    public void ItKnowsOnlyWhatItsSideSees()
    {
        int compared = 0;

        Parallel.For(0, 400, number =>
        {
            Battle battle = RandomBattles.Play(RandomBattles.CreateWithBadger(number), number, mostCommands: 40);

            if (battle.Winner is not null
                || battle.Turn != Side.Raiders
                || battle.HasToCarryOut
                || BattleRules.CheckPiece(battle, battle.Setup.Badger) != Refusal.None)
            {
                return;
            }

            Battle other = battle.Copy();
            RandomBattles.ChangeWhatIsHidden(other, Side.Raiders, new Random(number));

            if (other.IsSameAs(battle))
            {
                return;
            }

            Interlocked.Increment(ref compared);
            Assert.Equal(Choose(battle, number), Choose(other, number));
        });

        Assert.True(compared > 20, $"Only {compared} were compared.");
    }

    private static Battle CreateForRaiders(string drawing, params ReadOnlySpan<PieceKind> kinds)
    {
        Battle battle = Create(drawing, kinds);
        new BattleRules(battle.Setup).Do(battle, BattleCommand.EndTurn);
        return battle;
    }

    private static BattleCommand Choose(Battle battle, int seed = 0)
    {
        return BadgerMind.Choose(new SideView(battle, Side.Raiders), new RandomNumbers(seed));
    }

    private static int CountVillagersHit(Battle battle, BattleCommand command)
    {
        return FindHits(battle, command).Count(hit => battle.GetSide(hit.Piece) == Side.Villagers);
    }

    private static List<BadgerHit> FindHits(Battle battle, BattleCommand command)
    {
        List<BadgerHit> hits = [];
        CarryOut(battle, command, hits);
        return hits;
    }

    /// <summary>Finds what would happen if nobody moved.</summary>
    private static BadgerDeed CarryOut(Battle battle, BattleCommand command, List<BadgerHit> hits)
    {
        Battle trial = battle.Copy();
        BattleRules.DoLastThing(trial, command);
        return Badgers.CarryOut(trial, hits);
    }
}
