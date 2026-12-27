// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests.Rules;

/// <summary>
/// One test or more for each of the rules 1 to 7 and 12 of "The rules in plain words" in Engine-Design.md, where nothing is hidden and
/// nobody has dug.
/// </summary>
public sealed class BattleRulesTests
{
    // Everybody in these battles has the number of their place in the list of kinds.
    private const int First = 0;
    private const int Second = 1;
    private const int Third = 2;

    // Rule 1: the sides take turns.
    [Fact]
    public void TheVillagersBeginAndThenTheSidesTakeTurns()
    {
        Battle battle = Create("A..b", Somebody("A"), Somebody("b"));
        BattleRules rules = new(battle.Setup);
        Assert.Equal((Side.Villagers, 1), (battle.Turn, battle.Round));
        Assert.Equal(Refusal.NotTheirTurn, rules.Check(battle, BattleCommand.Finish(Second)));

        rules.Do(battle, BattleCommand.EndTurn);
        Assert.Equal((Side.Raiders, 1), (battle.Turn, battle.Round));
        Assert.Equal(Refusal.NotTheirTurn, rules.Check(battle, BattleCommand.Finish(First)));

        rules.Do(battle, BattleCommand.EndTurn);
        Assert.Equal((Side.Villagers, 2), (battle.Turn, battle.Round));
    }

    [Fact]
    public void TheTurnPassesByItselfWhenEverybodyHasFinished()
    {
        Battle battle = Create("AB.c", Somebody("A"), Somebody("B"), Somebody("c"));
        BattleRules rules = new(battle.Setup);

        rules.Do(battle, BattleCommand.Finish(Second));
        Assert.Equal(Side.Villagers, battle.Turn);
        Assert.Equal(Refusal.IsFinished, rules.Check(battle, BattleCommand.Finish(Second)));

        rules.Do(battle, BattleCommand.Finish(First));
        Assert.Equal(Side.Raiders, battle.Turn);

        rules.Do(battle, BattleCommand.EndTurn);
        Assert.Equal(Refusal.None, rules.Check(battle, BattleCommand.Finish(Second)));
    }

    // Rule 2: everybody can go once and then do one thing, in any order among the people.
    [Fact]
    public void EverybodyGoesOnceAndThenDoesOneThing()
    {
        Battle battle = Create("A....b", Somebody("A"), Somebody("b"));
        BattleRules rules = new(battle.Setup);

        rules.Do(battle, BattleCommand.Go(First, new GridPlace(1, 0)));

        Assert.Equal(new GridPlace(1, 0), battle.GetPiece(First).Place);
        Assert.Equal(Refusal.HasGone, rules.Check(battle, BattleCommand.Go(First, new GridPlace(2, 0))));
        Assert.Equal(Refusal.None, rules.Check(battle, BattleCommand.Finish(First)));
    }

    [Fact]
    public void WhoeverHasStruckDoesNothingMore()
    {
        Battle battle = Create("CAb.", Somebody("A"), Somebody("b"), Somebody("C"));
        BattleRules rules = new(battle.Setup);

        rules.Do(battle, BattleCommand.Strike(First, Second));

        Assert.Equal(Refusal.IsFinished, rules.Check(battle, BattleCommand.Go(First, new GridPlace(3, 0))));
        Assert.Equal(Refusal.IsFinished, rules.Check(battle, BattleCommand.Strike(First, Second)));
        Assert.Equal(Side.Villagers, battle.Turn);
    }

    // Rule 3: ground takes steps.
    [Fact]
    public void SlowGroundTakesMoreSteps()
    {
        Battle battle = Create("A,.,b", Somebody("A", steps: 4), Somebody("b"));
        BattleRules rules = new(battle.Setup);

        Assert.Equal(Refusal.None, rules.Check(battle, BattleCommand.Go(First, new GridPlace(2, 0))));
        Assert.Equal(Refusal.OutOfReach, rules.Check(battle, BattleCommand.Go(First, new GridPlace(3, 0))));
    }

