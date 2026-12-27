// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests.Rules;

/// <summary>Rule 8 of "The rules in plain words" in Engine-Design.md, alone and together with the other rules.</summary>
public sealed class DiggingTests
{
    private const int First = 0;
    private const int Second = 1;

    [Fact]
    public void DiggingMakesADitchAndAHeap()
    {
        Battle battle = Create(".A..b", Digger("A"), Somebody("b"));
        BattleCommand dig = BattleCommand.Dig(First, new GridPlace(2, 0), new GridPlace(0, 0));
        Assert.Equal(new DigResult(Earth.Ditch, Earth.Heap, ClosesHole: false), Specials.ForeseeDig(battle, dig.Place, dig.Onto));

        Do(battle, dig);

        Assert.Equal((Earth.Ditch, Earth.Heap), (battle.GetEarth(new GridPlace(2, 0)), battle.GetEarth(new GridPlace(0, 0))));
        Assert.Equal(Side.Raiders, battle.Turn);
    }

    [Theory]
    [InlineData("^A-.b", nameof(Earth.Level), nameof(Earth.Level))]
    [InlineData("^A=.b", nameof(Earth.Level), nameof(Earth.Heap))]
    [InlineData(".A-.b", nameof(Earth.Ditch), nameof(Earth.Level))]
    public void EarthFillsDitchesAndCanBeTakenFromHeaps(string drawing, string dug, string covered)
    {
        Battle battle = Create(drawing, Digger("A"), Somebody("b"));

        Do(battle, BattleCommand.Dig(First, new GridPlace(0, 0), new GridPlace(2, 0)));

        Assert.Equal((dug, covered), (battle.GetEarth(new GridPlace(0, 0)).ToString(), battle.GetEarth(new GridPlace(2, 0)).ToString()));
    }

    [Theory]
    [InlineData("=A..b", nameof(Refusal.CannotBeDugUp))]
    [InlineData("-A..b", nameof(Refusal.CannotBeDugUp))]
    [InlineData("#A..b", nameof(Refusal.CannotBeDugUp))]
    [InlineData("*A..b", nameof(Refusal.CannotBeDugUp))]
    [InlineData("BA..b", nameof(Refusal.PlaceIsTaken))]
    [InlineData(".A^.b", nameof(Refusal.CannotBeCovered))]
    [InlineData(".A#.b", nameof(Refusal.CannotBeCovered))]
    [InlineData(".A~.b", nameof(Refusal.CannotBeCovered))]
    [InlineData(".Ab..", nameof(Refusal.PlaceIsTaken))]
    [InlineData(".A=.b", nameof(Refusal.None))]
    [InlineData(".A*.b", nameof(Refusal.None))]
    public void OnlySoftFreeGroundIsDugAndOnlyOpenGroundCovered(string drawing, string refusal)
    {
        PieceKind[] kinds = drawing.Contains('B', StringComparison.Ordinal)
            ? [Digger("A"), Somebody("b"), Somebody("B")]
            : [Digger("A"), Somebody("b")];

        Assert.Equal(refusal, Check(Create(drawing, kinds), BattleCommand.Dig(First, new GridPlace(0, 0), new GridPlace(2, 0))).ToString());
    }

    [Fact]
    public void BothTilesAreRightBesideWhoeverDigs()
    {
        Battle battle = Create(
            """
            ...b
            .A..
            ....
            """,
            Digger("A"),
            Somebody("b"));

        Assert.Equal(Refusal.TileIsNotBeside, Check(battle, BattleCommand.Dig(First, new GridPlace(0, 0), new GridPlace(0, 1))));
        Assert.Equal(Refusal.TileIsNotBeside, Check(battle, BattleCommand.Dig(First, new GridPlace(0, 1), new GridPlace(3, 1))));
        Assert.Equal(Refusal.TileIsNotBeside, Check(battle, BattleCommand.Dig(First, new GridPlace(0, 1), new GridPlace(0, 1))));
        Assert.Equal(Refusal.TileIsNotBeside, Check(battle, BattleCommand.Dig(First, new GridPlace(1, 1), new GridPlace(0, 1))));
        Assert.Equal(Refusal.CannotDoThat, Check(EndTurn(battle), BattleCommand.Dig(Second, new GridPlace(2, 2), new GridPlace(3, 1))));
    }

    [Fact]
    public void ADitchEndsEveryWayAndIsLeftFreelyInTheNextTurn()
    {
        Battle battle = Create("A-..b", Somebody("A", steps: 4), Somebody("b"));
        Assert.Equal(Refusal.OutOfReach, Check(battle, BattleCommand.Go(First, new GridPlace(2, 0))));

        Do(battle, BattleCommand.Go(First, new GridPlace(1, 0)));
        EndTurn(EndTurn(battle));

        Assert.Equal(Refusal.None, Check(battle, BattleCommand.Go(First, new GridPlace(3, 0))));
    }

