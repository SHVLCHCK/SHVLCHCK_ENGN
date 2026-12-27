// 261226_code
// 261226_documentation
using Shvlchck.DeepSett.Tests.Fighting;
using Shvlchck.Games.DeepSett.Fighting;
using Shvlchck.Games.DeepSett.Playback;

namespace Shvlchck.DeepSett.Tests.Playback;

/// <summary>What the music should fit to.</summary>
public sealed class MoodChooserTests
{
    private const int StepsBeforeCalm = 30;

    /// <summary>The badger notices her at once, and nothing stands still when a blow lands.</summary>
    private static readonly RunRules QuickBadger = TestRules.WithoutImpact
        .ChangeBadger(badger => badger with { NoticesWithinTiles = 30f });

    private readonly MoodChooser moods = new((float)StepsBeforeCalm / Arena.StepsPerSecond, Arena.StepsPerSecond);

    [Fact]
    public void WithoutEnemiesItIsCalm()
    {
        AreaRun run = Arena.Start(TestRules.WithoutImpact, "..S..");

        run.Play(10, afterStep: () => moods.Step(run));

        Assert.Equal(MusicMood.Calm, moods.Mood);
    }

    [Fact]
    public void AFightBeginsAtOnceAndEndsAWhileAfterTheLastEnemy()
    {
        AreaRun run = Arena.Start(TestRules.WithoutImpact, ".......", ".S...r.", ".......");
        run.PlayUntil(() => run.Enemies.IsAnyoneAfterHero);
        moods.Step(run);
        Assert.Equal(MusicMood.Fight, moods.Mood);

        AreaRun afterFight = Arena.Start(TestRules.WithoutImpact, "..S..");

        for (int step = 0; step < StepsBeforeCalm; step++)
        {
            moods.Step(afterFight);
            Assert.Equal(MusicMood.Fight, moods.Mood);
        }

        moods.Step(afterFight);
        Assert.Equal(MusicMood.Calm, moods.Mood);
    }

    /// <summary>An enemy that comes back during the wait begins the wait anew.</summary>
    [Fact]
    public void AShortBreakInAFightIsNotCalm()
    {
        AreaRun fight = Arena.Start(TestRules.WithoutImpact, ".......", ".S...r.", ".......");
        fight.PlayUntil(() => fight.Enemies.IsAnyoneAfterHero);
        AreaRun calm = Arena.Start(TestRules.WithoutImpact, "..S..");
        moods.Step(fight);

        for (int step = 0; step < 5 * StepsBeforeCalm; step++)
        {
            moods.Step(step % StepsBeforeCalm == 0 ? fight : calm);
            Assert.Equal(MusicMood.Fight, moods.Mood);
        }
    }

    [Fact]
    public void TheBadgerHasItsOwnMoodOnlyWhileItFights()
    {
        AreaRun run = Arena.Start(
            QuickBadger,
            "....................",
            "....................",
            "....................",
            "....D...,,,,....S...",
            "....................",
            "....................",
            "....................",
            "....................");
        moods.Step(run);
        Assert.Equal(MusicMood.Calm, moods.Mood);

        run.PlayUntil(() => run.Badger!.IsFighting);
        moods.Step(run);

        Assert.Equal(MusicMood.Badger, moods.Mood);
    }

    [Fact]
    public void SomebodyWhoBeginsAgainIsCalmAtOnce()
    {
        AreaRun run = Arena.Start(TestRules.WithoutImpact, ".......", ".S...r.", ".......");
        run.PlayUntil(() => run.Enemies.IsAnyoneAfterHero);
        moods.Step(run);

        moods.Reset();
        moods.Step(Arena.Start(TestRules.WithoutImpact, "..S.."));

        Assert.Equal(MusicMood.Calm, moods.Mood);
    }
}
