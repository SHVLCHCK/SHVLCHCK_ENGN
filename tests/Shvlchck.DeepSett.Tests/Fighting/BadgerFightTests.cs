// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Drawing;
using Shvlchck.Games.DeepSett.Fighting;
using Shvlchck.Games.DeepSett.Files;

namespace Shvlchck.DeepSett.Tests.Fighting;

/// <summary>Plays the whole fight against the giant honey badger with the values and the den of the real game.</summary>
public sealed class BadgerFightTests
{
    private const int MostStepsOfFight = 8 * 60 * Arena.StepsPerSecond;

    /// <summary>What only the badger can do.</summary>
    internal static readonly FightEventKind[] KindsOfBadger =
    [
        FightEventKind.BadgerNoticed, FightEventKind.BadgerWarned, FightEventKind.BadgerCharged, FightEventKind.BadgerDugIn,
        FightEventKind.BadgerBurstUp, FightEventKind.BadgerGotStuck, FightEventKind.BlowBouncedOff, FightEventKind.BadgerHit,
        FightEventKind.BadgerStageBegan, FightEventKind.BadgerDefeated, FightEventKind.BadgerDrivenOff, FightEventKind.CloudLeft,
    ];

    private static readonly (RunRules Rules, Area Area) Real = ReadRealGame();

    /// <summary>Whoever digs and steps aside wins with the hits that she has at first, at several beginnings.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(40)]
    [InlineData(95)]
    [InlineData(170)]
    [InlineData(260)]
    public void APlayerWhoDigsWins(int stepsOfWalkingAround)
    {
        AreaRun run = Start();
        WalkAround(run, new Random(stepsOfWalkingAround), stepsOfWalkingAround);
        BadgerPlayer player = new(run);
        FightLog log = Play(run, player.Choose, MostStepsOfFight);

        Assert.True(run.Badger!.IsDrivenOff, log.ToString());
        Assert.True(run.BeatenCount == 0, log.ToString());
        Assert.Equal(2, log.Count(FightEventKind.BadgerStageBegan));
        Assert.Equal(Real.Rules.Badger.Stages.Sum(stage => stage.Hits), log.Count(FightEventKind.BadgerHit));
        Assert.True(log.Count(FightEventKind.CloudLeft) > 0, log.ToString());

        // It must be neither over at once nor a chore.
        Assert.InRange(log.Steps / Arena.StepsPerSecond, 45, 240);
    }

    /// <summary>Digging makes it easier, but a player who never thinks of it must not be stuck for good.</summary>
    [Fact]
    public void APlayerWhoNeverDigsNeedsMuchLongerButWinsToo()
    {
        AreaRun digging = Start();
        AreaRun luring = Start();
        FightLog withHoles = Play(digging, new BadgerPlayer(digging).Choose, MostStepsOfFight);
        FightLog withoutHoles = Play(luring, new BadgerPlayer(luring, BadgerPlan.OnlyLures).Choose, MostStepsOfFight);

        Assert.True(digging.Badger!.IsDrivenOff, withHoles.ToString());
        Assert.True(luring.Badger!.IsDrivenOff, withoutHoles.ToString());
        Assert.True(withoutHoles.Steps > withHoles.Steps * 2, $"{withHoles}\n{withoutHoles}");
    }

    [Fact]
    public void SomebodyWhoDoesNothingLosesAndTheFightBeginsAnew()
    {
        AreaRun run = Start();
        run.PlayUntil(() => run.Has(FightEventKind.BadgerNoticed), new HeroInput(new Vector2(0f, 1f)));

        // Away from the way in, where the badger cannot follow her.
        run.PlayUntil(() => run.Hero.Feet.X > 18f, new HeroInput(new Vector2(1f, 0f)));
        run.PlayUntil(() => run.HasStartedAgain, mostSteps: MostStepsOfFight);

        Badger badger = run.Badger!;
        Assert.Equal((BadgerState.Waiting, 0, Real.Rules.Badger.Stages[0].Hits), (badger.State, badger.StageIndex, badger.HitsLeft));
        Assert.Equal(Real.Rules.Fight.MostHits, run.Hero.HitsLeft);
        Assert.Empty(run.Clouds.All);
    }

