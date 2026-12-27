// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests.Rules;

/// <summary>Rules 9, 10 and 12 of "The rules in plain words" in Engine-Design.md: what a side sees, and what follows from it.</summary>
public sealed class HiddenAreaTests
{
    private const int First = 0;
    private const int Second = 1;
    private const int Third = 2;

    [Fact]
    public void EverybodySeesAsFarAsTheyCanAndRemembersTheRest()
    {
        Battle battle = CreateHidden("A........b", Somebody("A", sight: 3), Somebody("b", sight: 3));
        Assert.Equal((true, false), (battle.Sees(Side.Villagers, new GridPlace(3, 0)), battle.Sees(Side.Villagers, new GridPlace(4, 0))));

        Do(battle, BattleCommand.Go(First, new GridPlace(3, 0)));

        Assert.Equal((true, true), (battle.Sees(Side.Villagers, new GridPlace(0, 0)), battle.Sees(Side.Villagers, new GridPlace(6, 0))));
        EndTurn(EndTurn(battle));
        Do(battle, BattleCommand.Go(First, new GridPlace(6, 0)));
        Assert.Equal(new TileMemory(false, true, Earth.Level, false), battle.GetMemory(Side.Villagers, new GridPlace(0, 0)));
    }

    [Theory]
    [InlineData("A#..b", false)]
    [InlineData("A^..b", false)]
    [InlineData("A~..b", true)]
    [InlineData("A-..b", true)]
    public void WallsAndHeapsHideWhatIsBehindThem(string drawing, bool isSeen)
    {
        Battle battle = CreateHidden(drawing, Somebody("A"), Somebody("b"));

        Assert.Equal((isSeen, isSeen), (battle.SeesPiece(Side.Villagers, Second), battle.SeesPiece(Side.Raiders, First)));
    }

    [Fact]
    public void DiggingAwayAHeapUncoversWhatIsBehindIt()
    {
        Battle battle = CreateHidden(
            """
            .####
            A^..b
            """,
            Digger("A"),
            Somebody("b"));

        Do(battle, BattleCommand.Dig(First, new GridPlace(1, 0), new GridPlace(0, 1)));

        Assert.True(battle.SeesPiece(Side.Villagers, Second));
    }

    [Fact]
    public void AWayThatUncoversSomethingCannotBeTakenBack()
    {
        Battle battle = CreateHidden("A.......b", Somebody("A", sight: 3), Somebody("b"));

        Do(battle, BattleCommand.Go(First, new GridPlace(1, 0)));

        Assert.Equal(Refusal.CannotGoBack, Check(battle, BattleCommand.TakeBack(First)));
    }

    /// <summary>What was seen once is dark again when nobody looks at it. Seeing it again shows who is there now, so it counts too.</summary>
    [Fact]
    public void AWayThatOnlyShowsKnownTilesInSightCanBeTakenBack()
    {
        Battle battle = CreateHidden("A.C.....b", Somebody("A", sight: 3), Somebody("b"), Somebody("C", sight: 5));
        Battle before = battle.Copy();

        Do(battle, BattleCommand.Go(First, new GridPlace(3, 0)));
        Do(battle, BattleCommand.TakeBack(First));

        Assert.True(battle.IsSameAs(before));
    }

    [Fact]
    public void NobodyGoesWhereTheirSideSeesNothing()
    {
        Battle battle = CreateHidden("A....b", Somebody("A", steps: 9, sight: 2), Somebody("b"));
        List<GridPlace> places = [];

        new BattleRules(battle.Setup).ListPlaces(battle, First, places);

        Assert.Equal([new(1, 0), new(2, 0)], places);
    }

