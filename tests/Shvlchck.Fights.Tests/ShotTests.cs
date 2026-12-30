// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Fights.Tests;

/// <summary>Shots that fly, hit, follow, end at walls and are swept away.</summary>
public sealed class ShotTests
{
    private static readonly ShootPart Shoot = new() { Seconds = 0.1f, Shot = "spit" };

    [Fact]
    public void AShotFliesAndHitsTheFirstOneInItsWayOnce()
    {
        Fight fight = TestFight.Create();
        Fighter toad = AddToad(fight, TestShots.Spit with { Push = new FightPush { Tiles = 1f, Seconds = 0.2f } });
        Fighter first = AddHero(fight, 3f);
        Fighter second = AddHero(fight, 4f);
        toad.Wish("attack");
        fight.Step();
        Assert.Equal((1, 1), (fight.Count(FightEventKind.ShotFired), fight.Shots.Length));
        Assert.Equal(new Vector2(1f, 0.5f), fight.Shots[0].Place);
        Assert.Equal(new Vector2(0f, 0.5f), fight.Shots[0].PreviousPlace);

        fight.Step(2);
        Assert.Equal((9, 10, 0), (first.Health, second.Health, fight.Shots.Length));
        FightEvent hit = fight.Events.ToArray().Single(happened => happened.Kind == FightEventKind.Hit);
        Assert.Equal((toad, "attack", "spit", 1), (hit.Attacker, hit.Move, hit.Thing, hit.Damage));
        fight.Step(5);
        Assert.Equal(4f, first.Feet.X, 3);
    }

    [Fact]
    public void AFastShotNeverJumpsOverSomebody()
    {
        Fight fight = TestFight.Create();
        Fighter toad = AddToad(fight, TestShots.Spit with { TilesPerSecond = 200f, Tiles = 100f, Size = 0.1f });
        Fighter hero = fight.Add(FightSide.Players, TestFight.Settings, null, new Vector2(0.1f, 1f), new Vector2(33.3f, 0f));
        toad.Wish("attack");
        fight.Step(3);
        Assert.Equal(9, hero.Health);
    }

    [Fact]
    public void AShotEndsAtWallsAndAtTheEndOfItsWay()
    {
        Fight fight = TestFight.Create((from, to) => to.X < 2.5f);
        Fighter hero = AddHero(fight, 4f);
        AddToad(fight).Wish("attack");
        fight.Step(3);
        Assert.Equal((0, 10, 1), (fight.Shots.Length, hero.Health, fight.Count(FightEventKind.ShotEnded)));

        Fight open = TestFight.Create();
        Fighter tooFar = AddHero(open, 7f);
        AddToad(open).Wish("attack");
        open.Step(4);
        Assert.Equal(1, open.Shots.Length);
        open.Step(2);
        Assert.Equal((0, 10), (open.Shots.Length, tooFar.Health));
    }

    [Fact]
    public void ShotsSpreadAsAFanOrARing()
    {
        Assert.Equal([-20f, 0f, 20f], FindAngles(Shoot with { Count = 3, Degrees = 40f }));
        Assert.Equal([0f, 90f, 180f, -90f], FindAngles(Shoot with { Count = 4, Degrees = 360f }));

        static float[] FindAngles(ShootPart part)
        {
            Fight fight = TestFight.Create();
            AddToad(fight, part: part).Wish("attack");
            fight.Step();
            return [.. fight.Shots.ToArray().Select(shot => MathF.Round(float.RadiansToDegrees(MathF.Atan2(shot.Direction.Y, shot.Direction.X)), 2))];
        }
    }

    [Fact]
    public void AStrikeSweepsAShotAwayOnlyWhenTheFileSaysSo()
    {
        Assert.Equal((10, 1), Play(TestShots.Spit with { CanBeSweptAway = true }));
        Assert.Equal((9, 0), Play(TestShots.Spit));

        static (int Health, int SweptAway) Play(ShotSettings spit)
        {
            Fight fight = TestFight.Create();
            Fighter hero = fight.Add(
                FightSide.Players, TestFight.Settings, TestFight.Moves(("swing", [TestFight.Strike(1f)])), TestFight.Body, new Vector2(4f, 0f));
            hero.Wish("swing");
            AddToad(fight, spit).Wish("attack");
            int swept = 0;

            for (int step = 0; step < 6; step++)
            {
                fight.Step();
                swept += fight.Count(FightEventKind.ShotSweptAway);
            }

            return (hero.Health, swept);
        }
    }