    /// <summary>
    /// The fight can never reach a state that cannot be won. However somebody played before, with keys pressed at random and with holes dug
    /// anywhere, all soft ground is still there, the badger still charges, and a player who knows how still drives it off.
    /// </summary>
    [Fact]
    public void AfterAnythingThatHappenedTheFightCanStillBeWon()
    {
        int soft = CountSoftTiles(Start().Area);

        Parallel.For(0, 40, seed =>
        {
            Random random = new(seed);

            // Many hits, so that the random part does not simply end in a new start. The badger is the one of the game.
            AreaRun run = Start(Real.Rules.ChangeFight(fight => fight with { MostHits = 1000 }));
            bool knowsHow = seed % 2 == 0;
            BadgerPlayer partner = new(run);
            Play(run, () => knowsHow && random.Next(3) == 0 ? partner.Choose() : ChooseInput(random), 60 * random.Next(5, 90));

            if (run.Badger!.IsDrivenOff)
            {
                return;
            }

            Assert.Equal(soft, CountSoftTiles(run.Area));
            FightLog log = Play(run, new BadgerPlayer(run).Choose, MostStepsOfFight);
            Assert.True(run.Badger!.IsDrivenOff, $"Seed {seed}: {log}");
        });
    }

    /// <summary>Whatever she does, a charge comes again before long, so there is always another chance to hurt it.</summary>
    [Fact]
    public void AChargeComesAgainAndAgain()
    {
        const int MostStepsBetweenCharges = 20 * Arena.StepsPerSecond;

        Parallel.For(0, 20, seed =>
        {
            Random random = new(seed);
            AreaRun run = Start(Real.Rules.ChangeFight(fight => fight with { MostHits = 1000 }));
            run.PlayUntil(() => run.Has(FightEventKind.BadgerNoticed), new HeroInput(new Vector2(0f, 1f)));
            int stepsSinceCharge = 0;

            for (int step = 0; step < 90 * Arena.StepsPerSecond && run.Badger!.IsFighting; step++)
            {
                run.Step(ChooseInput(random));
                stepsSinceCharge = run.Has(FightEventKind.BadgerCharged) ? 0 : stepsSinceCharge + 1;
                Assert.True(stepsSinceCharge < MostStepsBetweenCharges, $"Seed {seed}: no charge for 20 seconds.");
            }
        });
    }

    /// <summary>It never leaves its den, no state lasts forever, and nothing hurts her without a warning or a cloud that has grown.</summary>
    [Fact]
    public void WhateverHappensTheRulesHold()
    {
        Dictionary<FightEventKind, int> happened = [];

        for (int seed = 0; seed < 20; seed++)
        {
            Random random = new(seed);
            AreaRun run = Start(Real.Rules.ChangeFight(fight => fight with { MostHits = 30 }));
            BadgerPlayer player = new(run);
            int stepsSinceWarning = 0;

            for (int step = 0; step < 90 * Arena.StepsPerSecond && !run.Badger!.IsDrivenOff; step++)
            {
                bool isAttacking = run.Badger.State is BadgerState.Charging or BadgerState.Bursting;
                run.Step(random.Next(2) == 0 || step / 120 % 2 == 0 ? player.Choose() : ChooseInput(random));

                if (run.HasStartedAgain)
                {
                    player = new BadgerPlayer(run);
                }

                Badger badger = run.Badger!;
                GroundBox box = badger.Box;
                BadgerDen den = badger.Den;
                Assert.True(
                    box.LowerLeft.X >= den.Column - 0.001f && box.UpperRight.X <= den.Column + den.Columns + 0.001f
                    && box.LowerLeft.Y >= den.Row - 0.001f && box.UpperRight.Y <= den.Row + den.Rows + 0.001f,
                    $"The badger left its den at {badger.Feet}.");
                stepsSinceWarning = run.Has(FightEventKind.BadgerWarned) ? 0 : stepsSinceWarning + (run.StoodStill ? 0 : 1);

                if (run.Has(FightEventKind.BadgerCharged) || run.Has(FightEventKind.BadgerBurstUp))
                {
                    BadgerStage stage = Real.Rules.Badger.Stages[badger.StageIndex];
                    float shortest = run.Has(FightEventKind.BadgerCharged) ? stage.SecondsOfChargeWarning : stage.SecondsOfBurstWarning;

                    // The last blow of a stage lands before the badger lives for that step, which takes one step from the warning.
                    Assert.True(stepsSinceWarning >= TestRules.Times.Count(shortest) - 1, $"It warned only for {stepsSinceWarning} steps.");
                }

                if (run.Has(FightEventKind.HeroHurt))
                {
                    bool isInCloud = run.Clouds.All.Any(cloud => run.Clouds.GetGrowth(cloud) >= 1f);
                    Assert.True(isAttacking || badger.State is BadgerState.Charging or BadgerState.Bursting || isInCloud, "Something else hurt her.");
                }

                foreach (FightEvent fightEvent in run.Events.Current)
                {
                    happened[fightEvent.Kind] = happened.GetValueOrDefault(fightEvent.Kind) + 1;
                }
            }
        }

        // Otherwise the fights would not have tried everything out.
        Assert.All(KindsOfBadger, kind => Assert.True(happened.GetValueOrDefault(kind) > 0, $"{kind} never happened."));
    }

