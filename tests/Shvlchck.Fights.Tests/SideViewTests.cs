// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Fights.Tests;

/// <summary>What is different when the fight is seen from the side: jumps, landings, pushes, touches and falling on somebody.</summary>
public sealed class SideViewTests
{
    private const float Tolerance = 0.0001f;

    [Fact]
    public void AJumpGoesUpAndDownAgainAndTheNextPartBeginsOnLanding()
    {
        Fight fight = CreateFight();
        Fighter frog = Add(fight, FightSide.Enemies, 0f, new JumpPart { Seconds = 1f, TilesHigh = 2f, Tiles = 5f }, TestFight.Strike(0.1f));
        frog.TurnTo(new Vector2(-1f, 3f));
        frog.Wish("attack");
        float highest = 0f;
        int steps = 0;

        for (; steps == 0 || frog.Part is JumpPart; steps++)
        {
            StepWithGround(fight, fallPerStep: 0f);
            highest = MathF.Max(highest, frog.Feet.Y);
        }

        Assert.Equal((2f, -5f, 0f), (MathF.Round(highest, 3), MathF.Round(frog.Feet.X, 3), MathF.Round(frog.Feet.Y, 3)));
        Assert.Equal(11, steps);
        Assert.IsType<StrikePart>(frog.Part);
    }

    [Fact]
    public void SomebodyWhoLandsEarlyGoesOnAtOnceAndSomebodyInTheAirAfterTheSeconds()
    {
        Fight fight = CreateFight();
        MovePart[] parts = [new JumpPart { Seconds = 1f, TilesHigh = 2f }, new RestPart { Seconds = 1f }];
        Fighter early = Add(fight, FightSide.Enemies, 0f, parts);
        Fighter late = Add(fight, FightSide.Enemies, 5f, parts);
        early.Wish("attack");
        late.Wish("attack");

        for (int step = 1; step <= 11; step++)
        {
            Assert.True(fight.BeginStep());
            Assert.Equal(step >= 5, early.Part is RestPart);
            Assert.Equal(step >= 11, late.Part is RestPart);
            early.MoveTo(early.Feet, isOnGround: step >= 4);
            late.MoveTo(late.Feet, isOnGround: false);
            fight.EndStep();
        }
    }

    [Fact]
    public void AMoveGoesOnWhenSomebodyLandsAndSlowsThemOnlyOnTheGround()
    {
        Fight fight = CreateFight();
        Fighter hero = Add(fight, FightSide.Players, 0f, new StrikePart { Seconds = 1f, Damage = 1, Area = new BodyArea(), SpeedShare = 0.4f });
        hero.Wish("attack");
        hero.MoveTo(new Vector2(0f, 2f), isOnGround: false);
        fight.BeginStep();
        Assert.Equal((1f, "attack"), (hero.SpeedShare, hero.Move));
        hero.MoveTo(new Vector2(0f, 1f), isOnGround: false);
        fight.EndStep();
        fight.BeginStep();
        hero.MoveTo(Vector2.Zero, isOnGround: true);
        fight.EndStep();
        Assert.Equal((0.4f, "attack"), (hero.SpeedShare, hero.Move));
        Assert.Equal(0.2f, hero.PartProgress, Tolerance);
    }

    [Fact]
    public void AShotCanBeSentOffInTheAirAndWhileRunning()
    {
        Fight fight = CreateFight();
        Fighter hero = Add(fight, FightSide.Players, 0f, new ShootPart { Seconds = 0.3f, Shot = "spit", SpeedShare = 1f });
        hero.MoveTo(new Vector2(0f, 4f), isOnGround: false);
        hero.TurnTo(TestFight.Right);
        hero.Wish("attack");
        fight.BeginStep();
        Assert.Equal((false, 1f), (hero.IsCarried, hero.SpeedShare));
        hero.MoveTo(new Vector2(1f, 4f), isOnGround: false);
        fight.EndStep();
        Assert.Equal((1, 4.5f), (fight.Shots.Length, fight.Shots[0].Place.Y));
    }