    [Fact]
    public void WhoeverRollsLetsAShotPassAndHearsOfItOnce()
    {
        Fight fight = TestFight.Create();
        MovesFile roll = TestFight.Moves(("roll", [new DashPart { Seconds = 2f, Tiles = 0f, SafeSeconds = 2f }]));
        Fighter hero = fight.Add(FightSide.Players, TestFight.Settings, roll, TestFight.Body, new Vector2(2f, 0f));
        Fighter behind = AddHero(fight, 4f);
        hero.Wish("roll");
        AddToad(fight).Wish("attack");
        int avoided = 0;

        for (int step = 0; step < 6; step++)
        {
            fight.Step();
            avoided += fight.Count(FightEventKind.Avoided);
        }

        Assert.Equal((10, 9, 1), (hero.Health, behind.Health, avoided));
    }

    [Fact]
    public void AShotThatFollowsTurnsOnlyAsFastAsItCan()
    {
        Fight fight = TestFight.Create();
        Fighter hero = fight.Add(FightSide.Players, TestFight.Settings, null, TestFight.Body, new Vector2(4f, 4f));
        Fighter toad = AddToad(fight, TestShots.Spit with { TilesPerSecond = 5f, Tiles = 30f, TurnsDegreesPerSecond = 200f });
        toad.Wish("attack");
        fight.Step();
        Assert.Equal(20f, float.RadiansToDegrees(MathF.Atan2(fight.Shots[0].Direction.Y, fight.Shots[0].Direction.X)), 2);
        fight.Step(20);
        Assert.Equal(9, hero.Health);
        Assert.Equal(0, fight.Shots.Length);
    }

    [Fact]
    public void AShotStillKnowsWhoSentItWhenTheyAreGone()
    {
        Fight fight = TestFight.Create();
        Fighter toad = AddToad(fight, TestShots.Spit with { TilesPerSecond = 1f });
        int number = toad.Number;
        Fighter hero = AddHero(fight, 3f);
        toad.Wish("attack");
        fight.Step();
        fight.Remove(toad);

        for (int step = 0; hero.Health == 10; step++)
        {
            Assert.InRange(step, 0, 40);
            Assert.NotSame(toad, AddHero(fight, 50f));
            fight.Step();
        }

        Assert.Equal(number, fight.Events.ToArray().Single(happened => happened.Kind == FightEventKind.Hit).Attacker!.Number);
        fight.Step(2);
        Assert.Same(toad, AddHero(fight, 60f));
    }

    [Fact]
    public void ShotsAndCloudsMakeNoGarbage()
    {
        Fight fight = TestFight.Create();
        Fighter toad = AddToad(fight, TestShots.Spit with { Leaves = "stink" }, Shoot with { Count = 8, Degrees = 360f });
        AddHero(fight, 3f, health: 1000000);

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 100; step++)
            {
                toad.Wish("attack");
                fight.Step();
            }
        });
    }

    [Fact]
    public void TheReportNamesEverything()
    {
        Fight fight = TestFight.Create();
        Fighter toad = fight.Add(
            FightSide.Enemies, TestFight.Settings, TestShots.Moves(Shoot, new LeavePart { Seconds = 0.1f, Cloud = "stink" }), TestFight.Body, Vector2.Zero, "toad");
        toad.TurnTo(TestFight.Right);
        toad.Wish("attack");
        fight.Step(2);
        GameState state = new();
        fight.ReportState(state);
        string json = state.ToJson();

        Assert.All(["\"toad\"", "\"spit\"", "\"stink\"", "\"doing\": \"leave\"", "\"growth\""], part => Assert.Contains(part, json, StringComparison.Ordinal));
    }

    private static Fighter AddHero(Fight fight, float x, int health = 10)
    {
        return fight.Add(FightSide.Players, TestFight.Settings with { Health = health }, null, TestFight.Body, new Vector2(x, 0f));
    }

    private static Fighter AddToad(Fight fight, ShotSettings? spit = null, ShootPart? part = null)
    {
        MovesFile moves = TestShots.With(spit ?? TestShots.Spit, TestShots.Stink, part ?? Shoot);
        Fighter toad = fight.Add(FightSide.Enemies, TestFight.Settings, moves, TestFight.Body, Vector2.Zero);
        toad.TurnTo(TestFight.Right);
        return toad;
    }
}
