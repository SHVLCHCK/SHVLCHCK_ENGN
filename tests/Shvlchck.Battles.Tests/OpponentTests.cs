// 261230_code
// 261230_documentation
using System.Diagnostics;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Battles.Tests;

/// <summary>The computer plays whole battles, and sees what everybody would see.</summary>
public sealed class OpponentTests(ITestOutputHelper output)
{
    [Fact]
    public void ItPlaysWholeBattlesWithinTheRules()
    {
        Parallel.For(0, 120, number =>
        {
            (FightersFile fighters, BattleFile file) = RandomBattles.Create(number);
            BattleLevel level = (BattleLevel)(number % 3);
            Battle battle = new(fighters, file);
            BattleOpponent opponent = new(battle, new RandomNumbers(number), level);

            while (battle.End == BattleEnd.None)
            {
                string before = battle.Describe();
                PlayTurn(battle, opponent);
                Assert.NotEqual(before, battle.Describe());
            }
        });
    }

    [Fact]
    public void HowItIsSpreadOverStepsChangesNothing()
    {
        (FightersFile fighters, BattleFile file) = TestBattle.Read("mill");
        Battle battle = new(fighters, file);
        battle.Do(BattleCommand.EndTurn());

        if (battle.Turn == BattleSide.Heroes)
        {
            // Nobody of the enemies is there in the first round.
            Assert.Equal(2, battle.Round);
        }

        IReadOnlyList<BattleCommand>[] turns = [.. new[] { 7, 1000, int.MaxValue }.Select(situations =>
        {
            BattleOpponent opponent = new(battle, new RandomNumbers(5));
            opponent.Begin();

            while (!opponent.IsReady)
            {
                opponent.Step(situations);
            }

            return (IReadOnlyList<BattleCommand>)[.. opponent.Commands];
        })];
        Assert.Equal(turns[0], turns[1]);
        Assert.Equal(turns[0], turns[2]);
    }

    [Theory]
    [InlineData("S.r..", "hammer")]
    [InlineData("A..r..", "bow")]
    public void ItDoesWhatIsObvious(string drawing, string action)
    {
        Battle battle = TestBattle.Draw(drawing);
        battle.State.TakeHealth(battle.Find("rat").Number, 1);
        BattleOpponent opponent = new(battle, new RandomNumbers(1), BattleLevel.Hard);
        opponent.Begin();
        opponent.Step(int.MaxValue);
        Assert.Contains(opponent.Commands, command => command.Action == action);
    }

    [Fact]
    public void ItHealsAFriendWhenNobodyIsNearAndGoesForWhoeverIsKeptSafe()
    {
        Battle battle = TestBattle.Draw("CS....\n......\n######\n.....a");
        battle.State.TakeHealth(battle.Find("smith").Number, 5);
        BattleOpponent opponent = new(battle, new RandomNumbers(1), BattleLevel.Normal);
        opponent.Begin();
        opponent.Step(int.MaxValue);
        Assert.Contains(opponent.Commands, command => command.Action == "cake");

        BattleAim aim = new() { Kind = AimKind.KeepSafe, Fighter = "cook", LastRound = 9 };
        battle = TestBattle.Draw("S.r.C", aim);
        battle.Do(BattleCommand.EndTurn());
        opponent = new BattleOpponent(battle, new RandomNumbers(1), BattleLevel.Normal);
        opponent.Begin();
        opponent.Step(int.MaxValue);
        Assert.Contains(opponent.Commands, command => command.Action == "bite" && command.Target == battle.Find("cook").Number);
    }

    [Fact]
    public void AskingInTheWrongOrderIsExplained()
    {
        Battle battle = TestBattle.Draw("S.r");
        BattleOpponent opponent = new(battle, new RandomNumbers(1));
        Assert.Throws<InvalidOperationException>(() => opponent.Commands);
        Assert.Throws<InvalidOperationException>(() => opponent.Step());
        battle.Do(BattleCommand.Go(battle.Find("smith").Number, new Grids.GridPlace(1, 0)));
        battle.Act("smith", "hammer", "rat");
        Assert.Throws<InvalidOperationException>(opponent.Begin);
    }

