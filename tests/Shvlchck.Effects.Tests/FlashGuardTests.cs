// 261228_code
// 261228_documentation
namespace Shvlchck.Effects.Tests;

/// <summary>Nothing flashes more than three times in one second, whatever a game starts.</summary>
public sealed class FlashGuardTests
{
    private const float StepSeconds = 1f / 60f;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void NoSecondHasMoreThanThreeFlashes(int seed)
    {
        Random random = new(seed);
        FlashGuard guard = new();
        List<float> flashes = [];

        for (int step = 0; step < 3000; step++)
        {
            guard.Step(StepSeconds);

            if (random.NextSingle() > 0.2f)
            {
                continue;
            }

            // An effect can flash once or twice, now and later.
            float later = random.NextSingle() * 1.5f;
            float[] moments = random.Next(2) == 0 ? [later] : [0f, later];

            if (guard.TryBegin(moments))
            {
                flashes.AddRange(moments.Select(moment => (step * StepSeconds) + moment));
            }
        }

        float[] seen = MergeSameMoments(flashes);
        Assert.True(seen.Length > 60, $"Only {seen.Length} flashes were allowed.");
        Assert.All(seen, first => Assert.InRange(seen.Count(moment => moment >= first && moment < first + 1f), 1, 3));
    }

    [Fact]
    public void WhatFlashesAtTheSameMomentIsOneFlash()
    {
        FlashGuard guard = new();

        Assert.All(Enumerable.Range(0, 20), _ => Assert.True(guard.TryBegin([0f])));
        Assert.True(guard.TryBegin([0.3f]));
        Assert.True(guard.TryBegin([0.6f]));
        Assert.False(guard.TryBegin([0.8f]));
        Assert.True(guard.TryBegin([1.2f]));
    }

    [Fact]
    public void FlashesThatWillNotComeAreForgotten()
    {
        FlashGuard guard = new();
        guard.TryBegin([0.2f, 0.4f, 0.6f]);
        Assert.False(guard.TryBegin([0.8f]));

        guard.ForgetComing();

        Assert.True(guard.TryBegin([0.8f]));
    }

    /// <summary>Flashes that look like one count from the first of them.</summary>
    private static float[] MergeSameMoments(List<float> flashes)
    {
        List<float> merged = [];

        foreach (float moment in flashes.Order())
        {
            if (merged.Count == 0 || moment - merged[^1] > EffectTimes.SameMoment * 2f)
            {
                merged.Add(moment);
            }
        }

        return [.. merged];
    }
}
