// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Grids;
using Shvlchck.Tests.Shared;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests.Rules;

public sealed class BattleTests
{
    [Fact]
    public void CopyingAndTryingCommandsMakesNoGarbage()
    {
        Battle battle = new(TestFiles.Game.Battle);
        Battle copy = battle.Copy();
        BattleRules rules = new(battle.Setup);
        List<BattleCommand> commands = [];

        GarbageCheck.AssertMakesNone(() =>
        {
            rules.ListCommands(battle, commands);

            foreach (BattleCommand command in commands)
            {
                copy.CopyFrom(battle);
                rules.Do(copy, command);
            }
        });
    }

    [Fact]
    public void ACopyOfAnotherBattleIsAMistake()
    {
        Battle first = Create("A.b", Somebody("A"), Somebody("b"));
        Battle second = Create("A.b", Somebody("A"), Somebody("b"));

        Assert.Throws<ArgumentException>(() => first.CopyFrom(second));
        Assert.False(first.IsSameAs(second));
    }

    [Fact]
    public void ABattleGoesOnWithOtherNumbers()
    {
        Battle battle = Create("Ab.c", Somebody("A", strikes: 3), Somebody("b", hearts: 5), Somebody("c"));
        BattleRules rules = new(battle.Setup);
        rules.Do(battle, BattleCommand.Strike(0, 1));
        rules.Do(battle, BattleCommand.Go(2, new GridPlace(2, 0)));

        Battle more = battle.ContinueWith(ChangeHearts(battle.Setup, 7));
        Battle fewer = battle.ContinueWith(ChangeHearts(battle.Setup, 2));

        // Three hearts are lost, also when there are fewer than that now.
        Assert.Equal((4, 1), (more.GetPiece(1).Hearts, fewer.GetPiece(1).Hearts));
        Assert.Equal(battle.GetPiece(2).Place, more.GetPiece(2).Place);
        Assert.Equal(2, more.FindPieceAt(new GridPlace(2, 0)));
        Assert.Equal((Side.Raiders, 1), (more.Turn, more.Round));
    }

    [Fact]
    public void WhoeverIsOutStaysOutWithOtherNumbers()
    {
        Battle battle = Create("Ab.c", Somebody("A", strikes: 5), Somebody("b", hearts: 5), Somebody("c"));
        new BattleRules(battle.Setup).Do(battle, BattleCommand.Strike(0, 1));

        Assert.True(battle.ContinueWith(ChangeHearts(battle.Setup, 9)).GetPiece(1).IsOut);
    }

    [Theory]
    [InlineData("A..b", true)]
    [InlineData("A,.b", true)]
    [InlineData("A#.b", false)]
    [InlineData("A.b.", false)]
    [InlineData("A..b.", false)]
    public void ABattleGoesOnOnlyWithTheSamePeopleAndTheSameWalls(string newDrawing, bool canGoOn)
    {
        Battle battle = Create("A..b", Somebody("A"), Somebody("b"));
        BattleSetup newSetup = Create(newDrawing, Somebody("A"), Somebody("b")).Setup;

        Assert.Equal(canGoOn, newSetup.CanTakeOver(battle.Setup));

        if (!canGoOn)
        {
            Assert.Throws<ArgumentException>(() => battle.ContinueWith(newSetup));
        }
    }

    [Fact]
    public void AnImpossibleBattleNamesAllReasons()
    {
        PieceKind large = Somebody("A", size: 2);
        BattleSetup possible = Create("A.b\n...", Somebody("A"), Somebody("b")).Setup;
        BattleSetup impossible = possible with
        {
            Pieces =
            [
                new BattlePiece("Badger", large, Side.Villagers, new GridPlace(2, 0)),
                new BattlePiece("Rat", large with { Size = 1 }, Side.Villagers, new GridPlace(2, 0)),
            ],
        };

        ArgumentException exception = Assert.Throws<ArgumentException>(() => new Battle(impossible));

        Assert.Contains("The raiders have nobody on the map.", exception.Message);
        Assert.Contains("Badger needs 2 by 2 tiles, but nobody can stand on a tile outside the map.", exception.Message);
        Assert.Contains("Rat and Badger share a tile.", exception.Message);
    }

    private static BattleSetup ChangeHearts(BattleSetup setup, int hearts)
    {
        return setup with { Pieces = [.. setup.Pieces.Select(piece => piece with { Kind = piece.Kind with { Hearts = hearts } })] };
    }
}
