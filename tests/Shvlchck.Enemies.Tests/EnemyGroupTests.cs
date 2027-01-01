// 270101_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Fights;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Enemies.Tests;

/// <summary>Following somebody, alone and in a crowd.</summary>
public sealed class EnemyGroupTests
{
    [Fact]
    public void OnOpenGroundAnEnemyGoesStraightAndStopsBesideTheHero()
    {
        TestCrowd crowd = new(map: null, hero: new Vector2(8f, 6f));
        Enemy rat = crowd.Enemies.Add("rat", new Vector2(0f, 0f));
        crowd.StepSeconds(1f);
        Assert.Equal(6f / 8f, rat.Fighter.Feet.Y / rat.Fighter.Feet.X, 2);

        crowd.StepSeconds(3f);
        Assert.InRange(crowd.GetDistance(rat), 0.4f, 0.8f);
        Assert.True(rat.Velocity.Length() < 0.1f);
    }

    [Fact]
    public void AnEnemyFindsTheWayAroundWalls()
    {
        TileMap map = TestWalk.ReadMap(
            "...........",
            ".#########.",
            ".#.......#.",
            ".#.......#.",
            ".#.......#.",
            ".####.####.",
            "...........");
        TestCrowd crowd = new(map, hero: new Vector2(5.5f, 3.2f));
        Enemy rat = crowd.Enemies.Add("rat", new Vector2(5.5f, 6.3f));
        Enemy boar = crowd.Enemies.Add("boar", new Vector2(0.5f, 6.2f));
        crowd.StepSeconds(10f);

        // One of them may have to stand behind the other.
        Assert.InRange(crowd.GetDistance(rat), 0f, 1.6f);
        Assert.InRange(crowd.GetDistance(boar), 0f, 1.6f);
    }

    [Fact]
    public void WithoutAWayTheyStandStill()
    {
        TileMap map = TestWalk.ReadMap(
            ".....#...",
            ".....#...",
            ".....#...");
        TestCrowd crowd = new(map, hero: new Vector2(7.5f, 1.3f));
        Enemy rat = crowd.Enemies.Add("rat", new Vector2(1.5f, 1.3f));
        crowd.StepSeconds(2f);

        Assert.Equal(new Vector2(1.5f, 1.3f), rat.Fighter.Feet, new CloseEnough());

        map.SetShape(5, 1, TileShape.Empty);
        crowd.Enemies.UpdateAfterMapChange();
        crowd.StepSeconds(4f);
        Assert.InRange(crowd.GetDistance(rat), 0f, 1f);
    }

    [Fact]
    public void TheGameCanPutAnEnemySomewhereElse()
    {
        TileMap map = TestWalk.ReadMap(
            ".....#...",
            ".....#...",
            ".....#...");
        TestCrowd crowd = new(map, hero: new Vector2(7.5f, 1.3f));
        Enemy rat = crowd.Enemies.Add("rat", new Vector2(1.5f, 1.3f));
        crowd.StepSeconds(0.5f);

        Assert.False(crowd.Enemies.TryMoveTo(rat, new Vector2(5.5f, 1.3f)));
        Assert.Equal(new Vector2(1.5f, 1.3f), rat.Fighter.Feet, new CloseEnough());

        // Behind the wall it goes on at once.
        Assert.True(crowd.Enemies.TryMoveTo(rat, new Vector2(8.5f, 0.3f)));
        Assert.Equal(new Vector2(8.5f, 0.3f), rat.Fighter.Feet, new CloseEnough());
        crowd.StepSeconds(1f);
        Assert.InRange(crowd.GetDistance(rat), 0f, 1f);
    }

    [Fact]
    public void AnEnemyOnOpenGroundCanBePutAnywhere()
    {
        TestCrowd crowd = new(map: null, hero: Vector2.Zero);
        Enemy rat = crowd.Enemies.Add("rat", new Vector2(5f, 5f));

        Assert.True(crowd.Enemies.TryMoveTo(rat, new Vector2(-40f, 3f)));
        Assert.Equal(new Vector2(-40f, 3f), rat.Fighter.Feet);
    }

