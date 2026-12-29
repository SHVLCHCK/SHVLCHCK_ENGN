// 261228_code
// 261228_documentation
namespace Shvlchck.Core.Tests;

public sealed class GamepadVibrationTests
{
    private const float StepSeconds = 1f / 60f;

    private readonly GamepadVibration vibration = new();

    [Theory]
    [InlineData(0.1f, 6)]
    [InlineData(1f, 60)]
    [InlineData(0.001f, 1)]
    public void ARequestLastsItsSecondsAsSteps(float seconds, int expectedSteps)
    {
        vibration.Vibrate(0.5f, 0.25f, seconds);

        List<(float, float)> steps = [];

        while (vibration.IsVibrating)
        {
            steps.Add(vibration.EndStep(StepSeconds));
        }

        Assert.Equal(expectedSteps, steps.Count);
        Assert.All(steps, step => Assert.Equal((0.5f, 0.25f), step));
        Assert.Equal((0f, 0f), vibration.EndStep(StepSeconds));
    }

    [Fact]
    public void SeveralAtOnceTakeTheStrongestOfEachMotorAndNeverMoreThanAll()
    {
        vibration.Vibrate(0.8f, 0.2f, 2f * StepSeconds);
        vibration.Vibrate(0.4f, 0.9f, 3f * StepSeconds);
        vibration.Vibrate(7f, 0f, StepSeconds);

        Assert.Equal((1f, 0.9f), vibration.EndStep(StepSeconds));
        Assert.Equal((0.8f, 0.9f), vibration.EndStep(StepSeconds));
        Assert.Equal((0.4f, 0.9f), vibration.EndStep(StepSeconds));
        Assert.False(vibration.IsVibrating);
    }

    /// <summary>A game may ask in every step, and the list must not grow with it.</summary>
    [Fact]
    public void AskingInEveryStepMakesNoGarbage()
    {
        float Play()
        {
            float total = 0f;

            for (int step = 0; step < 300; step++)
            {
                vibration.Vibrate(0.5f, 0.5f, 0.2f);
                vibration.Vibrate(1f, 0f, 0.05f);
                total += vibration.EndStep(StepSeconds).Slow;
            }

            return total;
        }

        Play();
        long before = GC.GetAllocatedBytesForCurrentThread();
        Play();

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    public void StopEndsEverything()
    {
        vibration.Vibrate(1f, 1f, 5f);
        vibration.Stop();

        Assert.False(vibration.IsVibrating);
        Assert.Equal((0f, 0f), vibration.EndStep(StepSeconds));
    }

    [Fact]
    public void ThePlayerCanSoftenItAndSwitchItOff()
    {
        vibration.Vibrate(0.8f, 0.4f, 1f);
        vibration.PlayerStrength = 0.5f;
        Assert.Equal((0.4f, 0.2f), vibration.EndStep(StepSeconds));

        vibration.PlayerStrength = 0f;
        Assert.Equal((0f, 0f), vibration.EndStep(StepSeconds));
    }

    [Theory]
    [InlineData(-0.1f, 0f, 1f)]
    [InlineData(0f, float.NaN, 1f)]
    [InlineData(1f, 1f, -1f)]
    public void ValuesThatMakeNoSenseAreRefused(float slow, float quick, float seconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => vibration.Vibrate(slow, quick, seconds));
    }

    [Theory]
    [InlineData(1.5f)]
    [InlineData(-0.5f)]
    [InlineData(float.NaN)]
    public void ThePlayersStrengthIsFromNoneToAll(float strength)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => vibration.PlayerStrength = strength);
    }

    [Theory]
    [InlineData(0f, 0f, 1f)]
    [InlineData(1f, 1f, 0f)]
    public void ARequestForNothingIsNoRequest(float slow, float quick, float seconds)
    {
        vibration.Vibrate(slow, quick, seconds);

        Assert.False(vibration.IsVibrating);
    }
}
