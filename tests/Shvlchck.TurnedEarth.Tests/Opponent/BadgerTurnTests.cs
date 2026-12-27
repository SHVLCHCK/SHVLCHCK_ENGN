// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Opponent;
using Shvlchck.Games.TurnedEarth.Rules;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests.Opponent;

/// <summary>What everybody else makes of the badger when the computer leads them.</summary>
public sealed class BadgerTurnTests
{
    private const int TheBadger = 0;
    private const int First = 1;
    private const int Second = 2;

    public static TheoryData<string> Levels => [.. Enum.GetNames<ComputerLevel>()];

    [Theory]
    [MemberData(nameof(Levels))]
    public void WhoeverCanDigDigsInItsWay(string level)
    {
        Battle battle = CreateAnnounced("..........\n..........\nb.........\n..........\n......A...", new GridPlace(6, 2), Badger(), Digger("A"));

        LetPlay(battle, level);
        new BattleRules(battle.Setup).Do(battle, BattleCommand.CarryOut(TheBadger));

        Assert.True(battle.GetPiece(TheBadger).IsStuck);
        Assert.Equal(5, battle.GetPiece(First).Hearts);
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void WhoeverCannotDigGoesOutOfItsWay(string level)
    {
        Battle battle = CreateAnnounced("..........\n..........\nb....A....\n..........\n..........", new GridPlace(6, 2), Badger(), Somebody("A"));

        LetPlay(battle, level);

        Assert.False(battle.Announced.Contains(battle.GetPiece(First).Place));
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void NobodyWastesABlowOnItsThickSkin(string level)
    {
        Battle battle = CreateAnnounced("..........\n..A.......\nb.........\n..........\n..........", new GridPlace(6, 2), Badger(), Somebody("A"));

        ComputerTurn turn = LetPlay(battle, level);

        Assert.DoesNotContain(turn.Commands, command => command.Kind == CommandKind.Strike);
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void WhileItIsStuckEverybodyStrikesIt(string level)
    {
        Battle battle = Create("....A...\n........\nb.......\n....C...", Badger(), Somebody("A"), Somebody("C"));
        battle.Change(TheBadger, battle.GetPiece(TheBadger) with { TurnsStuck = 1 });

        LetPlay(battle, level);

        Assert.True(battle.GetPiece(TheBadger).Hearts <= 8, $"It still has {battle.GetPiece(TheBadger).Hearts} hearts.");
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void ItsRaidersStayOutOfItsWay(string level)
    {
        Battle battle = Create(
            "............\n............\nb...c.......\n............\n...........A", Badger(), Somebody("c", steps: 2), Somebody("A", steps: 0));
        new BattleRules(battle.Setup).Do(battle, BattleCommand.EndTurn);

        // Wherever it announces to come, whoever could be there has gone away at the end of the turn.
        LetPlay(battle, level);

        Assert.NotEqual(AnnouncedDeed.None, battle.Announced.Deed);
        Assert.False(battle.Announced.Contains(battle.GetPiece(First).Place), $"It is at {battle.GetPiece(First).Place}.");
    }

    /// <summary>First it does what it has announced, then it announces the next thing, and then the raiders plan.</summary>
    [Fact]
    public void TheBadgerIsTheFirstInTheTurnOfItsSide()
    {
        Battle battle = CreateAnnounced(
            "..........\n..........\nb.........\nc.........\n.........A", new GridPlace(6, 2), Badger(), Somebody("A", steps: 0), Somebody("c"));
        new BattleRules(battle.Setup).Do(battle, BattleCommand.EndTurn);

        ComputerTurn turn = LetPlay(battle, nameof(ComputerLevel.Normal));

        Assert.Equal(BattleCommand.CarryOut(TheBadger), turn.Commands[0]);
        Assert.True(turn.Commands[1].Kind is CommandKind.AnnounceCharge or CommandKind.DigIn, $"Then came {turn.Commands[1]}.");
        Assert.Contains(turn.Commands.Skip(2), command => command.Piece == Second);
    }

    [Fact]
    public void ItsRaidersThinkOfADitchThatTheHeroineCouldDig()
    {
        // The judge has to see a difference between a badger that will get stuck and one that will not.
        Battle free = CreateAnnounced("........\nb.......\n......A.", new GridPlace(6, 1), Badger(), Digger("A"));
        Battle caught = free.Copy();
        caught.SetEarth(new GridPlace(3, 1), Earth.Ditch);
        BattleJudge judge = new(free, ComputerBattle.CreateJudgeSettings(free.Setup), goal: null);

        Assert.True(judge.Judge(caught, Side.Villagers).Badger > judge.Judge(free, Side.Villagers).Badger);
        Assert.True(judge.Judge(caught, Side.Raiders).Badger < judge.Judge(free, Side.Raiders).Badger);
    }

    [Fact]
    public void EverythingAboutTheBadgerMakesAnotherSituation()
    {
        Battle battle = CreateAnnounced("..........\nb.........\n.........A", new GridPlace(6, 1), Badger(), Somebody("A"));
        Battle nothing = Create("..........\nb.........\n.........A", Badger(), Somebody("A"));
        Battle stuck = nothing.Copy();
        stuck.Change(TheBadger, stuck.GetPiece(TheBadger) with { TurnsStuck = 1 });
        Battle underground = nothing.Copy();
        underground.Change(TheBadger, underground.GetPiece(TheBadger) with { IsUnderground = true });

        ulong[] keys = [.. new[] { battle, nothing, stuck, underground }.Select(SituationKey.Find)];

        Assert.Equal(keys.Length, keys.Distinct().Count());
    }

    /// <summary>A side that sees nothing of the badger still imagines the battle with it and with what it announced.</summary>
    [Fact]
    public void TheImaginedBattleHasTheBadgerAndItsAnnouncementAlsoInTheDark()
    {
        Battle battle = CreateHidden("..........\nb.........\n.........A", Badger(), Somebody("A", sight: 1));
        BattleRules rules = new(battle.Setup);
        rules.Do(battle, BattleCommand.EndTurn);
        rules.Do(battle, BattleCommand.AnnounceCharge(TheBadger, new GridPlace(6, 1)));

        ImaginedBattle imagined = new(new SideView(battle, Side.Villagers));

        Assert.NotEqual(Battle.Nobody, imagined.Start.Setup.Badger);
        Assert.Equal(battle.Announced, imagined.Start.Announced);
    }

    /// <summary>Begins the turn of the villagers after the badger has announced a charge.</summary>
    private static Battle CreateAnnounced(string drawing, GridPlace goal, params ReadOnlySpan<PieceKind> kinds)
    {
        Battle battle = Create(drawing, kinds);
        BattleRules rules = new(battle.Setup);
        rules.Do(battle, BattleCommand.EndTurn);
        rules.Do(battle, BattleCommand.AnnounceCharge(TheBadger, goal));

        if (battle.Turn == Side.Raiders)
        {
            rules.Do(battle, BattleCommand.EndTurn);
        }

        return battle;
    }

    private static ComputerTurn LetPlay(Battle battle, string level)
    {
        return new ComputerBattle(battle).PlayTurn(ComputerBattle.GetSettings(Enum.Parse<ComputerLevel>(level)));
    }
}
