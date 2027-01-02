// 270101_code
// 270101_documentation
using System.Diagnostics;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.TheCrowd;

namespace Shvlchck.Spaces.Tests.TheCrowd;

/// <summary>Very many red blocks at once, and how long they take.</summary>
public sealed class CrowdTests : IDisposable
{
    private readonly HeadlessGame<SpacesGame> game = SpaceGames.Start("the-crowd");

    private CrowdSpace Space => game.Get<CrowdSpace>();

    public void Dispose()
    {
        game.Dispose();
    }

    [Fact]
    public void AKeyChangesHowManyThereAre()
    {
        int first = Space.WantedCount;
        Assert.Equal(first, Space.Count);
        game.Play("press change\nwait 1 step");
        Assert.True(Space.WantedCount > first);
        Assert.Equal(Space.WantedCount, Space.Count);
        game.Play("press change\npress change\nwait 1 step");
        Assert.Equal(first, Space.WantedCount);
    }

    [Fact]
    public void BeatenBlocksAreReplaced()
    {
        game.PlayUntil("hold lightning for 1 step\nwait 10 steps", () => Space.BeatenCount > 0);
        game.PlayUntil("wait 5 steps", () => Space.Count == Space.WantedCount);
        Assert.Contains($"{Space.WantedCount}", Space.TopText);
    }

    [Fact]
    public void TheTimesAreShownAfterASecond()
    {
        Assert.Contains("One step takes - ms", Space.HelpText);
        game.Play("wait 70 steps");
        Assert.NotNull(Space.RulesClock.Milliseconds);
        Assert.DoesNotContain("One step takes - ms", Space.HelpText);
    }

    /// <summary>
    /// A step has 16.7 ms. The largest crowd takes about 2 to 4 in a debug build, so only something that makes it many times slower
    /// fails here. The best of several tries counts, because a busy computer can only make a try slower.
    /// </summary>
    [Fact]
    public void TheLargestCrowdIsNotManyTimesSlower()
    {
        const int Steps = 30;
        const double MostMilliseconds = 40;
        game.Play("press change\npress change\nwait 30 steps");
        double best = double.MaxValue;

        for (int attempt = 0; attempt < 8; attempt++)
        {
            long started = Stopwatch.GetTimestamp();
            game.Play($"wait {Steps} steps");
            best = Math.Min(best, Stopwatch.GetElapsedTime(started).TotalMilliseconds / Steps);
        }

        TestContext.Current.TestOutputHelper?.WriteLine($"{Space.Count} blocks: {best:0.00} ms for a step.");
        Assert.True(best < MostMilliseconds, $"One step with {Space.Count} blocks takes {best:0.0} ms.");
    }
}