    [Fact]
    public void AHeapTakesThreeSteps()
    {
        Battle battle = Create("A^..b", Somebody("A", steps: 4), Somebody("b"));
        List<GridPlace> places = [];

        new BattleRules(battle.Setup).ListPlaces(battle, First, places);

        Assert.Equal([new(1, 0), new(2, 0)], places);
    }

    [Fact]
    public void SomebodyPushedIntoADitchCanOnlyStrikeInTheirNextTurn()
    {
        Battle battle = Create(
            """
            .C...
            Ab-..
            """,
            Somebody("A", pushes: true),
            Digger("b"),
            Somebody("C"));
        BlowResult foreseen = Blows.Foresee(battle, First, new GridPlace(0, 0), Second);
        Assert.Equal(new BlowResult { HeartsFromBlow = 2, PushedTo = new GridPlace(2, 0), IsHeld = true }, foreseen);

        Do(battle, BattleCommand.Strike(First, Second));
        Do(battle, BattleCommand.Go(2, new GridPlace(2, 1)));
        EndTurn(battle);

        Assert.Equal(Refusal.IsHeld, Check(battle, BattleCommand.Go(Second, new GridPlace(3, 0))));
        Assert.Equal(Refusal.IsHeld, Check(battle, BattleCommand.Dig(Second, new GridPlace(3, 0), new GridPlace(1, 0))));
        Assert.Equal(Refusal.None, Check(battle, BattleCommand.Strike(Second, 2)));

        EndTurn(EndTurn(battle));
        Assert.Equal(Refusal.None, Check(battle, BattleCommand.Go(Second, new GridPlace(3, 0))));
    }

    [Fact]
    public void APushAgainstAHeapTakesOneMoreHeart()
    {
        Battle battle = Create("Ab^", Somebody("A", pushes: true), Somebody("b"));

        BlowResult result = Blows.Foresee(battle, First, new GridPlace(0, 0), Second);

        Assert.Equal(new BlowResult { HeartsFromBlow = 2, HeartsFromPush = 1, IsPushedAgainst = true }, result);
    }

    /// <summary>She can dig between two blows: the ditch lies where the smith pushes to.</summary>
    [Fact]
    public void SheCanDigTheDitchIntoWhichAFriendPushes()
    {
        Battle battle = Create(
            """
            ..D
            Ab.
            ...
            """,
            Somebody("A", pushes: true),
            Somebody("b"),
            Digger("D"));

        Do(battle, BattleCommand.Dig(2, new GridPlace(2, 1), new GridPlace(1, 2)));
        Do(battle, BattleCommand.Strike(First, Second));

        Assert.Equal((new GridPlace(2, 1), true), (battle.GetPiece(Second).Place, battle.GetPiece(Second).IsHeld));
    }

    [Theory]
    [InlineData(nameof(Earth.Ditch))]
    [InlineData(nameof(Earth.Heap))]
    public void NobodyIsPushedOutOfADitchOrOffAHeap(string earth)
    {
        Battle battle = Create("Ab.", Somebody("A", pushes: true), Somebody("b"));
        battle.SetEarth(new GridPlace(1, 0), Enum.Parse<Earth>(earth));
        battle.LookAround();

        Assert.Equal(new BlowResult { HeartsFromBlow = 2 }, Blows.Foresee(battle, First, new GridPlace(0, 0), Second));
    }

    [Fact]
    public void AWayCannotBeTakenBackToATileThatWasDugUp()
    {
        Battle battle = Create(
            """
            .D...
            .A..b
            """,
            Somebody("A"),
            Somebody("b"),
            Digger("D"));
        Do(battle, BattleCommand.Go(First, new GridPlace(2, 0)));

        Do(battle, BattleCommand.Dig(2, new GridPlace(1, 0), new GridPlace(0, 1)));

        Assert.Equal(Refusal.CannotGoBack, Check(battle, BattleCommand.TakeBack(First)));
    }

    private static Refusal Check(Battle battle, BattleCommand command)
    {
        return new BattleRules(battle.Setup).Check(battle, command);
    }

    private static void Do(Battle battle, BattleCommand command)
    {
        new BattleRules(battle.Setup).Do(battle, command);
    }

    private static Battle EndTurn(Battle battle)
    {
        Do(battle, BattleCommand.EndTurn);
        return battle;
    }
}
