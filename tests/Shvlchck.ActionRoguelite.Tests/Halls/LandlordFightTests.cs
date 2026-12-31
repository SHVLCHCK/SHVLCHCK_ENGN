// 261231_code
// 261231_documentation
using Shvlchck.Traps;
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Halls;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.ActionRoguelite.Tests.Halls;

/// <summary>The fight against the Landlord with its real data: his stages, the bell, the walls, how he digs, and how it ends.</summary>
public sealed class LandlordFightTests
{
    /// <summary>A place right below the bell, from which a swing upward reaches it.</summary>
    private const float BelowBell = 0.7f;

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void EachStageRepeatsItsAttacks(int stage)
    {
        RoomVisit visit = BeginInStage(stage);
        Fighter landlord = visit.Hall!.Landlord!;
        IReadOnlyList<string> expected = visit.Files.Enemies.Enemies[LandlordFight.LandlordName].Stages![0].Moves!;
        List<string> seen = [];

        for (int step = 0; step < 90 * 60 && seen.Count < expected.Count * 2; step++)
        {
            visit.Step(default);
            foreach (FightEvent happened in visit.Fight.Events)
            {
                if (happened.Kind == FightEventKind.MoveBegan && happened.Fighter == landlord && expected.Contains(happened.Move!))
                {
                    seen.Add(happened.Move!);
                }
            }
        }

        int first = seen.IndexOf(expected[0]);
        Assert.Equal([.. expected, .. expected], [.. seen.Skip(first).Concat(seen.Take(first))]);
    }

    [Fact]
    public void BlowsCountOnlyWhileTheBellDazesHim()
    {
        RoomVisit visit = TestHall.Begin(change: Peaceful);
        Fighter landlord = visit.Hall!.Landlord!;
        Vector2 bell = visit.Hall.Bell.Place;
        Assert.True(visit.Enemies.TryMoveTo(FindLandlord(visit), bell + new Vector2(0f, 0.4f)));
        visit.WalkTo(bell - new Vector2(0f, BelowBell));
        int health = landlord.Health;
        landlord.Interrupt("landlord-roar");

        Assert.True(visit.Hall.CanBeDazed);

        Swing(visit, Vector2.UnitY);
        Assert.Equal((1, true), (visit.Hall.DazedCount, visit.Hall.IsDazed));

        Swing(visit, Vector2.UnitY);
        Assert.True(landlord.Health < health, "A blow on the dazed Landlord did nothing.");
        Assert.False(visit.Hall.Bell.IsReady);

        visit.WaitUntil(() => !visit.Hall.IsDazed);
        Swing(visit, Vector2.UnitY);
        Assert.Equal((1, false), (visit.Hall.DazedCount, visit.Hall.IsDazed));

        visit.WaitUntil(() => visit.Hall.Bell.IsReady);
        landlord.Interrupt("landlord-roar");
        Assert.True(visit.Enemies.TryMoveTo(FindLandlord(visit), bell + new Vector2(0f, 0.4f)));
        Swing(visit, Vector2.UnitY);
        Assert.Equal(2, visit.Hall.DazedCount);
    }

    [Fact]
    public void WithoutTheBellHisCoatStopsEveryBlow()
    {
        RoomVisit visit = TestHall.Begin(change: Peaceful);
        Fighter landlord = visit.Hall!.Landlord!;
        Vector2 place = visit.Hall.Bell.Place + new Vector2(5f, 1f);
        int health = landlord.Health;
        landlord.Interrupt("landlord-roar");
        visit.WalkTo(place - new Vector2(0f, 0.8f));
        Assert.True(visit.Enemies.TryMoveTo(FindLandlord(visit), place));

        visit.Step(new RoomWish(Vector2.UnitY * 0.4f, IsSwinging: true));
        visit.WaitUntil(() => visit.Fight.Count(FightEventKind.Blocked, landlord) > 0, mostSteps: 40);
        Assert.Equal((health, 0), (landlord.Health, visit.Hall.DazedCount));
    }

    [Fact]
    public void ABellWithoutHimNearOnlyRings()
    {
        RoomVisit visit = TestHall.Begin(change: Peaceful);
        StruckBell bell = visit.Hall!.Bell;
        visit.WalkTo(bell.Place - new Vector2(0f, 1.1f));
        Assert.True(visit.Enemies.TryMoveTo(FindLandlord(visit), bell.Place + new Vector2(0f, 3.4f)));

        Swing(visit, -Vector2.UnitY);
        Assert.True(float.IsInfinity(bell.SecondsSinceStruck), "She struck the bell behind her back.");

        Swing(visit, Vector2.UnitY);
        Assert.InRange(bell.SecondsSinceStruck, 0f, 1f);
        Assert.Equal((0, true), (visit.Hall.DazedCount, bell.IsReady));
    }

