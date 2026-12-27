// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Opponent;
using Shvlchck.Games.TurnedEarth.Rules;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests.Opponent;

/// <summary>Small made-up situations in which everybody can see what is right. Every level has to find it.</summary>
public sealed class ObviousSituationTests
{
    public static TheoryData<string> Levels => [.. Enum.GetNames<ComputerLevel>()];

    [Theory]
    [MemberData(nameof(Levels))]
    public void SomebodyWithOneHeartIsDrivenOff(string level)
    {
        // Both are as near as each other.
        Battle battle = Create("B..a..C", Somebody("a"), Somebody("B"), Somebody("C", hearts: 1));
        LetRaidersPlay(battle, level);

        Assert.True(battle.GetPiece(2).IsOut);
        Assert.Equal(5, battle.GetPiece(1).Hearts);
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void NobodyChargesIntoADitchThatTheySee(string level)
    {
        Battle battle = Create(
            """
            ......
            a.-..B
            ......
            """,
            Charger("a", reach: 5, steps: 5),
            Somebody("B", steps: 0));
        ComputerTurn turn = LetRaidersPlay(battle, level);

        // From another row the way is free.
        Assert.Contains(turn.Commands, command => command.Kind == CommandKind.Strike);
        Assert.False(battle.GetPiece(0).IsHeld || battle.GetPiece(0).IsDazed);

        // The edge of the map costs one more heart than the blow.
        Assert.Equal(2, battle.GetPiece(1).Hearts);
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void AWallIsNoObstacleForWhoeverGoesAroundIt(string level)
    {
        Battle battle = Create(
            """
            .......
            ..###..
            a.#.#.B
            ..#.#..
            ..#.#..
            """,
            Somebody("a", steps: 3),
            Somebody("B", steps: 0));
        ComputerBattle computers = new(battle);
        List<GridPlace> places = [];

        while (battle.GetPiece(1).Hearts == 5)
        {
            computers.PlayTurn(ComputerBattle.GetSettings(Enum.Parse<ComputerLevel>(level)));
            places.Add(battle.GetPiece(0).Place);
            Assert.True(battle.Round < 6, $"They are still on the way: {string.Join(' ', places)}");
        }
    }

    [Theory]
    [InlineData("Normal")]
    [InlineData("Hard")]
    public void WhoeverThinksAboutTheAnswerStaysOutOfReach(string level)
    {
        // Nobody can strike in this turn, and whoever goes near with their last heart is struck first.
        Battle battle = Create("a......B", Somebody("a", hearts: 1, steps: 3), Somebody("B", steps: 3, strikes: 3));
        LetRaidersPlay(battle, level);

        Assert.True(battle.GetPiece(0).Place.GetStepsTo(battle.GetPiece(1).Place) > 4, $"They went to {battle.GetPiece(0).Place}.");
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void ItLeadsTheVillagersTheSameWay(string level)
    {
        Battle battle = Create("b..A..c", Somebody("A"), Somebody("b"), Somebody("c", hearts: 1));

        new ComputerBattle(battle).PlayTurn(ComputerBattle.GetSettings(Enum.Parse<ComputerLevel>(level)));

        Assert.True(battle.GetPiece(2).IsOut);
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void AHurtFriendIsFed(string level)
    {
        // The other one is behind water, so nobody can strike.
        Battle battle = Create("AB~~~~~c", Feeder("A"), Somebody("B"), Somebody("c"));
        battle.Change(1, battle.GetPiece(1) with { Hearts = 2 });

        new ComputerBattle(battle).PlayTurn(ComputerBattle.GetSettings(Enum.Parse<ComputerLevel>(level)));

        Assert.Equal(4, battle.GetPiece(1).Hearts);
    }

    [Fact]
    public void WhoeverSeesNobodyLooksForThem()
    {
        Battle battle = CreateHidden(
            """
            a....#....
            .....#...B
            ..........
            """,
            Somebody("a", steps: 3, sight: 3),
            Somebody("B", steps: 0, sight: 1));
        ComputerBattle computers = new(battle);

        while (battle.GetPiece(1).Hearts == 5)
        {
            computers.PlayTurn(ComputerBattle.GetSettings(ComputerLevel.Normal));
            Assert.True(battle.Round < 12, $"They never found anybody and are at {battle.GetPiece(0).Place}.");
        }
    }

    /// <summary>Lets the villagers wait, and then the computer play the raiders.</summary>
    private static ComputerTurn LetRaidersPlay(Battle battle, string level)
    {
        ComputerBattle computers = new(battle);
        new BattleRules(battle.Setup).Do(battle, BattleCommand.EndTurn);
        return computers.PlayTurn(ComputerBattle.GetSettings(Enum.Parse<ComputerLevel>(level)));
    }
}
