// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Balance.Files;
using Shvlchck.Games.TurnedEarth.Balance.Measuring;
using Shvlchck.Games.TurnedEarth.Balance.Players;
using Shvlchck.Games.TurnedEarth.Balance.Playing;
using Shvlchck.Games.TurnedEarth.Opponent;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Grids;
using Shvlchck.TurnedEarth.Tests.Rules;
using PlayedContests = Shvlchck.Measuring.MeasuredGames<
    Shvlchck.Games.TurnedEarth.Balance.Playing.Contest, Shvlchck.Games.TurnedEarth.Balance.Playing.PlayedBattle>;

namespace Shvlchck.TurnedEarth.Tests.Balance;

/// <summary>Plays some battles as the measuring program does. The full check is started by hand.</summary>
public sealed class BattlePlayTests
{
    private const int StepsFromStart = 2;

    /// <summary>How many cores a computer has does not change what the program finds out.</summary>
    [Fact]
    public void OneCoreAndManyPlayTheSameBattles()
    {
        Contest[] contests =
        [
            CreateSmall("equal", PlayerRole.Beginner),
            CreateSmall("random", new PlayerRole(PlayerKind.Random, ComputerLevel.Easy)),
            CreateSmall("hide", new PlayerRole(PlayerKind.Hide, ComputerLevel.Easy)),
        ];

        Assert.Equal(PlayAll(contests, cores: 1), PlayAll(contests, cores: 4));
    }

    [Fact]
    public void DifferentNumbersGiveDifferentBattles()
    {
        ulong[] fingerprints = PlayAll([CreateSmall("equal", PlayerRole.Beginner)], cores: 4);

        Assert.InRange(fingerprints.Distinct().Count(), fingerprints.Length - 1, fingerprints.Length);
    }

    /// <summary>The measurement would be worth nothing if it could not tell a stronger side from an equal one.</summary>
    [Fact]
    public void OneHeartMoreWinsMoreOften()
    {
        Contest equal = CreateSmall("equal", PlayerRole.Beginner) with { SwapsSides = true };
        Contest heart = CreateSmall("heart", PlayerRole.Beginner with { WithOneHeartMore = "smith" }) with { SwapsSides = true };
        PlayedContests results = Measure([equal, heart], battles: 200, cores: 4);

        int equalWins = results[equal].Count(battle => battle.IsWon);
        int heartWins = results[heart].Count(battle => battle.IsWon);

        Assert.InRange(equalWins, 80, 120);
        Assert.InRange(heartWins, equalWins + 20, 200);
    }

    /// <summary>One battle of every contest of the real program, with all players and both maps, keeps to the rules.</summary>
    [Fact]
    public void EveryContestKeepsToTheRules()
    {
        BalanceFiles files = SmallBattles.Real;
        MeasuringPlan plan = new(files.Fairness.Targets, files.Mirror, files.Battles);
        PlayedContests results = BattlePlay.PrepareMany(plan.Contests, 1, StepsFromStart, files.Players, cores: 4).Finish();

        Assert.All(results.All, battle => Assert.Null(battle.BrokenRule));
        string report = FairnessReport.Write(plan, results);
        Assert.All(plan.MainContests, contest => Assert.Contains($"## {contest.Name}", report));
        Assert.All(plan.Questions, question => Assert.Contains(question.Text, report));
        Assert.Equal(plan.Contests.Count + 1, BattleList.Write(plan, results).Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
        Assert.Equal(plan.Contests.Count, plan.Contests.Select(contest => contest.Name).Distinct().Count());
    }

    [Fact]
    public void APartOfThePlanAsksOnlyWhatItCanAnswer()
    {
        BalanceFiles files = SmallBattles.Real;
        MeasuringPlan plan = new(files.Fairness.Targets, files.Mirror, files.Battles);

        plan.KeepOnly(["orchard-careful", "orchard-run"]);

        Assert.Equal(["orchard-careful", "orchard-run"], plan.Contests.Select(contest => contest.Name));
        Assert.Contains(plan.Questions, question => question.Text.StartsWith("Trick: Only runs", StringComparison.Ordinal));
        Assert.DoesNotContain(plan.Questions, question => question.Text.StartsWith("Beginner", StringComparison.Ordinal));
        PlayedContests results = BattlePlay.PrepareMany(plan.Contests, 1, StepsFromStart, files.Players, cores: 2).Finish();
        Assert.Contains("Careful wins on normal", FairnessReport.Write(plan, results));
    }

    /// <summary>The count comes from the commands, so a battle that is played again with them has to say the same.</summary>
    [Fact]
    public void ItCountsHowOftenTheBadgerIsStuck()
    {
        MeasuredBattle den = SmallBattles.Real.Battles.Single(battle => battle.Setup.Badger != Battle.Nobody);
        Contest contest = new("den", den, PlayerRole.Beginner, PlayerRole.Beginner);
        (PlayedBattle result, IReadOnlyList<BattleCommand> commands) = BattlePlay.Play(contest, 1, StepsFromStart, SmallBattles.Real.Players);
        Battle battle = new(BattlePlay.CreateSetup(contest, 1, StepsFromStart));
        BattleRules rules = new(battle.Setup);
        int stuck = 0;

        foreach (BattleCommand command in commands)
        {
            bool wasStuck = battle.GetPiece(den.Setup.Badger).IsStuck;
            rules.Do(battle, command);
            stuck += !wasStuck && battle.GetPiece(den.Setup.Badger).IsStuck ? 1 : 0;
        }

        Assert.True(stuck > 0);
        Assert.Equal(stuck, result.TimesBadgerStuck);
    }

    [Fact]
    public void TheTricksDoWhatTheyAreCalled()
    {
        Contest orchard = CreateReal(new PlayerRole(PlayerKind.Run, ComputerLevel.Easy));
        BattleCommand[] runs = PlayVillagers(orchard);
        BattleCommand[] sendsOne = PlayVillagers(orchard with { Tested = new PlayerRole(PlayerKind.Alone, ComputerLevel.Easy) });
        BattleCommand[] neverDigs = PlayVillagers(orchard with { Tested = PlayerRole.Beginner with { Without = "heroine" } });

        Assert.DoesNotContain(runs, command => command.Kind == CommandKind.Strike);
        Assert.Contains(runs, command => command.Kind == CommandKind.Go);
        Assert.Equal(["heroine"], sendsOne.Where(command => command.Kind == CommandKind.Go).Select(command => GetKey(orchard, command)).Distinct());
        Assert.DoesNotContain(neverDigs, command => command.Kind == CommandKind.Dig);
    }

    /// <summary>As long as two battles look the same to a side, every test player does the same in both.</summary>
    [Fact]
    public void NoTestPlayerKnowsWhatIsHidden()
    {
        int compared = 0;

        foreach (PlayerKind kind in Enum.GetValues<PlayerKind>())
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                Battle battle = new(TestFiles.Night.Battle);
                Battle other = battle.Copy();
                Assert.True(RandomBattles.ChangeWhatIsHidden(other, Side.Villagers, new Random(seed)) > 0);

                compared += CompareWhileTheyLookTheSame(new PlayerRole(kind, ComputerLevel.Easy), battle, other);
            }
        }