    /// <summary>What a warning shows and where the shot flies are at the same height.</summary>
    [Fact]
    public void AShotCanBeginLowerThanTheMiddleOfTheBody()
    {
        Fight fight = CreateFight();
        MovePart[] parts = [new WarnPart { Seconds = 0.1f }, new ShootPart { Seconds = 0.3f, Shot = "spit", TilesUp = 0.2f }];
        Fighter hero = Add(fight, FightSide.Players, 0f, parts);
        hero.TurnTo(TestFight.Right);
        hero.Wish("attack");
        fight.BeginStep();
        fight.EndStep();
        List<HitArea> areas = [];
        fight.FindWarnedAreas(hero, areas);
        Assert.Equal(0.2f, Assert.Single(areas).Place.Y);

        while (fight.Shots.Length == 0)
        {
            fight.BeginStep();
            fight.EndStep();
        }

        Assert.Equal(0.2f, fight.Shots[0].Place.Y);
    }

    [Fact]
    public void APushGoesToTheSideAndThrowsUp()
    {
        FightPush[] pushes =
            [new() { Tiles = 3f, Seconds = 1f }, new() { Tiles = 3f, Seconds = 1f, TilesHigh = 2f }, new() { Tiles = 3f, Seconds = 1f, TilesHigh = 0f }];

        foreach ((FightPush push, float expected) in pushes.Zip([1f, 2f, 0f]))
        {
            (float highest, Vector2 end) = Push(CreateFight(), push);
            Assert.InRange(highest, expected * 0.99f, expected + Tolerance);
            Assert.Equal((4f, 0.5f), (MathF.Round(end.X, 3), MathF.Round(end.Y, 3)));

            // Seen from above, it goes straight away from the attacker, whatever it says about the height.
            Vector2 way = Push(TestFight.Create(), push).End - new Vector2(1f, 0.5f);
            Assert.Equal((3f, 0.5f), (MathF.Round(way.Length(), 3), MathF.Round(way.Y / way.X, 3)));
        }
    }

    [Fact]
    public void TouchingHurtsOnlyThoseWhoseTouchIsDescribed()
    {
        Fight fight = TestFight.Create();
        Fighter hero = Add(fight, FightSide.Players, 0f);
        Add(fight, FightSide.Enemies, 0.5f);
        fight.Step(20);
        Assert.Equal(10, hero.Health);

        Fighter beetle = AddBeetle(fight, 0.5f);
        fight.Step();
        Assert.Equal(9, hero.Health);
        Assert.Contains(fight.Events.ToArray(), happened =>
            happened is { Kind: FightEventKind.Hit, Move: null, Thing: null } && happened.Attacker == beetle && happened.Fighter == hero);

        // Whoever stays there is not hurt in each step.
        fight.Step(4);
        Assert.Equal(9, hero.Health);
        fight.Step();
        Assert.Equal(8, hero.Health);
    }

    [Fact]
    public void WhoeverIsBeatenOrDazedHurtsNobodyByTouching()
    {
        Fight fight = CreateFight();
        Fighter hero = Add(fight, FightSide.Players, 0f, TestFight.Strike(0.1f, new BodyArea { TilesAround = 1f }));
        Fighter beetle = AddBeetle(fight, 1.5f);
        hero.Wish("attack");
        fight.Step();
        Assert.True(beetle.IsDazed);
        beetle.MoveTo(new Vector2(0.5f, 0f));
        fight.Step();
        Assert.Equal(10, hero.Health);
    }

    [Fact]
    public void FallingOnTopHurtsTheOneBelowAndBounces()
    {
        Fight fight = CreateFight();
        Fighter hero = AddJumper(fight, new Vector2(0f, 1.5f));
        Fighter beetle = AddBeetle(fight, 0.3f, health: 3);
        MoveAll(fight, hero, -0.7f);

        Assert.Equal((2, 10, 1.4f), (beetle.Health, hero.Health, hero.BounceTilesHigh));
        Assert.Equal((1, 1), (fight.Count(FightEventKind.JumpedOn), fight.Count(FightEventKind.Hit)));

        // On the way up again it does not count twice, and the touch does not hurt.
        for (int step = 0; step < 10; step++)
        {
            MoveAll(fight, hero, 0.05f);
            Assert.Equal((2, 10, 0f), (beetle.Health, hero.Health, hero.BounceTilesHigh));
        }

        // Once they were apart, both count again.
        MoveAll(fight, hero, 2f);
        MoveAll(fight, hero, -2.5f);
        Assert.Equal((1, 10), (beetle.Health, hero.Health));
    }

