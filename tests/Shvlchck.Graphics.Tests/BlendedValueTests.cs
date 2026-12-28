// 261228_code
// 261228_documentation
namespace Shvlchck.Graphics.Tests;

/// <summary>Tests the number that remembers where it was one step before, so that a picture between two steps can be drawn.</summary>
public sealed class BlendedValueTests
{
    [Fact]
    public void ItGoesToItsGoalAndGivesThePlaceBetweenTwoSteps()
    {
        BlendedValue value = new(secondsBehind: 0.1f, stepsPerSecond: 60);

        value.StepTo(10f);
        float first = value.Value;
        value.StepTo(10f);

        Assert.InRange(first, 0.01f, 9f);
        Assert.InRange(value.Value, first, 10f);
        Assert.Equal(first, value.Get(blend: 0f));
        Assert.Equal((first + value.Value) / 2f, value.Get(blend: 0.5f), tolerance: 0.0001f);
        Assert.Equal(value.Value, value.Get(blend: 1f));
    }

    /// <summary>After a jump, nothing should be drawn on the way there.</summary>
    [Fact]
    public void AJumpIsNowhereInBetween()
    {
        BlendedValue value = new(secondsBehind: 0.1f, stepsPerSecond: 60);
        value.StepTo(3f);

        value.JumpTo(10f);
        Assert.Equal((10f, 10f, 0f), (value.Get(blend: 0f), value.Value, value.Speed));

        value.MoveTo(-5f, isAtOnce: true);
        Assert.Equal(-5f, value.Get(blend: 0f));
        value.MoveTo(5f, isAtOnce: false);
        Assert.InRange(value.Value, -5f, 4f);
        Assert.Equal(-5f, value.Get(blend: 0f));
    }
}