    /// <summary>
    /// Every warning must leave a person time. This takes the values of the real game: someone reacts, and then walks or rolls out of the
    /// way of the box or of the burst.
    /// </summary>
    [Fact]
    public void EveryWarningIsLongEnoughToGetOutOfTheWay()
    {
        BadgerRules rules = Real.Rules.Badger;
        const float SecondsToReact = (float)BadgerPlayer.StepsToReact / Arena.StepsPerSecond;
        float walk = Real.Rules.Walk.TilesPerSecond;
        float secondsToRun = Real.Rules.Walk.SecondsToFullSpeed;
        float widthToLeave = (MathF.Sqrt((rules.Box.TilesWide * rules.Box.TilesWide) + (rules.Box.TilesHigh * rules.Box.TilesHigh)) / 2f)
            + (Real.Rules.Walk.Box.TilesWide / 2f) + rules.Charge.TilesOfReach;

        Assert.All(rules.Stages, stage =>
        {
            float secondsOfCharge = (rules.WaitsAtTiles - 1.5f - (rules.Box.TilesWide / 2f)) / stage.TilesPerSecondOfCharge;
            float timeToStepAside = rules.Charge.SecondsWithoutAiming + secondsOfCharge - SecondsToReact - secondsToRun;
            Assert.True(timeToStepAside > 0f, "There is no time to step aside.");
            Assert.True(
                (timeToStepAside * walk) + (Real.Rules.Fight.Roll.Tiles - (Real.Rules.Fight.Roll.Seconds * walk)) > widthToLeave,
                $"A charge leaves only {timeToStepAside:0.00} seconds.");

            float timeToLeaveBurst = stage.SecondsOfBurstWarning - SecondsToReact - secondsToRun;
            Assert.True(timeToLeaveBurst * walk > rules.Burst.Tiles - rules.Tunnel.StopsWithinTiles, $"A burst leaves only {timeToLeaveBurst:0.00} seconds.");
            Assert.True(stage.TilesPerSecondOfTunnel < walk, "The mound is faster than she is.");
        });

        // She may have begun a swing in the moment before it breaks free, and stands as near as the shovel reaches.
        SwingRules swing = Real.Rules.Fight.Swing;
        float timeToLeaveHole = rules.Stuck.SecondsToBreakFree - SecondsToReact - secondsToRun
            - swing.SecondsBeforeHit - swing.SecondsOfHit - swing.SecondsAfterHit;
        Assert.True(timeToLeaveHole * walk > rules.Burst.Tiles / 2f, $"Breaking free leaves only {timeToLeaveHole:0.00} seconds.");
    }

    /// <summary>Each stage is a little faster than the one before, and none is much faster.</summary>
    [Fact]
    public void EachStageIsALittleFaster()
    {
        IReadOnlyList<BadgerStage> stages = Real.Rules.Badger.Stages;
        Assert.Equal(3, stages.Count);

        foreach ((BadgerStage before, BadgerStage after) in stages.Zip(stages.Skip(1)))
        {
            Assert.InRange(after.TilesPerSecondOfCharge / before.TilesPerSecondOfCharge, 1.01f, 1.25f);
            Assert.InRange(after.TilesPerSecondOfTunnel / before.TilesPerSecondOfTunnel, 1.01f, 1.25f);
            Assert.InRange(after.SecondsOfChargeWarning / before.SecondsOfChargeWarning, 0.75f, 0.99f);
            Assert.InRange(after.SecondsOfBurstWarning / before.SecondsOfBurstWarning, 0.75f, 0.99f);
            Assert.InRange(after.SecondsBetweenAttacks / before.SecondsBetweenAttacks, 0.75f, 0.99f);
        }

        Assert.Equal([false, false, true], stages.Select(stage => stage.LeavesClouds));
    }