    [Theory]
    [InlineData(0.8f, 0.1f)]
    [InlineData(0.5f, 0f)]
    [InlineData(0.2f, -0.2f)]
    public void FromTheSideOrFromBelowItIsATouch(float height, float up)
    {
        Fight fight = CreateFight();
        Fighter hero = AddJumper(fight, new Vector2(0f, height));
        Fighter beetle = AddBeetle(fight, 0.3f);
        beetle.MoveTo(new Vector2(0.3f, 0f));
        MoveAll(fight, hero, up);
        Assert.Equal((3, 9, 0f), (beetle.Health, hero.Health, hero.BounceTilesHigh));
    }

    [Fact]
    public void WhoeverIsClosedLetsTheJumpBounceOff()
    {
        Fight fight = CreateFight();
        Fighter hero = AddJumper(fight, new Vector2(0f, 1.5f));
        FighterSettings hard = TestFight.Settings with { CanBeJumpedOn = true, OnlyHitWhenOpen = true };
        Fighter snail = fight.Add(FightSide.Enemies, hard, null, TestFight.Body, Vector2.Zero);
        MoveAll(fight, hero, -0.7f);
        Assert.Equal((10, 1.4f), (snail.Health, hero.BounceTilesHigh));
        Assert.Equal((1, 1, 0), (fight.Count(FightEventKind.JumpedOn), fight.Count(FightEventKind.Blocked), fight.Count(FightEventKind.Hit)));
    }

    [Fact]
    public void AWarningShowsTheWholeWayOfALeapAndNothingElse()
    {
        foreach (float side in new[] { 1f, -1f })
        {
            Fight fight = CreateFight();
            JumpPart leap = new() { Seconds = 1f, TilesHigh = 2f, Tiles = 5f, Damage = 1, TilesAround = 0.1f };
            Fighter frog = Add(fight, FightSide.Enemies, 0f, new WarnPart { Seconds = 0.2f }, leap);
            List<Fighter> targets = [];

            for (float x = -7f; x <= 7f; x += 0.37f)
            {
                for (float y = 0f; y <= 4f; y += 0.37f)
                {
                    targets.Add(fight.Add(FightSide.Players, TestFight.Settings, null, new Vector2(0.01f, 0.01f), new Vector2(x, y)));
                }
            }

            frog.TurnTo(new Vector2(side, 0f));
            frog.Wish("attack");
            StepWithGround(fight, 0f);
            List<HitArea> areas = [];
            fight.FindWarnedAreas(frog, areas);

            for (int step = 0; step < 20; step++)
            {
                StepWithGround(fight, 0f);
            }

            Assert.Contains(targets, target => target.Health < 10);

            foreach (Fighter target in targets.Where(target => target.Health < 10))
            {
                Assert.Contains(areas, area => Holds(area, target.Middle, slack: 0.1f));
            }

            // The place where it ends is an area of its own, after the pieces of the way.
            Assert.All(areas.SkipLast(1), area => Assert.True(area.IsWayOfJump));
            Assert.False(areas[^1].IsWayOfJump);
            Assert.True(Holds(areas[^1], new Vector2(5f * side, 0.3f), slack: 0f));
            Assert.False(Holds(areas[^1], new Vector2(3.5f * side, 0.3f), slack: 0f));

            // It is not much larger than the way either: right below the top nobody is hit, and nothing is shown.
            Assert.DoesNotContain(areas, area => Holds(area, new Vector2(2.5f * side, 0.9f), slack: 0f));
        }
    }

    [Fact]
    public void WhatOnlyWorksFromTheSideIsRefusedFromAbove()
    {
        Fight fight = TestFight.Create();
        ArgumentException jump = Assert.Throws<ArgumentException>(
            () => Add(fight, FightSide.Enemies, 0f, new JumpPart { Seconds = 1f, TilesHigh = 1f }));
        Assert.Contains("the part 'jump' in the move 'attack'", jump.Message);
        ArgumentException low = Assert.Throws<ArgumentException>(
            () => Add(fight, FightSide.Enemies, 0f, new ShootPart { Seconds = 1f, Shot = "spit", TilesUp = 0.2f }));
        Assert.Contains("'tilesUp' in the move 'attack'", low.Message);
        ArgumentException top = Assert.Throws<ArgumentException>(
            () => fight.Add(FightSide.Enemies, TestFight.Settings with { CanBeJumpedOn = true }, null, TestFight.Body, Vector2.Zero));
        Assert.Contains("isSeenFromTheSide: true", top.Message);
    }