    [Fact]
    public void JudgingMakesNoGarbage()
    {
        (FightersFile fighters, BattleFile file) = TestBattle.Read("squad");
        Battle battle = new(fighters, file);
        BattleTurnGame game = new(battle.Setup, new BattleJudge(battle.Setup, BattleWorth.Usual, 50));
        BattleState copy = battle.State.Copy();
        List<PlannedMove> moves = [];
        int sum = 0;

        GarbageCheck.AssertMakesNone(() =>
        {
            moves.Clear();
            game.Copy(battle.State, copy);
            game.ListMoves(copy, isAnswer: false, moves);

            foreach (PlannedMove move in moves)
            {
                game.Copy(battle.State, copy);
                sum += game.TryMove(copy, move) ? game.Judge(copy, 0) + (int)game.GetKey(copy) : 0;
            }
        });
        Assert.NotEqual(0, sum);
    }

    /// <summary>On the mill, no turn takes long, and the picture has time in each step.</summary>
    [Fact]
    public void ThinkingEndsSoon()
    {
        (FightersFile fighters, BattleFile file) = TestBattle.Read("mill");
        Battle battle = new(fighters, file, BattleLevel.Hard);
        BattleOpponent opponent = new(battle, new RandomNumbers(1));
        int most = 0;
        TimeSpan longest = TimeSpan.Zero;

        while (battle.End == BattleEnd.None)
        {
            long start = Stopwatch.GetTimestamp();
            PlayTurn(battle, opponent);
            longest = TimeSpan.FromTicks(Math.Max(longest.Ticks, Stopwatch.GetElapsedTime(start).Ticks));
            most = Math.Max(most, opponent.SituationCount);
        }

        output.WriteLine($"Ended with {battle.End} in round {battle.Round}. The longest turn had {most} situations and took {longest.TotalMilliseconds:F0} ms.");
        Assert.InRange(most, 1, 60000);
    }

    /// <summary>Hard plays both sides against easy, on battles in which both sides are the same.</summary>
    [Fact]
    public void HardWinsMoreOftenThanEasy()
    {
        Assert.InRange(CountWins(BattleLevel.Hard, BattleLevel.Easy), 65, 100);
        Assert.InRange(CountWins(BattleLevel.Normal, BattleLevel.Easy), 55, 100);
        Assert.InRange(CountWins(BattleLevel.Hard, BattleLevel.Normal), 50, 100);
    }

    private int CountWins(BattleLevel level, BattleLevel other)
    {
        const int BattleCount = 60;
        int wins = 0;
        int losses = 0;

        Parallel.For(0, BattleCount, number =>
        {
            Battle battle = TestBattle.Draw(CreateMirror(number / 2), new BattleAim { Kind = AimKind.DriveOff, LastRound = 15 });
            BattleSide side = (BattleSide)(number % 2);
            RandomNumbers random = new(number);
            BattleOpponent[] opponents = [new(battle, random, side == BattleSide.Heroes ? level : other), new(battle, random, side == BattleSide.Heroes ? other : level)];

            while (battle.End == BattleEnd.None)
            {
                PlayTurn(battle, opponents[(int)battle.Turn]);
            }

            if (battle.End != BattleEnd.RoundsRanOut)
            {
                Interlocked.Increment(ref battle.Winner == side ? ref wins : ref losses);
            }
        });

        output.WriteLine($"{level} won {wins} and lost {losses} of {BattleCount} against {other}.");
        return wins * 100 / Math.Max(wins + losses, 1);
    }

    /// <summary>Makes a map whose right half is the left one, mirrored, with the same people on both sides.</summary>
    private static string CreateMirror(int number)
    {
        const int Rows = 7;
        const int HalfColumns = 6;
        RandomNumbers random = new(number);
        char[][] half = [.. Enumerable.Range(0, Rows).Select(_ => Enumerable.Range(0, HalfColumns).Select(_ => random.Pick(".......,#~".ToCharArray())).ToArray())];

        foreach (char letter in random.Pick(new[] { "SAR", "SCB", "ABC", "RRB", "SAC" }))
        {
            half[random.NextInteger(0, Rows - 1)][random.NextInteger(0, 2)] = letter;
        }

        return string.Join('\n', half.Select(row => new string(row) + new string([.. row.Reverse().Select(char.ToLowerInvariant)])));
    }

    private static void PlayTurn(Battle battle, BattleOpponent opponent)
    {
        opponent.Begin();

        while (!opponent.IsReady)
        {
            opponent.Step(5000);
        }

        foreach (BattleCommand command in opponent.Commands)
        {
            battle.Do(command);
        }
    }
}