    /// <summary>Garbage in every step would make the game stutter when it is collected.</summary>
    [Fact]
    public void TheFightMakesNoGarbage()
    {
        AreaRun run = Start(Real.Rules.ChangeFight(fight => fight with { MostHits = 1000 }));
        BadgerPlayer player = new(run);
        HashSet<FightEventKind> happened = [];
        long garbage = 0;

        // The first minute grows the lists to their size.
        for (int step = 0; step < MostStepsOfFight && !run.Badger!.IsDrivenOff; step++)
        {
            HeroInput next = player.Choose();
            long before = GC.GetAllocatedBytesForCurrentThread();
            run.Step(next);
            garbage += step > 20 * Arena.StepsPerSecond ? GC.GetAllocatedBytesForCurrentThread() - before : 0;
            happened.UnionWith(run.Events.Current.Select(fightEvent => fightEvent.Kind));
        }

        Assert.Equal(0, garbage);
        Assert.Contains(FightEventKind.BadgerDrivenOff, happened);
    }

    [Fact]
    public void TheSameInputGivesTheSameFight()
    {
        Assert.Equal(Record(), Record());

        static List<Vector2> Record()
        {
            AreaRun run = Start();
            List<Vector2> places = [];
            Random random = new(3);
            run.Play(1, new HeroInput(new Vector2(0f, 1f)));

            for (int step = 0; step < 3600; step++)
            {
                run.Step(ChooseInput(random));
                places.Add(run.Badger!.Feet);
            }

            return places;
        }
    }

    private static AreaRun Start(RunRules? rules = null)
    {
        return Arena.Start(rules ?? Real.Rules, Real.Area);
    }

    private static FightLog Play(AreaRun run, Func<HeroInput> choose, int mostSteps)
    {
        FightLog log = new();

        while (log.Steps < mostSteps && !run.Badger!.IsDrivenOff && run.BeatenCount == 0)
        {
            run.Step(choose());
            log.Add(run);
        }

        return log;
    }

    private static void WalkAround(AreaRun run, Random random, int steps)
    {
        run.Play(1);

        for (int step = 0; step < steps; step++)
        {
            run.Step(ChooseInput(random) with { IsUsePressed = false });
        }
    }

    private static HeroInput ChooseInput(Random random)
    {
        (float sin, float cos) = MathF.SinCos(random.Next(8) * MathF.PI / 4f);
        return new HeroInput(
            new Vector2(cos, sin), IsSwingPressed: random.Next(20) == 0, IsRollPressed: random.Next(60) == 0, IsUsePressed: random.Next(30) == 0);
    }

    private static int CountSoftTiles(Area area)
    {
        return Enumerable.Range(0, area.Map.Columns)
            .Sum(column => Enumerable.Range(0, area.Map.Rows).Count(row => area.IsSoftGround(column, row)));
    }

    private static (RunRules Rules, Area Area) ReadRealGame()
    {
        using GameData data = GameData.Open(typeof(DeepSettGame).Assembly);
        GameFiles files = GameFiles.Read(data, Arena.StepsPerSecond);
        LookFile look = data.Read(LookFile.FileName, LookFile.Format);
        return (files.Rules, Area.Load(data, files.BadgerAreaFileName!, AreaPictures.Read(data, look)));
    }

    /// <summary>What happened in a fight, for the message of a test that fails.</summary>
    private sealed class FightLog
    {
        private readonly Dictionary<FightEventKind, int> counts = [];
        private string end = "";

        public int Steps { get; private set; }

        public int Count(FightEventKind kind)
        {
            return counts.GetValueOrDefault(kind);
        }

        public void Add(AreaRun run)
        {
            Steps++;
            end = $"stage {run.Badger!.StageIndex + 1}, {run.Badger.HitsLeft} blows left, she has {run.Hero.HitsLeft} hits";

            foreach (FightEvent fightEvent in run.Events.Current)
            {
                counts[fightEvent.Kind] = counts.GetValueOrDefault(fightEvent.Kind) + 1;
            }
        }

        public override string ToString()
        {
            return $"After {(float)Steps / Arena.StepsPerSecond:0} seconds: {end}. {string.Join(", ", counts.Select(count => $"{count.Value} {count.Key}"))}";
        }
    }
}