    [Fact]
    public void NobodyStrikesWhomTheirSideDoesNotSee()
    {
        PieceKind thrower = Thrower("A", reach: 3, sight: 3);
        Battle alone = CreateHidden(
            """
            ....
            .#..
            A..b
            """,
            thrower with { Sight = 2 , Blow = thrower.Blow with { Reach = 2 } },
            Somebody("b"));

        Assert.Equal(Refusal.TargetIsNotSeen, Check(alone, BattleCommand.Strike(First, Second)));
        Assert.Equal(Refusal.TargetIsNotSeen, Check(CreateHidden("A....b", thrower, Somebody("b")), BattleCommand.Strike(First, Second)));
    }

    [Fact]
    public void AFriendCanSeeForWhoeverCharges()
    {
        PieceKind charger = Charger("A", sight: 2);
        Battle blind = CreateHidden("A...b.", charger, Somebody("b"));
        Battle helped = CreateHidden(
            """
            ...C..
            A...b.
            """,
            charger,
            Somebody("b"),
            Somebody("C"));

        Assert.Equal(Refusal.TargetIsNotSeen, Check(blind, BattleCommand.Strike(First, Second)));
        Assert.Equal(Refusal.None, Check(helped, BattleCommand.Strike(First, Second)));
    }

    [Fact]
    public void NobodyPushesIntoTheDark()
    {
        // One tile is seen, but not the one behind it. A wall that was seen before does not have to be seen again.
        Battle battle = CreateHidden("Ab..", Somebody("A", pushes: true, sight: 1), Somebody("b"));

        Assert.Equal(Refusal.LeadsIntoTheDark, Check(battle, BattleCommand.Strike(First, Second)));
    }

    [Fact]
    public void ARaiderWhomNobodySawAtTheBeginningOfTheTurnCannotStrikeInIt()
    {
        Battle battle = EndTurn(CreateHidden("A....b", Somebody("A", sight: 3), Somebody("b", steps: 5)));
        Assert.True(battle.GetPiece(Second).CameUnseen);
        Do(battle, BattleCommand.Go(Second, new GridPlace(1, 0)));
        Assert.Equal(Refusal.CameUnseen, Check(battle, BattleCommand.Strike(Second, First)));

        EndTurn(EndTurn(battle));

        Assert.Equal(Refusal.None, Check(battle, BattleCommand.Strike(Second, First)));
    }

    [Fact]
    public void AVillagerWhomNobodySawMayStrike()
    {
        Battle battle = CreateHidden("A....b", Somebody("A", steps: 5), Somebody("b", sight: 1));

        Do(battle, BattleCommand.Go(First, new GridPlace(4, 0)));

        Assert.Equal(Refusal.None, Check(battle, BattleCommand.Strike(First, Second)));
    }

    // Rule 11: new raiders come out of holes.
    [Fact]
    public void SomebodyComesOutOfAHoleInTheirRoundAndCanStrikeInIt()
    {
        Battle battle = CreateWithArrivals("A*..b", hidden: false, 3);
        Assert.Equal((true, Battle.Nobody), (battle.GetPiece(Third).IsWaiting, battle.FindPieceAt(new GridPlace(1, 0))));
        Assert.Equal((Battle.Nobody, Third), (battle.FindNextOutOf(new GridPlace(1, 0), round: 2), battle.FindNextOutOf(new GridPlace(1, 0), round: 3)));
        EndTurn(EndTurn(battle));
        Assert.True(battle.GetPiece(Third).IsWaiting);

        EndTurn(EndTurn(battle));

        Assert.Equal((3, Side.Villagers, Third), (battle.Round, battle.Turn, battle.FindPieceAt(new GridPlace(1, 0))));
        EndTurn(battle);
        Assert.Equal(Refusal.None, Check(battle, BattleCommand.Strike(Third, First)));
    }

    [Fact]
    public void NobodyComesOutWhileSomebodyStandsOnTheHole()
    {
        Battle battle = CreateWithArrivals("A*..b", hidden: false, 2, 2);
        Do(battle, BattleCommand.Go(First, new GridPlace(1, 0)));
        EndTurn(EndTurn(battle));
        Assert.True(battle.GetPiece(Third).IsWaiting);

        Do(battle, BattleCommand.Go(First, new GridPlace(0, 0)));
        EndTurn(EndTurn(battle));

        // Only one of the two comes in a round.
        Assert.Equal((false, true), (battle.GetPiece(Third).IsWaiting, battle.GetPiece(3).IsWaiting));
    }