        Assert.True(compared > 100, $"Only {compared} commands were compared.");
    }

    [Fact]
    public void ARoleChangesOnlyWhatItSays()
    {
        PieceKind smith = TestFiles.Night.Battle.Pieces.First(piece => piece.Kind.Key == "smith").Kind;

        Assert.Equal(smith, PlayerRole.Careful.Change(smith));
        Assert.Equal(smith, (PlayerRole.Careful with { Without = "baker" }).Change(smith));
        Assert.False((PlayerRole.Careful with { Without = "smith" }).Change(smith).Blow.Pushes);
        Assert.Equal(smith with { Hearts = smith.Hearts + 1 }, (PlayerRole.Careful with { WithOneHeartMore = "smith" }).Change(smith));
    }

    [Fact]
    public void SwappingSidesLetsBothBeginEquallyOften()
    {
        Contest contest = CreateSmall("equal", PlayerRole.Careful) with { SwapsSides = true };

        Assert.Equal([Side.Villagers, Side.Raiders, Side.Villagers], Enumerable.Range(1, 3).Select(contest.GetTestedSide));
        Assert.Equal(PlayerRole.Beginner, contest.GetRole(1, Side.Raiders));
        Assert.Equal(PlayerRole.Beginner, contest.GetRole(2, Side.Villagers));
    }

    private static Contest CreateSmall(string name, PlayerRole tested)
    {
        return new Contest(name, SmallBattles.Mirror, tested, PlayerRole.Beginner);
    }

    private static Contest CreateReal(PlayerRole tested)
    {
        return new Contest("orchard", SmallBattles.Real.Battles[0], tested, PlayerRole.Beginner);
    }

    private static PlayedContests Measure(Contest[] contests, int battles, int cores)
    {
        return BattlePlay.PrepareMany(contests, battles, StepsFromStart, SmallBattles.Real.Players, cores).Finish();
    }

    private static ulong[] PlayAll(Contest[] contests, int cores)
    {
        return [.. Measure(contests, battles: 12, cores).All.Select(battle => battle.Fingerprint)];
    }

    private static BattleCommand[] PlayVillagers(Contest contest)
    {
        BattleSetup setup = BattlePlay.CreateSetup(contest, number: 1, StepsFromStart);
        return [.. BattlePlay.Play(contest, number: 1, StepsFromStart, SmallBattles.Real.Players).Commands
            .Where(command => command.Kind != CommandKind.EndTurn && setup.Pieces[command.Piece].Side == Side.Villagers)];
    }

    private static string GetKey(Contest contest, BattleCommand command)
    {
        return contest.Battle.Setup.Pieces[command.Piece].Kind.Key;
    }

    private static int CompareWhileTheyLookTheSame(PlayerRole role, Battle battle, Battle other)
    {
        BattleRules rules = new(battle.Setup);
        int compared = 0;

        foreach ((BattleCommand command, BattleCommand otherCommand) in PlanFirstTurn(role, battle).Zip(PlanFirstTurn(role, other)))
        {
            if (DescribeSeen(battle) != DescribeSeen(other))
            {
                break;
            }

            Assert.Equal(command, otherCommand);
            rules.Do(battle, command);
            rules.Do(other, otherCommand);
            compared++;
        }

        return compared;
    }

    private static string DescribeSeen(Battle battle)
    {
        BattleMap map = battle.Setup.Map;
        IEnumerable<string> tiles = Enumerable.Range(0, map.Columns * map.Rows)
            .Select(index => new GridPlace(index % map.Columns, index / map.Columns))
            .Select(tile => battle.Sees(Side.Villagers, tile) ? battle.GetEarth(tile).ToString() : "?");
        IEnumerable<string> pieces = Enumerable.Range(0, battle.PieceCount)
            .Select(piece => battle.SeesPiece(Side.Villagers, piece) ? battle.GetPiece(piece).ToString() : "?");
        return string.Join(' ', tiles.Concat(pieces));
    }

    private static IReadOnlyList<BattleCommand> PlanFirstTurn(PlayerRole role, Battle battle)
    {
        ITestPlayer player = SmallBattles.Real.Players.Create(role, battle.Setup, Side.Villagers, new RandomNumbers(1));
        return player.PlanTurn(battle, new SideNotes(new SideView(battle, Side.Villagers)));
    }
}
