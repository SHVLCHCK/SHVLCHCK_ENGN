// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests.Fights;

/// <summary>The fight in the real room: it must be fair, end, and always be the same for the same keys.</summary>
public sealed class FightTests
{
    private const int StepsOfFiveMinutes = 5 * 60 * TestRoom.StepsPerSecond;

    /// <summary>With good reactions the room is not a wall, but nobody beats it asleep.</summary>
    [Fact]
    public void SomebodyWithHumanReactionsBeatsTheRoomMostTimes()
    {
        int won = Enumerable.Range(1, 12).Count(seed => Play(seed).IsWon);

        Assert.True(won >= 6, $"The automatic player won only {won} of 12 times.");
    }

    [Fact]
    public void WhoeverDoesNothingIsBeatenAndTheRoomIsOver()
    {
        RoomVisit visit = TestRoom.Begin();

        visit.WaitUntil(() => visit.IsOver, StepsOfFiveMinutes);

        Assert.False(visit.IsWon);
        Assert.True(visit.Heroine.IsBeaten);
    }

    [Fact]
    public void TheSameNumberAndKeysGiveTheSameFight()
    {
        Assert.Equal(Record(3), Record(3));
        Assert.NotEqual(Record(3), Record(4));
    }

    /// <summary>Every hit has a whole warning before it, and nobody attacks who has just come.</summary>
    [Fact]
    public void NobodyIsHurtWithoutAFullWarning()
    {
        for (int seed = 1; seed <= 4; seed++)
        {
            RoomVisit visit = TestRoom.Begin(seed);
            AutomaticPlayer player = new();
            Dictionary<int, int> warned = [];

            for (int step = 0; step < StepsOfFiveMinutes && !visit.IsOver && !visit.IsWon; step++)
            {
                if (!visit.Step(player.Decide(visit)))
                {
                    continue;
                }

                foreach (FightEvent happened in visit.Fight.Events)
                {
                    if (happened.Kind == FightEventKind.Hit && happened.Fighter == visit.Heroine)
                    {
                        string move = happened.Attacker!.Move!;
                        float seconds = move == "slam" ? 0.95f : move == "leap" ? 0.5f : 0.6f;
                        Assert.True(warned[happened.Attacker.Number] >= (seconds * TestRoom.StepsPerSecond) - 1f, $"'{move}' hit after too short a warning.");
                    }
                }

                foreach (Enemy enemy in visit.Enemies.All)
                {
                    Fighter fighter = enemy.Fighter;
                    warned[fighter.Number] = fighter.Part switch
                    {
                        WarnPart => fighter.PartIndex == 0 && fighter.PartProgress < 0.02f ? 1 : warned.GetValueOrDefault(fighter.Number) + 1,
                        StrikePart or DashPart => warned.GetValueOrDefault(fighter.Number),
                        _ => 0,
                    };
                }
            }
        }
    }

    [Fact]
    public void OnlyAFewAttackAtOnce()
    {
        RoomVisit visit = TestRoom.BeginAlone();
        SurroundHer(visit, 40);
        int most = 0;

        for (int step = 0; step < 900 && !visit.Heroine.IsBeaten; step++)
        {
            visit.Step(default);
            int attacking = 0;

            foreach (Enemy enemy in visit.Enemies.All)
            {
                attacking += enemy.Fighter.Part is WarnPart or StrikePart or DashPart ? 1 : 0;
            }

            most = Math.Max(most, attacking);
        }

        Assert.InRange(most, 1, 4);
    }

    [Fact]
    public void TouchingAnEnemyNeverHurts()
    {
        RoomVisit visit = TestRoom.BeginAlone();
        Enemy clod = visit.Enemies.Add("clod", visit.Feet + new Vector2(1f, 0f));

        for (int step = 0; step < 30; step++)
        {
            visit.Step(new RoomWish(Vector2.UnitX));
        }

        Assert.True(Vector2.Distance(clod.Fighter.Feet, visit.Feet) < 1.6f);
        Assert.Equal(visit.Heroine.MostHealth, visit.Heroine.Health);
    }