    [Fact]
    public void TheReportSaysWhoStandsAndWhoJumps()
    {
        Fight fight = CreateFight();
        Fighter frog = Add(fight, FightSide.Enemies, 0f, new JumpPart { Seconds = 1f, TilesHigh = 2f });
        frog.Wish("attack");
        StepWithGround(fight, 0f);
        GameState state = new();
        fight.ReportState(state);
        string text = state.ToJson();
        Assert.Contains("\"doing\": \"jump\"", text);
        Assert.Contains("\"isOnGround\": false", text);
    }

    private static Fight CreateFight()
    {
        return new Fight(TestFight.StepsPerSecond, isSeenFromTheSide: true);
    }

    private static Fighter Add(Fight fight, FightSide side, float x, params MovePart[] parts)
    {
        return fight.Add(side, TestFight.Settings, parts.Length == 0 ? null : TestShots.Moves(parts), TestFight.Body, new Vector2(x, 0f));
    }

    private static Fighter AddBeetle(Fight fight, float x, int health = 3)
    {
        FighterSettings settings = TestFight.Settings with
        {
            Health = health,
            Touch = new FightTouch { Damage = 1 },
            CanBeJumpedOn = fight.IsSeenFromTheSide ? true : null,
            WhenHit = new WhenHit { DazedSeconds = 0.3f, StopsMove = true },
        };
        return fight.Add(FightSide.Enemies, settings, null, TestFight.Body, new Vector2(x, 0f));
    }

    private static Fighter AddJumper(Fight fight, Vector2 feet)
    {
        FighterSettings settings = TestFight.Settings with { JumpsOn = new JumpOnTop { Damage = 1, BounceTilesHigh = 1.4f } };
        Fighter hero = fight.Add(FightSide.Players, settings, null, TestFight.Body, feet);
        hero.MoveTo(feet, isOnGround: false);
        return hero;
    }

    /// <summary>Goes on by one step in which only the hero moves, up or down through the air.</summary>
    private static void MoveAll(Fight fight, Fighter hero, float up)
    {
        Assert.True(fight.BeginStep());
        hero.MoveTo(hero.Feet + new Vector2(0f, up), isOnGround: false);
        fight.EndStep();
    }

    /// <summary>Goes on by one step with level ground at the height 0.</summary>
    private static void StepWithGround(Fight fight, float fallPerStep)
    {
        if (!fight.BeginStep())
        {
            return;
        }

        foreach (Fighter fighter in fight.Fighters)
        {
            Vector2 feet = fighter.Feet + (fighter.IsCarried ? fighter.Velocity / TestFight.StepsPerSecond : new Vector2(0f, -fallPerStep));
            fighter.MoveTo(Vector2.Max(feet, new Vector2(float.MinValue, 0f)), isOnGround: feet.Y <= Tolerance);
        }

        fight.EndStep();
    }

    private static (float Highest, Vector2 End) Push(Fight fight, FightPush push)
    {
        StrikePart strike = new() { Seconds = 0.1f, Damage = 1, Area = new CircleArea { Tiles = 2f }, Push = push };
        Fighter attacker = Add(fight, FightSide.Players, 0f, strike);
        Fighter target = fight.Add(FightSide.Enemies, TestFight.Settings, null, TestFight.Body, new Vector2(1f, 0.5f));
        attacker.Wish("attack");
        float highest = 0f;

        for (int step = 0; step < 15; step++)
        {
            fight.Step();
            highest = MathF.Max(highest, target.Feet.Y - 0.5f);
        }

        return (highest, target.Feet);
    }

    private static bool Holds(HitArea area, Vector2 place, float slack)
    {
        Vector2 way = place - area.Place;
        float along = Vector2.Dot(way, area.Direction);
        float across = MathF.Abs((way.X * area.Direction.Y) - (way.Y * area.Direction.X));
        return along >= -slack && along <= area.Tiles + slack && across <= (area.TilesWide / 2f) + slack;
    }
}
