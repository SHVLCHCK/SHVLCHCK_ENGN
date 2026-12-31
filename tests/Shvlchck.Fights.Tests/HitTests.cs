// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights.Tests;

/// <summary>Who is hit, and what a hit does.</summary>
public sealed class HitTests
{
    private readonly Fight fight = TestFight.Create();

    [Fact]
    public void OneAttackHitsEverybodyOnlyOnce()
    {
        Fighter hero = AddHero(TestFight.Strike(0.5f));
        Fighter near = AddRat(1f);
        Fighter alsoNear = AddRat(-1f);
        Fighter far = AddRat(5f);
        hero.Wish("attack");
        fight.Step(8);

        Assert.Equal((9, 9, 10), (near.Health, alsoNear.Health, far.Health));
    }

    [Fact]
    public void EachStrikeOfAMoveHitsAgain()
    {
        Fighter hero = AddHero(TestFight.Strike(0.1f), TestFight.Strike(0.1f));
        Fighter rat = AddRat(1f);
        hero.Wish("attack");
        fight.Step(3);

        Assert.Equal(8, rat.Health);
    }

    [Fact]
    public void NobodyHitsTheirOwnSideUnlessTheAttackSaysSo()
    {
        Fighter boar = Add(FightSide.Enemies, 0f, TestFight.Strike(0.1f));
        Fighter wildBoar = Add(FightSide.Enemies, 0f, TestFight.Strike(0.1f) with { HitsOwnSide = true });
        Fighter friend = AddRat(1f);

        boar.Wish("attack");
        fight.Step(2);
        Assert.Equal(10, friend.Health);

        wildBoar.Wish("attack");
        fight.Step(2);
        Assert.Equal((9, 9, 10), (friend.Health, boar.Health, wildBoar.Health));
    }

    [Fact]
    public void ThingsCanBeHitByBothSides()
    {
        Fighter hero = AddHero(TestFight.Strike(0.1f));
        Fighter rat = Add(FightSide.Enemies, 5f, TestFight.Strike(0.1f));
        Fighter jar = Add(FightSide.Things, 1f);
        Fighter otherJar = Add(FightSide.Things, 4f);
        hero.Wish("attack");
        rat.Wish("attack");
        fight.Step();

        Assert.Equal((9, 9), (jar.Health, otherJar.Health));
    }

    [Fact]
    public void TwoWhoStrikeAtTheSameMomentBothHit()
    {
        Fighter hero = AddHero(TestFight.Strike(0.1f, damage: 10));
        Fighter rat = Add(FightSide.Enemies, 1f, TestFight.Strike(0.1f, damage: 10));
        hero.Wish("attack");
        rat.Wish("attack");
        fight.Step();

        Assert.True(hero.IsBeaten && rat.IsBeaten);
    }

    [Fact]
    public void AHitPushesAwayAndDazes()
    {
        Fighter hero = AddHero(TestFight.Strike(0.1f) with { Push = new FightPush { Tiles = 2f, Seconds = 0.4f } });
        Fighter rat = AddRat(1.5f);
        hero.Wish("attack");
        fight.Step();
        Assert.True(rat.IsDazed);
        Assert.Equal(0f, rat.SpeedShare);

        List<float> speeds = [];

        for (int step = 0; step < 4; step++)
        {
            fight.Step();
            speeds.Add(rat.Velocity.X);
            Assert.Equal(step < 3, rat.IsDazed);
        }

        fight.Step();
        Assert.Equal(3.5f, rat.Feet.X, 4);
        Assert.Equal(speeds.OrderDescending(), speeds);
        Assert.False(rat.IsCarried);
        Assert.Equal(1f, rat.SpeedShare);
    }

    [Theory]
    [InlineData(0.5f, 1f)]
    [InlineData(0f, 0f)]
    public void SomebodyHeavyIsPushedLess(float pushShare, float tiles)
    {
        Fighter hero = AddHero(TestFight.Strike(0.1f) with { Push = new FightPush { Tiles = 2f, Seconds = 0.2f } });
        FighterSettings heavy = TestFight.Settings with { WhenHit = TestFight.Settings.WhenHit with { PushShare = pushShare } };
        Fighter boar = fight.Add(FightSide.Enemies, heavy, null, TestFight.Body, new Vector2(1f, 0f));
        hero.Wish("attack");
        fight.Step(6);

        Assert.Equal(1f + tiles, boar.Feet.X, 4);
    }