    /// <summary>Forty clods stand around her in two rings. She rolls through them in every direction.</summary>
    [Theory]
    [InlineData(1f, 0f)]
    [InlineData(0f, 1f)]
    [InlineData(0.7071f, 0.7071f)]
    [InlineData(-0.7071f, 0.7071f)]
    public void ARollGetsHerOutOfACrowd(float x, float y)
    {
        RoomVisit visit = TestRoom.BeginAlone();
        SurroundHer(visit, 40);
        visit.Wait(40);
        Vector2 before = visit.Feet;
        Vector2 way = new(x, y);

        visit.Step(new RoomWish(way, IsRolling: true));

        for (int step = 0; step < 30; step++)
        {
            visit.Step(new RoomWish(way));
        }

        Assert.True(Vector2.Dot(visit.Feet - before, way) > 2.2f, $"She only got {visit.Feet - before} far.");
        Assert.Equal(visit.Heroine.MostHealth, visit.Heroine.Health);
    }

    [Fact]
    public void ABigClodBecomesFourSmallOnesThatDoNotAttackAtOnce()
    {
        RoomVisit visit = TestRoom.BeginAlone(change: files => files with
        {
            Enemies = files.Enemies with
            {
                Enemies = files.Enemies.Enemies.ToDictionary(enemy => enemy.Key, enemy => enemy.Value with { Health = 1 }),
            },
        });
        Enemy big = visit.Enemies.Add("big-clod", visit.Feet + new Vector2(1.2f, 0f));
        visit.Wait(40);
        visit.Step(new RoomWish(Vector2.UnitX, IsSwinging: true));
        visit.WaitUntil(() => big.Fighter.IsBeaten, 30);
        visit.WaitUntil(() => visit.Enemies.All.Length == 4, 60);

        foreach (Enemy enemy in visit.Enemies.All)
        {
            Assert.Equal("clod", enemy.Name);
        }

        visit.Wait(2);

        foreach (Enemy enemy in visit.Enemies.All)
        {
            Assert.Equal(RoomVisit.ClimbOut, enemy.Fighter.Move);
        }
    }

    [Fact]
    public void TheRoomBeginsAgainOnlyWhenThePlayerWantsItAfterWinning()
    {
        RoomVisit visit = Play(FindWinningSeed());
        Assert.True(visit.IsWon);
        visit.Step(new RoomWish(default, IsSwinging: true));
        Assert.False(visit.IsOver);

        visit.Wait(2 * TestRoom.StepsPerSecond);
        Assert.False(visit.IsOver);
        visit.Step(new RoomWish(default, IsSwinging: true));

        Assert.True(visit.IsOver);
    }

    [Fact]
    public void AFightMakesNoGarbage()
    {
        RoomVisit visit = TestRoom.BeginAlone(change: files => files with
        {
            Fight = files.Fight with { Heroine = files.Fight.Heroine with { Health = 100_000 } },
        });
        SurroundHer(visit, 40);
        int step = 0;
        Action fight = () =>
        {
            for (int count = 0; count < 120; count++)
            {
                step++;
                visit.Step(new RoomWish(Vector2.UnitX, IsRolling: step % 90 == 0, IsDigging: step % 90 == 45));
            }
        };

        // At first, lists grow until everybody has attacked at once.
        for (int time = 0; time < 10; time++)
        {
            fight();
        }

        GarbageCheck.AssertMakesNone(fight);
    }

    private static int FindWinningSeed()
    {
        return Enumerable.Range(1, 30).First(seed => Play(seed).IsWon);
    }

    private static RoomVisit Play(int seed)
    {
        RoomVisit visit = TestRoom.Begin(seed);
        AutomaticPlayer player = new();

        for (int step = 0; step < StepsOfFiveMinutes && !visit.IsOver && !visit.IsWon; step++)
        {
            visit.Step(player.Decide(visit));
        }

        return visit;
    }

    /// <summary>Writes down where everybody was in each step.</summary>
    private static List<(Vector2 Heroine, int Health, Vector2 Enemies)> Record(int seed)
    {
        RoomVisit visit = TestRoom.Begin(seed);
        AutomaticPlayer player = new();
        List<(Vector2, int, Vector2)> places = [];

        for (int step = 0; step < 1800; step++)
        {
            visit.Step(player.Decide(visit));
            Vector2 sum = Vector2.Zero;

            foreach (Enemy enemy in visit.Enemies.All)
            {
                sum += enemy.Fighter.Feet;
            }

            places.Add((visit.Feet, visit.Heroine.Health, sum));
        }

        return places;
    }

    private static void SurroundHer(RoomVisit visit, int count)
    {
        for (int index = 0; index < count; index++)
        {
            float angle = index * MathF.Tau * 2f / count;
            float far = index < count / 2 ? 1.1f : 1.7f;
            visit.Enemies.Add("clod", visit.Feet + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * far));
        }
    }
}