    [Fact]
    public void OnlyAnEnemyOfTheGroupCanBePutSomewhereElse()
    {
        TestCrowd crowd = new(map: null, hero: Vector2.Zero);
        TestCrowd other = new(map: null, hero: Vector2.Zero);
        Enemy stranger = other.Enemies.Add("rat", new Vector2(5f, 5f));

        Assert.Throws<ArgumentException>(() => crowd.Enemies.TryMoveTo(stranger, Vector2.One));
    }

    [Fact]
    public void ACrowdSurroundsTheHeroWithoutStandingInEachOther()
    {
        TestCrowd crowd = new(TestWalk.CreateField(60, 40), hero: new Vector2(40f, 20f));
        crowd.Fill(300, firstColumn: 1, firstRow: 1, columns: 20);
        crowd.StepSeconds(20f);

        // Nobody stands on the same ground: three hundred bodies with their room need a circle of about this size.
        Assert.All(crowd.Enemies.All.ToArray(), rat => Assert.InRange(crowd.GetDistance(rat), 0.3f, 9f));
        Assert.InRange(FindDeepestOverlap(crowd), 0f, 0.4f);

        // They are on all sides, not in a line.
        Assert.All(
            new[] { new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1f) },
            side => Assert.True(crowd.Enemies.All.ToArray().Count(rat => Vector2.Dot(rat.Fighter.Center - crowd.Hero.Center, side) > 1f) > 40));
    }

    [Fact]
    public void AStandingCrowdIsCalm()
    {
        TestCrowd crowd = new(TestWalk.CreateField(60, 40), hero: new Vector2(30f, 20f));
        crowd.Fill(100, firstColumn: 10, firstRow: 10, columns: 10);
        crowd.StepSeconds(15f);

        Vector2[] before = [.. crowd.Enemies.All.ToArray().Select(rat => rat.Fighter.Feet)];
        crowd.StepSeconds(1f);
        float[] ways = [.. crowd.Enemies.All.ToArray().Select((rat, index) => Vector2.Distance(rat.Fighter.Feet, before[index]))];
        Assert.InRange(ways.Average(), 0f, 0.1f);
    }

    [Fact]
    public void ThreeHundredGetThroughADoorOfOneTile()
    {
        string wall = new string('#', 9) + "." + new string('#', 8);
        TileMap map = TestWalk.ReadMap([.. Enumerable.Repeat(new string('.', 18), 26), wall, .. Enumerable.Repeat(new string('.', 18), 26)]);
        TestCrowd crowd = new(map, hero: new Vector2(9f, 10f));
        crowd.Fill(300, firstColumn: 0, firstRow: 28, columns: 18);

        int throughAfter20Seconds = 0;

        for (int second = 0; second < 80; second++)
        {
            crowd.StepSeconds(1f);
            throughAfter20Seconds = second == 19 ? CountThrough(crowd) : throughAfter20Seconds;
            Assert.All(crowd.Enemies.All.ToArray(), rat => Assert.False(GroundCheck.IsInsideGround(map, 0.6f, 0.4f, rat.Fighter.Feet)));
        }

        // Before the last one is through, those in front stand in the way, so the door must not be blocked for good.
        Assert.InRange(throughAfter20Seconds, 60, 300);
        Assert.Equal(300, CountThrough(crowd));

        static int CountThrough(TestCrowd crowd)
        {
            return crowd.Enemies.All.ToArray().Count(rat => rat.Fighter.Feet.Y < 26f);
        }
    }

    [Fact]
    public void ThoseWhoWereHitArePushedAndDoNotWalkUntilTheyAreFine()
    {
        TestCrowd crowd = new(TestWalk.CreateField(20, 20), hero: new Vector2(10f, 10f));
        Enemy rat = crowd.Enemies.Add("rat", new Vector2(9f, 10f));
        crowd.Hero.Wish("swing");
        crowd.Step();
        Assert.Equal(1, rat.Fighter.Health);

        crowd.StepSeconds(0.2f);
        float pushedTo = rat.Fighter.Feet.X;
        Assert.InRange(pushedTo, 7f, 7.6f);

        crowd.StepSeconds(0.15f);
        Assert.Equal(pushedTo, rat.Fighter.Feet.X, 2);

        crowd.StepSeconds(1.5f);
        Assert.InRange(crowd.GetDistance(rat), 0f, 1f);
    }

    [Fact]
    public void WhoeverIsBeatenGoesAwayAndSomebodyNewCanCome()
    {
        TestCrowd crowd = new(TestWalk.CreateField(20, 20), hero: new Vector2(10f, 10f));
        HashSet<int> numbers = [];

        for (int round = 0; round < 6; round++)
        {
            Enemy rat = crowd.Enemies.Add("rat", new Vector2(9f, 10f));
            Assert.True(numbers.Add(rat.Fighter.Number));
            Assert.Equal((2, Vector2.Zero), (rat.Fighter.Health, rat.Velocity));

            for (int swing = 0; swing < 2; swing++)
            {
                crowd.Hero.Wish("swing");
                crowd.StepSeconds(1f);
            }

            Assert.Equal(0, crowd.Enemies.All.Length);
        }
    }

    [Fact]
    public void TheSameSeedGivesTheSameCrowd()
    {
        Assert.Equal(Play(seed: 5), Play(seed: 5));
        Assert.NotEqual(Play(seed: 5), Play(seed: 6));

        static string Play(int seed)
        {
            TestCrowd crowd = CreateBusyCrowd(seed);

            for (int second = 0; second < 8; second++)
            {
                crowd.Hero.Wish("swing");
                crowd.StepSeconds(1f);
            }

            return string.Join(' ', crowd.Enemies.All.ToArray().Select(rat => $"{rat.Fighter.Feet.X:R},{rat.Fighter.Feet.Y:R}"));
        }
    }

    [Fact]
    public void ACrowdMakesNoGarbage()
    {
        TestCrowd crowd = CreateBusyCrowd(seed: 2);
        float side = 1f;

        GarbageCheck.AssertMakesNone(() =>
        {
            side = -side;

            for (int step = 0; step < 60; step++)
            {
                crowd.Hero.MoveTo(crowd.Hero.Feet + new Vector2(side * 0.05f, 0f));
                crowd.Step();
            }
        });
    }

    [Fact]
    public void WrongPlacesAndNamesSayWhatIsWrong()
    {
        TileMap map = TestWalk.ReadMap("..#", "...");
        TestCrowd crowd = new(map, hero: new Vector2(0.5f, 0.3f));

        Assert.Contains("a wall is there", Fail("rat", new Vector2(2.5f, 1.3f)), StringComparison.Ordinal);
        Assert.Contains("The enemies are 'rat', 'boar'.", Fail("cat", new Vector2(0.5f, 0.3f)), StringComparison.Ordinal);

        string Fail(string name, Vector2 feet)
        {
            return Assert.Throws<ArgumentException>(() => crowd.Enemies.Add(name, feet)).Message;
        }
    }

    private static TestCrowd CreateBusyCrowd(int seed)
    {
        TileMap map = TestWalk.ReadMap(
            [.. Enumerable.Repeat(new string('.', 30), 9), ".......#####..#####...........", .. Enumerable.Repeat(new string('.', 30), 10)]);
        TestCrowd crowd = new(map, hero: new Vector2(13f, 6f), seed);
        crowd.Fill(100, firstColumn: 5, firstRow: 12, columns: 20);
        return crowd;
    }

    /// <summary>Says how much of the room for two bodies is missing between those who are closest. 1 is all of it.</summary>
    private static float FindDeepestOverlap(TestCrowd crowd)
    {
        Fighter[] rats = [.. crowd.Enemies.All.ToArray().Select(rat => rat.Fighter)];
        float deepest = 0f;

        for (int first = 0; first < rats.Length; first++)
        {
            for (int second = first + 1; second < rats.Length; second++)
            {
                Vector2 way = (rats[first].Center - rats[second].Center) / ((rats[first].Body + rats[second].Body) / 2f);
                deepest = MathF.Max(deepest, 1f - way.Length());
            }
        }

        return deepest;
    }

    private sealed class CloseEnough : IEqualityComparer<Vector2>
    {
        public bool Equals(Vector2 first, Vector2 second)
        {
            return Vector2.Distance(first, second) < 0.01f;
        }

        public int GetHashCode(Vector2 vector)
        {
            return 0;
        }
    }
}