    [Fact]
    public void AStripPushesToWhereTheAttackerAims()
    {
        StrikePart thrust = TestFight.Strike(0.1f, new StripArea { Tiles = 3f, TilesWide = 1f });
        Fighter hero = AddHero(thrust with { Push = new FightPush { Tiles = 1f, Seconds = 0.1f } });
        Fighter rat = fight.Add(FightSide.Enemies, TestFight.Settings, null, TestFight.Body, new Vector2(2f, 0.4f));
        hero.TurnTo(TestFight.Right);
        hero.Wish("attack");
        fight.Step(3);

        Assert.Equal(new Vector2(3f, 0.4f), rat.Feet);
    }

    [Fact]
    public void AHitStopsTheMoveOfWhoeverIsHit()
    {
        Fighter hero = AddHero(TestFight.Strike(0.1f));
        Fighter rat = Add(FightSide.Enemies, 1f, new WindUpPart { Seconds = 0.3f }, TestFight.Strike(0.1f));
        rat.Wish("attack");
        fight.Step();
        hero.Wish("attack");
        fight.Step(6);

        Assert.Equal((10, 9), (hero.Health, rat.Health));
        Assert.Null(rat.Move);
    }

    [Fact]
    public void SomebodyStubbornGoesOnAndIsNotPushed()
    {
        FighterSettings stubborn = TestFight.Settings with { WhenHit = new WhenHit { DazedSeconds = 0.3f, StopsMove = false } };
        MovesFile moves = TestFight.Moves(("attack", [new WindUpPart { Seconds = 0.3f }, TestFight.Strike(0.1f)]));
        Fighter hero = AddHero(TestFight.Strike(0.1f) with { Push = new FightPush { Tiles = 2f, Seconds = 0.2f } });
        Fighter boar = fight.Add(FightSide.Enemies, stubborn, moves, TestFight.Body, new Vector2(1f, 0f));
        boar.Wish("attack");
        fight.Step();
        hero.Wish("attack");
        fight.Step(4);

        Assert.Equal((9, 9), (hero.Health, boar.Health));
        Assert.Equal(1f, boar.Feet.X);
    }

    [Fact]
    public void AfterAHitSomebodyCanBeSafeForAMoment()
    {
        FighterSettings settings = TestFight.Settings with { WhenHit = new WhenHit { DazedSeconds = 0.1f, StopsMove = true, SafeSeconds = 0.5f } };
        Fighter hero = fight.Add(FightSide.Players, settings, null, TestFight.Body, Vector2.Zero);
        Fighter rat = Add(FightSide.Enemies, 1f, TestFight.Strike(0.1f));
        rat.Wish("attack");
        fight.Step();
        Assert.True(hero.IsSafeAfterHit);

        rat.Wish("attack");
        fight.Step(2);
        Assert.Equal(9, hero.Health);

        fight.Step(4);
        Assert.False(hero.IsSafe);
        rat.Wish("attack");
        fight.Step();
        Assert.Equal(8, hero.Health);
    }

    [Fact]
    public void TwoHitsInTheSameStepDoNotBothCountForSomebodyWhoIsSafeAfterward()
    {
        FighterSettings settings = TestFight.Settings with { WhenHit = new WhenHit { DazedSeconds = 0f, StopsMove = true, SafeSeconds = 0.5f } };
        Fighter hero = fight.Add(FightSide.Players, settings, null, TestFight.Body, Vector2.Zero);
        Fighter left = Add(FightSide.Enemies, -1f, TestFight.Strike(0.1f));
        Fighter right = Add(FightSide.Enemies, 1f, TestFight.Strike(0.1f));
        left.Wish("attack");
        right.Wish("attack");
        fight.Step();

        Assert.Equal(9, hero.Health);
    }

    [Fact]
    public void ARollGetsOutOfAnAttackAndTheGameHearsItOnce()
    {
        MovesFile moves = TestFight.Moves(("roll", [new DashPart { Seconds = 0.4f, Tiles = 0f, SafeSeconds = 0.3f }]));
        Fighter hero = fight.Add(FightSide.Players, TestFight.Settings, moves, TestFight.Body, Vector2.Zero);
        Fighter rat = Add(FightSide.Enemies, 1f, TestFight.Strike(0.2f));
        hero.Wish("roll");
        rat.Wish("attack");
        int avoided = 0;

        for (int step = 0; step < 2; step++)
        {
            fight.Step();
            avoided += fight.Count(FightEventKind.Avoided);
        }

        Assert.Equal(1, avoided);
        Assert.Equal(10, hero.Health);
    }

