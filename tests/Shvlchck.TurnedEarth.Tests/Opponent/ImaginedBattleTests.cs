// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Opponent;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.TurnedEarth.Tests.Rules;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests.Opponent;

public sealed class ImaginedBattleTests
{
    [Fact]
    public void HiddenGroundIsEasyAndNobodyStandsThere()
    {
        Battle battle = CreateHidden("A...,~b", Somebody("A", sight: 2), Somebody("b", sight: 1));

        ImaginedBattle imagined = new(new SideView(battle, Side.Villagers));

        Assert.Equal(1, imagined.Start.PieceCount);
        Assert.False(imagined.Knows(1));
        Assert.Equal(1, imagined.Start.Setup.Map.GetGround(new GridPlace(4, 0)).Steps);
        Assert.False(imagined.Start.Setup.Map.IsClosed(new GridPlace(5, 0)));

        // Somebody could be there, so the battle is not won.
        Assert.Null(imagined.Start.Winner);
    }

    [Fact]
    public void ItsNumbersMeanTheRealPeople()
    {
        Battle battle = CreateHidden("b....A.c", Somebody("b", sight: 1), Somebody("A", sight: 3), Somebody("c", sight: 1));
        SideView view = new(battle, Side.Villagers);
        ImaginedBattle imagined = new(view);

        Assert.Equal(2, imagined.Start.PieceCount);
        Assert.Equal(BattleCommand.Strike(1, 2), imagined.ToReal(BattleCommand.Strike(0, 1)));
        Assert.Equal(BattleCommand.EndTurn, imagined.ToReal(BattleCommand.EndTurn));
    }

    /// <summary>Whatever the side may do in the real battle, it may do in the imagined one, and the other way around.</summary>
    [Fact]
    public void TheSameCommandsArePossibleAsInTheRealBattle()
    {
        int compared = 0;

        Parallel.For(0, 1000, number =>
        {
            Battle battle = RandomBattles.Play(number, mostCommands: number % 40);

            if (battle.Winner is not null)
            {
                return;
            }

            ImaginedBattle imagined = new(new SideView(battle, battle.Turn));
            List<BattleCommand> real = [];
            List<BattleCommand> tried = [];
            new BattleRules(battle.Setup).ListCommands(battle, real);
            new BattleRules(imagined.Start.Setup).ListCommands(imagined.Start, tried);

            Assert.Equal(real.ToHashSet(), tried.Select(imagined.ToReal).ToHashSet());
            Interlocked.Add(ref compared, real.Count);
        });

        Assert.True(compared > 10_000, $"Only {compared} commands were compared.");
    }

    [Fact]
    public void TheNotesRememberWhereSomebodyWentOutOfSight()
    {
        Battle battle = CreateHidden("A.b.......", Somebody("A", sight: 3), Somebody("b", sight: 1));
        SideView view = new(battle, Side.Villagers);
        SideNotes notes = new(view);
        Assert.Equal([new GridPlace(2, 0)], notes.LastPlaces);

        battle.MoveTo(1, new GridPlace(8, 0));
        battle.LookAround();
        view.Update(battle);
        notes.Update(view);

        // They see that nobody is at the old place any more, and know nothing about the new one.
        Assert.Empty(notes.LastPlaces);
        Assert.Equal((1, 0), (notes.GetLastSeenInRound(new GridPlace(3, 0)), notes.GetLastSeenInRound(new GridPlace(8, 0))));
    }
}