    /// <summary>He digs to her, and never comes up in a wall. Below the ground, nothing reaches him.</summary>
    [Theory]
    [InlineData(1.4f, 1.4f)]
    [InlineData(21.5f, 11.3f)]
    [InlineData(6.5f, 3.4f)]
    [InlineData(16.4f, 10.4f)]
    public void HeComesUpWhereSheStands(float x, float y)
    {
        RoomVisit visit = TestHall.Begin(change: files => TestHall.WithManyHearts(Peaceful(files)));
        Fighter landlord = visit.Hall!.Landlord!;
        visit.WalkTo(new Vector2(x, y));
        landlord.Interrupt("burrow");
        visit.WaitUntil(() => landlord.IsHidden);
        Assert.False(visit.Hall.CanBeDazed);

        visit.WaitUntil(() => landlord.Part is WarnPart);
        Assert.InRange(Vector2.Distance(landlord.Feet, visit.Feet), 0f, 1.2f);
        Vector2 place = landlord.Feet;
        int health = visit.Heroine.Health;

        visit.WaitUntil(() => landlord.Part is RestPart);
        Assert.Equal((place, health - 1), (landlord.Feet, visit.Heroine.Health));
        new HallWatcher(visit).Look();
    }

    /// <summary>The walls come from both sides again and again, with clods and her at random places, and she walks, rolls and digs by chance.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NobodyIsEverInsideAWallOrWithoutAWay(bool isMirrored)
    {
        for (int seed = 1; seed <= 12; seed++)
        {
            RoomVisit visit = TestHall.Begin(seed, change: TestHall.WithManyHearts, isMirrored: isMirrored);
            HallWatcher watcher = new(visit);
            RandomNumbers random = new(seed);
            PushingWalls walls = visit.Hall!.Walls;

            for (int clod = 0; clod < 14; clod++)
            {
                (int column, int row) = (random.NextInteger(1, visit.Map.Columns - 2), random.NextInteger(1, visit.Map.Rows - 2));

                if (visit.Map.GetShape(column, row) == TileShape.Empty)
                {
                    visit.Enemies.Add("clod", new Vector2(column + 0.5f, row + 0.3f));
                }
            }

            RandomWishes wishes = new(random);

            for (int step = 0; step < 25 * 60; step++)
            {
                if (random.NextBool(0.02f))
                {
                    walls.Begin(random.NextBool() ? walls.Left : walls.Right);
                }

                visit.Step(wishes.Next());
                watcher.Look();
            }
        }
    }

    [Fact]
    public void WithRandomKeysHeIsFairAndNeverHangs()
    {
        HashSet<string> moves = [];
        int hits = 0;

        for (int stage = 0; stage < 3; stage++)
        {
            for (int seed = 1; seed <= 4; seed++)
            {
                RoomVisit visit = BeginInStage(stage, seed, isMirrored: seed % 2 == 0);
                HallWatcher watcher = new(visit);
                RandomWishes wishes = new(new RandomNumbers(seed + 200));

                for (int step = 0; step < 50 * 60; step++)
                {
                    visit.Step(wishes.Next());
                    watcher.Look();
                }

                moves.UnionWith(watcher.Moves);
                hits += watcher.Hits;
            }
        }

        using GameData data = TestRoom.OpenGame();
        FightFiles files = FightFiles.Load(data);
        IEnumerable<string> all = files.Enemies.Enemies[LandlordFight.LandlordName].Stages!.SelectMany(stage => stage.Moves!);
        Assert.Subset(moves, all.ToHashSet());
        Assert.True(hits > 20, $"He hit her only {hits} times, so this says little.");
    }

