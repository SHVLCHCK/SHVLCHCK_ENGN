// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Fighting;
using Shvlchck.Games.DeepSett.Walking;

namespace Shvlchck.DeepSett.Tests.Fighting;

/// <summary>What the giant honey badger does, one thing at a time, in small dens.</summary>
public sealed class BadgerTests
{
    /// <summary>The badger is at the left and she is at the right, with soft ground between them.</summary>
    private static readonly string[] WithSoftGroundBetween =
    [
        "....................",
        "....................",
        "....................",
        "....D....,......S...",
        "....................",
        "....................",
        "....................",
        "....................",
    ];

    private static readonly string[] WithoutSoftGround =
    [
        "....................",
        "....................",
        "....................",
        "....D...........S...",
        "....................",
        "....................",
        "....................",
        "....................",
    ];

    /// <summary>The usual rules, but it notices her at once, only charges, and does not walk around before that.</summary>
    private static readonly RunRules OnlyCharging = TestRules.WithoutImpact
        .ChangeBadger(badger => badger with { NoticesWithinTiles = 30f, WaitsAtTiles = 12f })
        .ChangeStages(stage => stage with { Attacks = [BadgerAttack.Charge], LeavesClouds = false });

    private static readonly RunRules OnlyDigging = OnlyCharging
        .ChangeStages(stage => stage with { Attacks = [BadgerAttack.Dig, BadgerAttack.Dig, BadgerAttack.Dig, BadgerAttack.Charge], LeavesClouds = true });

    [Fact]
    public void ItWaitsUntilSheComesNear()
    {
        AreaRun run = Arena.Start(OnlyCharging.ChangeBadger(badger => badger with { NoticesWithinTiles = 9f }), WithoutSoftGround);
        run.Play(300);
        Assert.Equal((BadgerState.Waiting, false), (run.Badger!.State, run.Badger.IsFighting));

        run.PlayUntil(() => run.Has(FightEventKind.BadgerNoticed), new HeroInput(new Vector2(-1f, 0f)));

        Assert.Equal((BadgerState.Roaring, true), (run.Badger.State, run.Badger.IsFighting));
        Assert.InRange(run.Hero.Box.Middle.X - run.Badger.Box.Middle.X, 8.5f, 9.1f);
    }

    /// <summary>It is much larger than she is, and stays on the largest rectangle of free ground.</summary>
    [Fact]
    public void ItLivesInTheLargestOpenRectangle()
    {
        AreaRun run = Arena.Start(TestRules.Usual, "#######", "#.....#", "#..D..#", "#.....#", "###.###", "###S###");

        Assert.Equal(new BadgerDen(Column: 1, Row: 2, Columns: 5, Rows: 3), run.Badger!.Den);
        Assert.True(run.Badger.Box.Size.X > 3f * run.Hero.Box.Size.X);
        Assert.Equal((new Vector2(2f, 2f), new Vector2(5f, 2f)), (run.Badger.Den.KeepInside(new Vector2(-9f, 0f), new BoxSize { TilesWide = 2f, TilesHigh = 1f }), run.Badger.Den.KeepInside(new Vector2(99f, 0f), new BoxSize { TilesWide = 2f, TilesHigh = 1f })));
    }

    [Fact]
    public void ABlowBouncesOffWhileItIsOnItsFeet()
    {
        AreaRun run = Arena.Start(OnlyCharging, WithoutSoftGround);
        HashSet<BadgerState> hitDuring = [];
        int swing = 0;

        run.Play(1200, afterStep: () => { });

        for (int step = 0; step < 3000; step++)
        {
            BadgerState state = run.Badger!.State;
            Vector2 way = run.Badger.Box.Middle - run.Hero.Box.Middle;
            run.Step(new HeroInput(way, IsSwingPressed: swing++ % 30 == 0));
            hitDuring.UnionWith(run.Has(FightEventKind.BlowBouncedOff) ? [state] : []);
        }

        Assert.NotEmpty(hitDuring);
        Assert.DoesNotContain(BadgerState.Stuck, hitDuring);
        Assert.Equal((0, OnlyCharging.Badger.Stages[0].Hits), (run.Badger!.StageIndex, run.Badger.HitsLeft));
    }