    [Theory]
    [InlineData("A#.b")]
    [InlineData("A..b")]
    public void NobodyGoesThroughWallsOrOffTheMap(string drawing)
    {
        Battle battle = Create(drawing, Somebody("A", steps: 9), Somebody("b"));
        BattleRules rules = new(battle.Setup);

        Assert.Equal(drawing[1] == '#' ? Refusal.OutOfReach : Refusal.None, rules.Check(battle, BattleCommand.Go(First, new GridPlace(2, 0))));
        Assert.Equal(Refusal.OutOfReach, rules.Check(battle, BattleCommand.Go(First, new GridPlace(-1, 0))));
        Assert.Equal(Refusal.OutOfReach, rules.Check(battle, BattleCommand.Go(First, new GridPlace(0, 1))));
        Assert.Equal(Refusal.StandsThere, rules.Check(battle, BattleCommand.Go(First, new GridPlace(0, 0))));
    }

    // Rule 4: through friends, but not through the others, and nobody shares a tile.
    [Fact]
    public void OneCanGoThroughFriendsButNotStopOnThem()
    {
        Battle battle = Create("AB.c.", Somebody("A", steps: 9), Somebody("B"), Somebody("c"));
        BattleRules rules = new(battle.Setup);

        Assert.Equal(Refusal.PlaceIsTaken, rules.Check(battle, BattleCommand.Go(First, new GridPlace(1, 0))));
        Assert.Equal(Refusal.None, rules.Check(battle, BattleCommand.Go(First, new GridPlace(2, 0))));
        Assert.Equal(Refusal.OutOfReach, rules.Check(battle, BattleCommand.Go(First, new GridPlace(4, 0))));
    }

    [Fact]
    public void SomebodyLargeNeedsAllOfTheirTiles()
    {
        Battle battle = Create(
            """
            ......
            A.B..c
            """,
            Somebody("A", size: 2, steps: 9),
            Somebody("B"),
            Somebody("c"));
        BattleRules rules = new(battle.Setup);
        List<GridPlace> places = [];

        rules.ListPlaces(battle, First, places);

        // They go through the friend at column 2, and stop beside them. The last two columns are taken by the other one.
        Assert.Equal([new GridPlace(3, 0)], places);
    }

    // Rule 5: striking works right beside, always, and does what was foreseen.
    [Fact]
    public void AStrikeReachesOnlySomebodyRightBeside()
    {
        Battle battle = Create(
            """
            .b.
            A.C
            d..
            """,
            Somebody("A"),
            Somebody("b"),
            Somebody("C"),
            Somebody("d"));
        BattleRules rules = new(battle.Setup);

        Assert.Equal(Refusal.TargetIsNotBeside, rules.Check(battle, BattleCommand.Strike(First, Second)));
        Assert.Equal(Refusal.TargetIsFriend, rules.Check(battle, BattleCommand.Strike(First, Third)));
        Assert.Equal(Refusal.TargetIsFriend, rules.Check(battle, BattleCommand.Strike(First, First)));
        Assert.Equal(Refusal.None, rules.Check(battle, BattleCommand.Strike(First, 3)));
        Assert.Equal(Refusal.NobodyThere, rules.Check(battle, BattleCommand.Strike(First, 4)));
        Assert.Equal(Refusal.NobodyThere, rules.Check(battle, BattleCommand.Strike(4, First)));
    }

    [Fact]
    public void AStrikeTakesItsHeartsEveryTime()
    {
        Battle battle = Create("Ab", Somebody("A", strikes: 2), Somebody("b", hearts: 5));
        BattleRules rules = new(battle.Setup);
        Assert.Equal(new BlowResult { HeartsFromBlow = 2 }, Blows.Foresee(battle, First, new GridPlace(0, 0), Second));

        rules.Do(battle, BattleCommand.Strike(First, Second));

        Assert.Equal(3, battle.GetPiece(Second).Hearts);
    }

    [Fact]
    public void SomebodyLargeCanStrikeFromEachOfTheirTiles()
    {
        Battle battle = Create(
            """
            ..b
            A..
            """,
            Somebody("A", size: 2),
            Somebody("b"));

        Assert.Equal(Refusal.None, new BattleRules(battle.Setup).Check(battle, BattleCommand.Strike(First, Second)));
    }

