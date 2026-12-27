// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Grids;
using Shvlchck.Tests.Shared;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests.Rules;

/// <summary>Each test draws the tiles in danger as <c>x</c>.</summary>
public sealed class DangerFinderTests
{
    [Fact]
    public void SomebodyWhoStrikesBesideReachesOneTileFartherThanTheyGo()
    {
        Battle battle = Create(
            """
            .......
            ...b..A
            .......
            """,
            Somebody("A"),
            Somebody("b", steps: 1));

        AssertDanger(
            battle,
            """
            ..xxx..
            .xxxxx.
            ..xxx..
            """);
    }

    [Fact]
    public void AThrowStopsAtAHeapAndAWall()
    {
        AssertDanger(Create("..b^.A", Somebody("A"), Thrower("b") with { Steps = 0 }), "xx.x..");
        AssertDanger(Create("..b#.A", Somebody("A"), Thrower("b") with { Steps = 0 }), "xx....");
    }

    [Fact]
    public void AChargeReachesUpToWhateverStopsIt()
    {
        PieceKind boar = Charger("b") with { Steps = 0 };

        AssertDanger(Create("b......A", Somebody("A"), boar), ".xxxxx..");
        AssertDanger(Create("b.-....A", Somebody("A"), boar), ".xx.....");
        AssertDanger(Create("b.A.....", Somebody("A"), boar), ".xx.....");
        AssertDanger(Create("b.~....A", Somebody("A"), boar), ".x......");
    }

    [Fact]
    public void WhoeverIsDazedOrHeldIsLessDangerous()
    {
        Battle dazed = Create("..b...A", Somebody("A"), Somebody("b"));
        dazed.Change(1, dazed.GetPiece(1) with { TurnsDazed = 1 });
        Battle held = Create("..b...A", Somebody("A"), Somebody("b"));
        held.Change(1, held.GetPiece(1) with { TurnsHeld = 1 });
        Battle slowed = Create("...b..A", Somebody("A"), Somebody("b"));
        slowed.Change(1, slowed.GetPiece(1) with { StepsTaken = 2 });

        AssertDanger(dazed, ".......");
        AssertDanger(held, ".x.x...");
        AssertDanger(slowed, ".xxxxx.");
    }

    [Fact]
    public void OneOfThemCanBeLookedAtAlone()
    {
        Battle battle = Create("b.....c..A", Somebody("A"), Somebody("b", steps: 1), Somebody("c", steps: 1));

        AssertDanger(battle, "xxx.xxxxx.");
        AssertDanger(battle, "....xxxxx.", only: 2);
    }

    [Fact]
    public void NobodyLearnsFromItWhoIsHidden()
    {
        Battle battle = CreateHidden("A..^b", Somebody("A"), Somebody("b"));

        AssertDanger(battle, ".....");
    }

    [Fact]
    public void FindingMakesNoGarbage()
    {
        Battle battle = new(TestFiles.Night.Battle);
        SideView view = new(battle, Side.Raiders);
        DangerFinder finder = new(view.Columns, view.Rows);
        bool[] marks = new bool[view.Columns * view.Rows];

        GarbageCheck.AssertMakesNone(() => finder.Find(view, Battle.Nobody, marks));
    }

    private static void AssertDanger(Battle battle, string drawing, int only = Battle.Nobody)
    {
        SideView view = new(battle, Side.Villagers);
        bool[] marks = new bool[view.Columns * view.Rows];
        new DangerFinder(view.Columns, view.Rows).Find(view, only, marks);

        IEnumerable<string> rows = Enumerable.Range(0, view.Rows).Reverse().Select(row => string.Concat(
            Enumerable.Range(0, view.Columns).Select(column => marks[(row * view.Columns) + column] ? 'x' : '.')));
        Assert.Equal(drawing.ReplaceLineEndings("\n"), string.Join('\n', rows));
    }
}