    /// <summary>It stops aiming before it runs, so somebody who steps aside then is safe.</summary>
    [Fact]
    public void AChargeGoesWhereSheWas()
    {
        AreaRun run = Arena.Start(OnlyCharging, WithoutSoftGround);
        run.PlayUntil(() => run.Has(FightEventKind.BadgerWarned));
        int stepsWithoutAiming = TestRules.Times.Count(OnlyCharging.Badger.Charge.SecondsWithoutAiming);
        run.PlayUntil(() => run.Badger!.StepsUntilAttack < stepsWithoutAiming);
        Vector2 aim = run.Badger!.Aim;

        run.PlayUntil(() => run.Badger.State == BadgerState.Resting, new HeroInput(new Vector2(0f, -1f)));

        Assert.Equal(aim, run.Badger.Aim);
        Assert.Equal(OnlyCharging.Fight.MostHits, run.Hero.HitsLeft);
    }

    [Fact]
    public void AChargeHurtsHerOnceAndPushesHerAway()
    {
        AreaRun run = Arena.Start(OnlyCharging, WithoutSoftGround);
        run.PlayUntil(() => run.Has(FightEventKind.HeroHurt));
        float before = run.Hero.Feet.X;

        run.PlayUntil(() => run.Badger!.State != BadgerState.Charging);
        run.Play(30);

        Assert.Equal(OnlyCharging.Fight.MostHits - 1, run.Hero.HitsLeft);
        Assert.True(run.Hero.Feet.X > before + 1f);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AChargeGetsStuckInSoftGroundAndMuchLongerInAHole(bool hasHole)
    {
        AreaRun run = Arena.Start(OnlyCharging, WithSoftGroundBetween);

        if (hasHole)
        {
            run.Area.Dig(9, 4);
        }

        run.PlayUntil(() => run.Has(FightEventKind.BadgerGotStuck));
        Assert.True(run.Badger!.CanBeHurt);
        int steps = run.PlayUntil(() => run.Badger.State != BadgerState.Stuck);

        float seconds = hasHole ? OnlyCharging.Badger.Stages[0].SecondsStuckInHole : OnlyCharging.Badger.Stuck.SecondsInSoftGround;
        Assert.InRange(steps, TestRules.Times.Count(seconds) - 1, TestRules.Times.Count(seconds) + 1);
        Assert.Equal(new Vector2(9.5f, 4.5f), run.Badger.Box.Middle);
        Assert.Equal(BadgerState.BreakingFree, run.Badger.State);
    }

    /// <summary>The hole fills in, so there is always as much soft ground as at first.</summary>
    [Fact]
    public void WhenItComesFreeSheCanDigThereAgain()
    {
        AreaRun run = Arena.Start(OnlyCharging, WithSoftGroundBetween);
        run.Area.Dig(9, 4);

        run.PlayUntil(() => run.Badger!.State == BadgerState.BreakingFree);
        Assert.True(run.Area.IsHole(9, 4));
        run.PlayUntil(() => run.Badger!.State == BadgerState.Bursting);

        Assert.Equal((false, true, true), (run.Area.IsHole(9, 4), run.Area.IsSoftGround(9, 4), run.Area.CanDig(9, 4)));
    }

    /// <summary>With the usual button, while the badger is after her.</summary>
    [Fact]
    public void SheCanDigWhileSheFights()
    {
        AreaRun run = Arena.Start(
            OnlyCharging, "....................", "....................", "....................", "....................", "....D...........S,..",
            "....................", "....................", "....................");
        run.PlayUntil(() => run.Badger!.IsFighting);
        run.Play(4, new HeroInput(new Vector2(1f, 0f)));
        run.Play(8);

        Assert.NotNull(run.CanDig);
        run.Step(new HeroInput(default, IsUsePressed: true));
        run.Play(50);

        Assert.True(run.Area.IsHole(17, 3));
    }

    [Fact]
    public void OneSwingHurtsItOnceWhileItIsStuckAndTheLastBlowBeginsTheNextStage()
    {
        RunRules rules = OnlyCharging.ChangeStages(stage => stage with { Hits = 2 });
        AreaRun run = StartStuck(rules);

        HitOnce(run);
        Assert.Equal((0, 1), (run.Badger!.StageIndex, run.Badger.HitsLeft));
        run.Play(20);
        Assert.Equal(1, run.Badger.HitsLeft);
        HitOnce(run);

        Assert.Equal((1, 2, BadgerState.BreakingFree), (run.Badger.StageIndex, run.Badger.HitsLeft, run.Badger.State));
        run.PlayUntil(() => run.Has(FightEventKind.BadgerStageBegan));
        Assert.Equal(BadgerState.Roaring, run.Badger.State);
    }

    [Fact]
    public void AfterTheLastBlowOfTheLastStageItFleesAndStaysAway()
    {
        RunRules rules = OnlyCharging.ChangeBadger(badger => badger with { Stages = [badger.Stages[2] with { Hits = 1 }] });
        AreaRun run = StartStuck(rules);

        HitOnce(run);
        Assert.Equal((BadgerState.Defeated, false), (run.Badger!.State, run.Badger.IsFighting));
        run.PlayUntil(() => run.Badger.IsUnderground);
        run.PlayUntil(() => run.Badger.IsDrivenOff);

        Assert.True(run.Badger.Box.UpperRight.Y >= run.Badger.Den.Row + run.Badger.Den.Rows - 0.01f);
        Assert.Contains((4, 4), run.ListBeatenHomes());
        AreaRun later = new(run.Source, rules, new RandomNumbers(1), Arena.StepsPerSecond, run.ReturnsTo with { BeatenHomes = run.ListBeatenHomes() });
        Assert.Null(later.Badger);
        Assert.Contains((4, 4), later.ListBeatenHomes());
    }

    /// <summary>The burst is a circle around the mound, and the mound follows her until it warns.</summary>
    [Fact]
    public void ItDigsUnderFollowsHerAndBurstsUp()
    {
        AreaRun run = Arena.Start(OnlyDigging, WithoutSoftGround);
        run.PlayUntil(() => run.Has(FightEventKind.BadgerDugIn));
        run.PlayUntil(() => run.Badger!.IsUnderground);
        Assert.Single(run.Clouds.All);
        float before = Vector2.Distance(run.Badger!.Box.Middle, run.Hero.Box.Middle);
        run.PlayUntil(() => run.Has(FightEventKind.BadgerWarned));
        Vector2 mound = run.Badger.Feet;
        Assert.True(Vector2.Distance(run.Badger.Box.Middle, run.Hero.Box.Middle) < before - 3f);

        run.PlayUntil(() => run.Has(FightEventKind.BadgerBurstUp));

        Assert.Equal(mound, run.Badger.Feet);
    }

    [Theory]
    [InlineData(0f, true)]
    [InlineData(1.2f, true)]
    [InlineData(2.4f, false)]
    public void TheBurstHurtsOnlyNearTheMound(float tilesAway, bool isHurt)
    {
        RunRules rules = OnlyDigging.ChangeBadger(badger => badger with { Tunnel = badger.Tunnel with { MostSeconds = 20f } });
        AreaRun run = Arena.Start(rules, WithoutSoftGround);
        run.PlayUntil(() => run.Badger!.State == BadgerState.BurstWarning);
        run.PlayUntil(
            () => Vector2.Distance(run.Hero.Box.Middle, run.Badger!.Box.Middle) >= tilesAway || run.Badger.State != BadgerState.BurstWarning,
            new HeroInput(new Vector2(1f, 0f)));
        run.PlayUntil(() => run.Badger!.State == BadgerState.Resting);

        Assert.Equal(isHurt ? rules.Fight.MostHits - 1 : rules.Fight.MostHits, run.Hero.HitsLeft);
    }

    [Fact]
    public void ACloudHurtsOnlyWhenItHasGrownAndGoesAway()
    {
        FightEvents events = new();
        StinkCloudRules rules = TestRules.Usual.Badger.Cloud;
        StinkClouds clouds = new(rules, TestRules.Times, events);
        AreaRun run = Arena.Start(TestRules.WithoutImpact, "...", ".S.", "...");
        Hero hero = run.Hero;
        clouds.Add(hero.Box.Middle);

        for (int step = 1; step < TestRules.Times.Count(rules.SecondsToGrow); step++)
        {
            clouds.Step();
            Assert.False(clouds.TouchHero(hero));
        }

        clouds.Step();
        Assert.True(clouds.TouchHero(hero));
        Assert.False(clouds.TouchHero(hero));

        for (int step = 0; step <= TestRules.Times.Count(rules.Seconds); step++)
        {
            Assert.Single(clouds.All);
            clouds.Step();
        }

        Assert.Empty(clouds.All);
    }

    [Fact]
    public void ThereAreNeverMoreCloudsThanTheRulesAllow()
    {
        StinkClouds clouds = new(TestRules.Usual.Badger.Cloud, TestRules.Times, new FightEvents());

        for (int number = 0; number < 10; number++)
        {
            clouds.Add(new Vector2(number, 0f));
        }

        Assert.Equal(TestRules.Usual.Badger.Cloud.MostAtOnce, clouds.All.Count);
        Assert.Equal(9f, clouds.All[^1].Place.X);
    }

    [Theory]
    [InlineData("\"attacks\": [\"dig\", \"charge\"]", "\"attacks\": [\"dig\"]", "Stage 3 never charges")]
    [InlineData("\"secondsWithoutAiming\": 0.35", "\"secondsWithoutAiming\": 0.8", "Stage 3 warns of a charge")]
    [InlineData("\"secondsStuckInHole\": 2.6", "\"secondsStuckInHole\": 1.2", "Digging would be of no use")]
    [InlineData("\"leastSeconds\": 0.8", "\"leastSeconds\": 5", "'mostSeconds' is below 'leastSeconds'")]
    [InlineData("\"tilesWide\": 2", "\"tilesWide\": 6", "The box is too large")]
    [InlineData("\"mostAtOnce\": 3", "\"mostAtOnce\": 9", "too little safe ground")]
    [InlineData("\"secondsOfBurstWarning\": 0.65", "\"secondsOfBurstWarning\": 0.1", "secondsOfBurstWarning")]
    public void ValuesWithWhichNobodyCouldWinAreAMistake(string right, string wrong, string expected)
    {
        using TemporaryDataFolder folder = new();
        folder.Change("badger.json", right, wrong);

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => GameFiles.Read(folder.Data, stepsPerSecond: 60));

        Assert.Contains("badger.json", mistake.Message, StringComparison.Ordinal);
        Assert.Contains(expected, mistake.Message, StringComparison.Ordinal);
    }

    private static AreaRun StartStuck(RunRules rules)
    {
        AreaRun run = Arena.Start(rules, WithSoftGroundBetween);
        run.Area.Dig(9, 4);
        run.PlayUntil(() => run.Has(FightEventKind.BadgerGotStuck));
        run.PlayUntil(() => run.Hero.Feet.X < 11.7f, new HeroInput(new Vector2(-1f, 0f)));
        return run;
    }

    private static void HitOnce(AreaRun run)
    {
        run.Step(new HeroInput(new Vector2(-1f, 0f), IsSwingPressed: true));
        run.PlayUntil(() => run.Has(FightEventKind.BadgerHit), mostSteps: 30);
    }
}