    // Rule 6: some strikes push.
    [Fact]
    public void APushMovesTheOtherAwayByOneTile()
    {
        Battle battle = Create("Ab.", Somebody("A", pushes: true), Somebody("b"));
        BattleRules rules = new(battle.Setup);

        rules.Do(battle, BattleCommand.Strike(First, Second));

        Assert.Equal((new GridPlace(2, 0), 3), (battle.GetPiece(Second).Place, battle.GetPiece(Second).Hearts));
        Assert.Equal((Battle.Nobody, Second), (battle.FindPieceAt(new GridPlace(1, 0)), battle.FindPieceAt(new GridPlace(2, 0))));
    }

    [Theory]
    [InlineData("Ab")]
    [InlineData("Ab#")]
    [InlineData("Abc")]
    [InlineData("AbC")]
    public void APushAgainstSomethingTakesOneMoreHeart(string drawing)
    {
        // Somebody more stands far away in each battle, so that the letters are always there.
        Battle battle = Create(
            $"{drawing.PadRight(3, '#')}#{(drawing.Contains('c', StringComparison.OrdinalIgnoreCase) ? '.' : 'c')}",
            Somebody("A", pushes: true),
            Somebody("b"),
            Somebody(drawing.Contains('C', StringComparison.Ordinal) ? "C" : "c"));
        BattleRules rules = new(battle.Setup);

        Assert.Equal(new BlowResult { HeartsFromBlow = 2, HeartsFromPush = 1, IsPushedAgainst = true }, Blows.Foresee(battle, First, new GridPlace(0, 0), Second));
        rules.Do(battle, BattleCommand.Strike(First, Second));

        Assert.Equal((new GridPlace(1, 0), 2), (battle.GetPiece(Second).Place, battle.GetPiece(Second).Hearts));
        Assert.Equal(5, battle.GetPiece(Third).Hearts);
    }

    [Fact]
    public void APushAgainstTheEdgeOfTheMapTakesOneMoreHeart()
    {
        Battle battle = Create("Ab", Somebody("A", pushes: true), Somebody("b", hearts: 3));

        Assert.Equal(new BlowResult { HeartsFromBlow = 2, HeartsFromPush = 1, IsPushedAgainst = true, IsOut = true }, Blows.Foresee(battle, First, new GridPlace(0, 0), Second));
    }

    [Fact]
    public void SomebodyLargeIsPushedOnlyWhenAllOfTheirTilesHaveRoom()
    {
        Battle free = Create(
            """
            ....
            Ab..
            """,
            Somebody("A", pushes: true),
            Somebody("b", size: 2));
        Battle blocked = Create(
            """
            ...#
            Ab..
            """,
            Somebody("A", pushes: true),
            Somebody("b", size: 2));

        Assert.Equal(new GridPlace(2, 0), Blows.Foresee(free, First, new GridPlace(0, 0), Second).PushedTo);
        Assert.Equal(1, Blows.Foresee(blocked, First, new GridPlace(0, 0), Second).HeartsFromPush);
    }

    /// <summary>The way that somebody goes before they strike can end where they stood, so their old place does not block.</summary>
    [Fact]
    public void WhoeverStrikesIsNeverInTheWayOfTheirOwnPush()
    {
        Battle battle = Create(
            """
            ...
            .bA
            """,
            Somebody("A", pushes: true),
            Somebody("b"));

        BlowResult fromTheLeft = Blows.Foresee(battle, First, new GridPlace(0, 0), Second);

        Assert.Equal(new GridPlace(2, 0), fromTheLeft.PushedTo);
    }

