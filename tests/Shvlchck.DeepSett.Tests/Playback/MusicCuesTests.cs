// 261230_code
// 261230_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.DeepSett.Tests.Fighting;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Fighting;
using Shvlchck.Games.DeepSett.Playback;
using Shvlchck.Music;

namespace Shvlchck.DeepSett.Tests.Playback;

/// <summary>What the music should fit to.</summary>
public sealed class MusicCuesTests : IDisposable
{
    /// <summary>The badger notices her at once, and nothing stands still when a blow lands.</summary>
    private static readonly RunRules QuickBadger = TestRules.WithoutImpact
        .ChangeBadger(badger => badger with { NoticesWithinTiles = 30f });

    private readonly GameData data = GameData.Open(typeof(DeepSettGame).Assembly);
    private readonly GameMusic music;

    public MusicCuesTests()
    {
        music = MusicCues.Load(data, ["village", "forest", "burrow"], new SoundMixer(), Arena.StepsPerSecond);
    }

    public void Dispose()
    {
        data.Dispose();
    }

    [Fact]
    public void WithoutEnemiesItIsCalm()
    {
        AreaRun run = Arena.Start(TestRules.WithoutImpact, "..S..");

        run.Play(10, afterStep: () => Step(run));

        Assert.Equal("calm", music.Mood);
    }

    [Fact]
    public void AFightBeginsAtOnceAndEndsAWhileAfterTheLastEnemy()
    {
        AreaRun run = Arena.Start(TestRules.WithoutImpact, ".......", ".S...r.", ".......");
        run.PlayUntil(() => run.Enemies.IsAnyoneAfterHero);
        Assert.Equal(MusicCues.Fight, Step(run));

        AreaRun afterFight = Arena.Start(TestRules.WithoutImpact, "..S..");

        for (int step = 0; step < 3 * Arena.StepsPerSecond; step++)
        {
            Assert.Equal(MusicCues.Fight, Step(afterFight));
        }

        Assert.Equal("calm", Step(afterFight));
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
        Assert.Equal("calm", Step(run));

        run.PlayUntil(() => run.Badger!.IsFighting);

        Assert.Equal(MusicCues.Badger, Step(run));
    }

    private string Step(AreaRun run)
    {
        MusicCues.SetMoods(music, run);
        music.Step("forest");
        return music.Mood;
    }
}
