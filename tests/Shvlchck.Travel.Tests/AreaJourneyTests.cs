// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Travel.Tests;

public sealed class AreaJourneyTests
{
    private static readonly AreaExit Exit = new() { LeadsTo = "areas/second.json", Place = "arrival" };

    [Fact]
    public void TheAreaChangesOnceAndOnlyWhileThePictureIsCovered()
    {
        List<(float Cover, bool IsTimeToChangeArea)> steps = Play(toCover: 0.1f, covered: 0.05f, toUncover: 0.1f);

        // 6 steps to cover, 3 covered, 6 to uncover, and one in which it is over.
        Assert.Equal(16, steps.Count);
        int change = steps.FindIndex(step => step.IsTimeToChangeArea);
        Assert.Equal((1f, 1f, 1f), (steps[change - 1].Cover, steps[change].Cover, steps[change + 1].Cover));
        Assert.Single(steps, step => step.IsTimeToChangeArea);
        Assert.Equal(steps.Take(change).Select(step => step.Cover), steps.Take(change).Select(step => step.Cover).Order());
        Assert.Equal(steps.Skip(change).Select(step => step.Cover), steps.Skip(change).Select(step => step.Cover).OrderDescending());
        Assert.Equal(0f, steps[^1].Cover);
    }

    [Fact]
    public void WithoutAnyTimeTheAreaStillChangesOnce()
    {
        List<(float Cover, bool IsTimeToChangeArea)> steps = Play(toCover: 0f, covered: 0f, toUncover: 0f);

        Assert.Equal([(1f, true), (0f, false)], steps);
    }

    private static List<(float Cover, bool IsTimeToChangeArea)> Play(float toCover, float covered, float toUncover)
    {
        FadeSettings fade = new() { Color = Color.Black, SecondsToCover = toCover, SecondsCovered = covered, SecondsToUncover = toUncover };
        AreaJourney journey = new(Exit, fade, stepsPerSecond: 60);
        List<(float Cover, bool IsTimeToChangeArea)> steps = [];

        while (!journey.IsOver)
        {
            journey.Step();
            steps.Add((journey.Cover, journey.IsTimeToChangeArea));
        }

        return steps;
    }
}