    // Rule 7: whoever has no hearts left is out.
    [Fact]
    public void WhoeverHasNoHeartsLeftLeavesTheMap()
    {
        Battle battle = Create("Ab.c", Somebody("A", strikes: 9, pushes: true), Somebody("b"), Somebody("c"));
        BattleRules rules = new(battle.Setup);
        Assert.Equal(new BlowResult { HeartsFromBlow = 5, IsOut = true }, Blows.Foresee(battle, First, new GridPlace(0, 0), Second));

        rules.Do(battle, BattleCommand.Strike(First, Second));

        Assert.True(battle.GetPiece(Second).IsOut);
        Assert.Equal(Battle.Nobody, battle.FindPieceAt(new GridPlace(1, 0)));
        Assert.Equal((Side.Raiders, null), (battle.Turn, battle.Winner));
        Assert.Equal(Refusal.IsOut, rules.Check(battle, BattleCommand.Finish(Second)));

        rules.Do(battle, BattleCommand.EndTurn);
        Assert.Equal(Refusal.TargetIsNotSeen, rules.Check(battle, BattleCommand.Strike(First, Second)));
    }

    [Fact]
    public void ASideWithNobodyLeftHasLost()
    {
        Battle battle = Create("Ab", Somebody("A", strikes: 5), Somebody("b"));
        BattleRules rules = new(battle.Setup);
        List<BattleCommand> commands = [];

        rules.Do(battle, BattleCommand.Strike(First, Second));
        rules.ListCommands(battle, commands);

        Assert.Equal(Side.Villagers, battle.Winner);
        Assert.Empty(commands);
        Assert.Equal(Refusal.BattleIsOver, rules.Check(battle, BattleCommand.EndTurn));
    }

    // Rule 12: a way can be taken back until something was done.
    [Fact]
    public void AWayCanBeTakenBackUntilSomethingWasDone()
    {
        Battle battle = Create("A..b", Somebody("A"), Somebody("b"));
        Battle atFirst = battle.Copy();
        BattleRules rules = new(battle.Setup);
        Assert.Equal(Refusal.HasNotGone, rules.Check(battle, BattleCommand.TakeBack(First)));

        rules.Do(battle, BattleCommand.Go(First, new GridPlace(2, 0)));
        rules.Do(battle, BattleCommand.TakeBack(First));

        Assert.True(battle.IsSameAs(atFirst));

        rules.Do(battle, BattleCommand.Go(First, new GridPlace(2, 0)));
        rules.Do(battle, BattleCommand.Strike(First, Second));

        Assert.NotEqual(Refusal.None, rules.Check(battle, BattleCommand.TakeBack(First)));
    }

    [Fact]
    public void AWayCannotBeTakenBackWhenAFriendStandsThereNow()
    {
        Battle battle = Create("BA..c", Somebody("A"), Somebody("B"), Somebody("c"));
        BattleRules rules = new(battle.Setup);

        rules.Do(battle, BattleCommand.Go(First, new GridPlace(2, 0)));
        rules.Do(battle, BattleCommand.Go(Second, new GridPlace(1, 0)));

        Assert.Equal(Refusal.PlaceIsTaken, rules.Check(battle, BattleCommand.TakeBack(First)));
        rules.Do(battle, BattleCommand.TakeBack(Second));
        Assert.Equal(Refusal.None, rules.Check(battle, BattleCommand.TakeBack(First)));
    }

    [Fact]
    public void ACommandThatIsNotAllowedChangesNothing()
    {
        Battle battle = Create("A..b", Somebody("A"), Somebody("b"));
        Battle before = battle.Copy();

        Assert.Throws<InvalidOperationException>(
            () => new BattleRules(battle.Setup).Do(battle, BattleCommand.Strike(First, Second)));

        Assert.True(battle.IsSameAs(before));
    }

    [Fact]
    public void AWayIsTheShortestOneAndGoesRoundTheOthers()
    {
        Battle battle = Create(
            """
            ...
            Ab.
            """,
            Somebody("A", steps: 4),
            Somebody("b"));
        List<GridPlace> way = [];

        int steps = new BattleRules(battle.Setup).FindWay(battle, First, new GridPlace(2, 0), way);

        Assert.Equal(4, steps);
        Assert.Equal([new(0, 0), new(0, 1), new(1, 1), new(2, 1), new(2, 0)], way);
    }
}