    [Fact]
    public void AHeapClosesAHoleForGood()
    {
        Battle battle = CreateWithArrivals(".A*b", hidden: false, 2);
        BattleCommand dig = BattleCommand.Dig(First, new GridPlace(0, 0), new GridPlace(2, 0));
        Assert.True(Specials.ForeseeDig(battle, dig.Place, dig.Onto).ClosesHole);
        Do(battle, dig);
        Assert.Equal((true, false), (battle.GetPiece(Third).IsOut, battle.GetPiece(Third).IsWaiting));

        // Digging the heap away again does not open the hole, and then the ground there can be dug up.
        EndTurn(battle);
        Do(battle, BattleCommand.Dig(First, new GridPlace(2, 0), new GridPlace(0, 0)));
        EndTurn(battle);

        Assert.False(battle.HasOpenHole(new GridPlace(2, 0)));
        Assert.Equal(Refusal.None, Check(battle, BattleCommand.Dig(First, new GridPlace(2, 0), new GridPlace(0, 0))));
    }

    [Fact]
    public void WhoeverIsStillInAHoleKeepsTheBattleGoing()
    {
        Battle battle = CreateWithArrivals("Ab*.", hidden: false, 5);

        battle.TakeHearts(Second, 5);
        Assert.Null(battle.Winner);

        battle.SetEarth(new GridPlace(2, 0), Earth.Heap);
        Assert.Equal(Side.Villagers, battle.Winner);
    }

    [Fact]
    public void AnImpossibleArrivalNamesItsReason()
    {
        BattleSetup setup = CreateSetup("A..b*", Somebody("A"), Somebody("b"));
        BattlePiece noHole = new("Rat", Somebody("r"), Side.Raiders, new GridPlace(1, 0), ComesInRound: 3);
        BattlePiece tooEarly = new("Boar", Somebody("r"), Side.Raiders, new GridPlace(4, 0), ComesInRound: 1);

        IReadOnlyList<string> mistakes = (setup with { Pieces = [.. setup.Pieces, noHole, tooEarly] }).FindMistakes();

        Assert.Equal(2, mistakes.Count);
        Assert.Contains("Rat comes out of a hole on line 1, character 2 of 'rows', but there is none.", mistakes[0]);
        Assert.Contains("Boar cannot come out in round 1", mistakes[1]);
    }

    [Theory]
    [InlineData(2, 5, "A has 2 steps, but climbing a heap takes 3")]
    [InlineData(3, 0, "A has to see between 1 and 12 tiles far, not 0.")]
    [InlineData(3, 2, "A throws 3 tiles far, but sees only 2.")]
    public void NumbersThatWouldBreakTheRulesAreMistakes(int steps, int sight, string mistake)
    {
        BattleSetup setup = CreateSetup("A..b", Thrower("A"), Somebody("b"));
        BattlePiece changed = setup.Pieces[0] with { Kind = setup.Pieces[0].Kind with { Steps = steps, Sight = sight } };

        Assert.Contains((setup with { Pieces = [changed, setup.Pieces[1]] }).FindMistakes(), text => text.StartsWith(mistake, StringComparison.Ordinal));
    }

    /// <summary>Begins a battle of A and b with somebody in the hole for each of the rounds.</summary>
    private static Battle CreateWithArrivals(string drawing, bool hidden, params int[] rounds)
    {
        BattleSetup setup = CreateSetup(drawing, Digger("A"), Somebody("b"));
        IEnumerable<BattlePiece> arrivals = rounds.Select(
            (round, index) => new BattlePiece($"Rat {index + 1}", Somebody("r"), Side.Raiders, setup.Holes[0], round));
        return Begin(drawing, setup with { Pieces = [.. setup.Pieces, .. arrivals], HasHiddenAreas = hidden });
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