    [Fact]
    public void AnAttackThatLastsLongerThanTheRollStillHits()
    {
        MovesFile moves = TestFight.Moves(("roll", [new DashPart { Seconds = 0.4f, Tiles = 0f, SafeSeconds = 0.2f }]));
        Fighter hero = fight.Add(FightSide.Players, TestFight.Settings, moves, TestFight.Body, Vector2.Zero);
        Fighter rat = Add(FightSide.Enemies, 1f, TestFight.Strike(0.5f));
        hero.Wish("roll");
        rat.Wish("attack");
        fight.Step(2);
        Assert.Equal(10, hero.Health);

        fight.Step(3);
        Assert.Equal(9, hero.Health);
    }

    [Fact]
    public void ADashHurtsWhoeverIsInTheWayOnce()
    {
        Fighter boar = Add(FightSide.Enemies, -3f, new DashPart { Seconds = 0.6f, Tiles = 6f, Damage = 2 });
        Fighter hero = AddHero();
        Fighter aside = fight.Add(FightSide.Players, TestFight.Settings, null, TestFight.Body, new Vector2(0f, 3f));
        boar.TurnTo(TestFight.Right);
        boar.Wish("attack");
        fight.Step(10);

        Assert.Equal((8, 10), (hero.Health, aside.Health));
        Assert.Equal(3f, boar.Feet.X, 4);
    }

    [Fact]
    public void ADashWithoutDamageHurtsNobody()
    {
        Fighter hero = AddHero(new DashPart { Seconds = 0.3f, Tiles = 3f });
        Fighter rat = AddRat(1f);
        hero.TurnTo(TestFight.Right);
        hero.Wish("attack");
        fight.Step(5);

        Assert.Equal(10, rat.Health);
    }

    [Fact]
    public void NobodyHitsThroughAWall()
    {
        Fight withWall = TestFight.Create((from, to) => from.X > 0.8f == to.X > 0.8f);
        MovesFile moves = TestFight.Moves(("attack", [TestFight.Strike(0.1f)]));
        Fighter hero = withWall.Add(FightSide.Players, TestFight.Settings, moves, TestFight.Body, Vector2.Zero);
        Fighter behindWall = withWall.Add(FightSide.Enemies, TestFight.Settings, null, TestFight.Body, new Vector2(1.5f, 0f));
        Fighter partlyBehind = withWall.Add(FightSide.Enemies, TestFight.Settings, null, TestFight.Body, new Vector2(1.2f, 0f));
        hero.Wish("attack");
        withWall.Step();

        Assert.Equal((10, 9), (behindWall.Health, partlyBehind.Health));
    }

    [Fact]
    public void SomebodyWhoIsBeatenStaysForAMomentAndIsThenGone()
    {
        Fighter hero = AddHero(TestFight.Strike(0.1f, damage: 20));
        Fighter rat = AddRat(1f);
        hero.Wish("attack");
        fight.Step();
        Assert.Equal((0, true, false), (rat.Health, rat.IsBeaten, rat.IsGone));
        Assert.Equal((1, 1), (fight.Count(FightEventKind.Hit), fight.Count(FightEventKind.Beaten)));

        // Nothing can hit them anymore.
        hero.Wish("attack");
        fight.Step(2);
        Assert.Equal(1f, rat.BeatenProgress);
        Assert.Equal(0, fight.Count(FightEventKind.Hit));
        Assert.False(rat.IsGone);

        fight.Step();
        Assert.True(rat.IsGone);
        Assert.Equal(1, fight.Count(FightEventKind.Gone));
        Assert.Equal(1, fight.Fighters.Length);
    }

    [Fact]
    public void AnEventSaysWhoWhereAndWithWhat()
    {
        Fighter hero = AddHero(TestFight.Strike(0.1f, damage: 3));
        Fighter rat = AddRat(1.5f);
        hero.Wish("attack");
        fight.Step();

        Assert.Equal(new FightEvent(FightEventKind.Hit, rat, hero, "attack", 3, new Vector2(1f, 0.5f)), fight.Events[^1]);
    }

    private Fighter AddHero(params MovePart[] parts)
    {
        return Add(FightSide.Players, 0f, parts);
    }

    private Fighter AddRat(float x)
    {
        return Add(FightSide.Enemies, x);
    }

    private Fighter Add(FightSide side, float x, params MovePart[] parts)
    {
        MovesFile? moves = parts.Length == 0 ? null : TestFight.Moves(("attack", parts));
        return fight.Add(side, TestFight.Settings, moves, TestFight.Body, new Vector2(x, 0f));
    }
}