    /// <summary>A player who knows all signs wins without any upgrade, in both directions.</summary>
    [Fact]
    public void WhoeverKnowsHimWins()
    {
        List<string> ends = [];

        for (int seed = 1; seed <= 12; seed++)
        {
            RoomVisit visit = TestHall.Begin(seed, isMirrored: seed % 2 == 0);
            AutomaticPlayer player = new();
            HallWatcher watcher = new(visit);
            HashSet<int> stages = [];
            int step = 0;

            for (; step < 240 * 60 && !visit.Heroine.IsBeaten && !visit.IsWon; step++)
            {
                stages.Add(visit.Hall!.Landlord?.Stage ?? 2);
                visit.Step(player.Decide(visit));
                watcher.Look();
            }

            ends.Add($"{(visit.IsWon ? "won" : "lost")} after {step / 60} s with {visit.Heroine.Health} hearts, saw {stages.Count} stages");
        }

        Assert.True(ends.Count(end => end.StartsWith("won", StringComparison.Ordinal) && end.EndsWith("3 stages", StringComparison.Ordinal)) >= 10, string.Join('\n', ends));
    }

    [Fact]
    public void WhenHeIsBeatenTheHallIsQuietAndTheRopeCounts()
    {
        RoomVisit visit = BeginInStage(2, health: 1);
        LandlordFight hall = visit.Hall!;
        hall.Walls.Begin(hall.Walls.Left);
        visit.Enemies.Add("clod", new Vector2(11.5f, 8.5f));
        visit.WaitUntil(() => hall.Walls.Left.Front > 2f);
        Assert.Equal((false, false), (visit.IsWon, hall.IsOver));

        AutomaticPlayer player = new();

        for (int step = 0; step < 60 * 60 && !hall.IsOver; step++)
        {
            visit.Step(player.Decide(visit));
        }

        Assert.True(hall.IsOver);
        Assert.Null(hall.Landlord);
        Assert.True(hall.Walls.Left.Phase is PushingWallPhase.GoesBack or PushingWallPhase.Rests);
        Assert.Equal(visit.Files.Hall.Bricks, visit.Enemies.Things.ToArray().Count(thing => thing.Name == RoomVisit.Brick));
        visit.WaitUntil(() => visit.Enemies.All.Length == 0 && hall.Walls.Left.Phase == PushingWallPhase.Rests);
        Assert.True(visit.IsWon);
    }

    [Fact]
    public void TheFightMakesNoGarbage()
    {
        RoomVisit visit = BeginInStage(2);
        RandomWishes wishes = new(new RandomNumbers(3));
        Action play = () =>
        {
            for (int step = 0; step < 120; step++)
            {
                visit.Step(wishes.Next());
            }
        };

        for (int time = 0; time < 60; time++)
        {
            play();
        }

        GarbageCheck.AssertMakesNone(play);
    }

    /// <summary>Begins the fight with only one of his stages. She has so many hearts that she sees all of it.</summary>
    private static RoomVisit BeginInStage(int stage, int seed = 1, bool isMirrored = false, int? health = null)
    {
        return TestHall.Begin(
            seed,
            change: files => TestHall.WithManyHearts(TestHall.ChangeLandlord(files, landlord =>
            {
                BossStage only = landlord.Stages![stage];
                return landlord with { Stages = [only with { Health = health ?? only.Health, BeginsWith = null }] };
            })),
            isMirrored: isMirrored);
    }

    private static Enemy FindLandlord(RoomVisit visit)
    {
        return visit.Enemies.All.ToArray().Single(enemy => enemy.Name == LandlordFight.LandlordName);
    }

    /// <summary>Lets her turn to a side and swing once.</summary>
    private static void Swing(RoomVisit visit, Vector2 way)
    {
        visit.Step(new RoomWish(way * 0.4f));
        visit.Step(new RoomWish(way * 0.4f, IsSwinging: true));
        visit.Wait(25);
    }

    /// <summary>He only roars, so that a test can put him where it wants.</summary>
    private static FightFiles Peaceful(FightFiles files)
    {
        return TestHall.ChangeLandlord(files, landlord => landlord with
        {
            Goes = new EnemyWalk { TilesPerSecond = 0.01f, SecondsToFullSpeed = 0f },
            Stages = [.. landlord.Stages!.Select(stage => stage with { SecondsBetweenMoves = 1000f })],
        });
    }

    /// <summary>What somebody does who presses keys by chance.</summary>
    private sealed class RandomWishes(RandomNumbers random)
    {
        private RoomWish wish;
        private int step;

        public RoomWish Next()
        {
            if (step++ % 20 != 0)
            {
                return wish with { IsSwinging = false, IsRolling = false, IsDigging = false };
            }

            wish = new RoomWish(
                new Vector2(random.NextInteger(-1, 1), random.NextInteger(-1, 1)),
                IsSwinging: random.NextBool(0.4f),
                IsRolling: random.NextBool(0.2f),
                IsDigging: random.NextBool(0.05f));
            return wish;
        }
    }
}
