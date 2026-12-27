// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Cars;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks;
using Shvlchck.Games.Roadworks.Area;
using Shvlchck.Games.Roadworks.Effects;
using Shvlchck.Games.Roadworks.Files;

namespace Shvlchck.Roadworks.Tests.Effects;

/// <summary>What moves only for the eye.</summary>
public sealed class DriveEffectsTests
{
    private const float StepSeconds = 1f / 60f;

    private static readonly DustLook Look = TestFiles.Game.Look.Dust;

    private readonly Drive drive = CreateDrive();
    private readonly DriveEffects effects;

    public DriveEffectsTests()
    {
        effects = new DriveEffects(drive, TestFiles.Game);
    }

    [Fact]
    public void ACarThatStandsRaisesNoDust()
    {
        Run(120, default);

        Assert.Equal(0, effects.Dust.Puffs.Count);
    }

    /// <summary>The test area has no surface with dust, so only sliding wheels make smoke there.</summary>
    [Fact]
    public void SlidingWheelsMakeSmokeThatGoesAway()
    {
        Run(240, new CarControls(1f, 0f, 0f));
        Run(60, new CarControls(1f, 1f, 1f));
        Assert.InRange(effects.Dust.Puffs.Count, 1, Look.Most);
        Assert.All(effects.Dust.Puffs.Particles.ToArray(), puff => Assert.InRange(puff.Age, 0f, Look.Seconds));
        Color color = effects.Dust.Puffs.Particles[0].Color;
        Assert.Equal((Look.Smoke.Red, Look.Smoke.Green, Look.Smoke.Blue), (color.Red, color.Green, color.Blue));

        for (float seconds = 0f; seconds < Look.Seconds + 0.1f; seconds += StepSeconds)
        {
            effects.Dust.Puffs.Step(StepSeconds);
        }

        Assert.Equal(0, effects.Dust.Puffs.Count);
    }

    [Fact]
    public void ThereAreNeverMorePuffsThanTheFileAllows()
    {
        DustCloud dust = new(Look with { Most = 5, PerSecond = 1000f }, TestFiles.Game.Roads);
        Run(240, new CarControls(1f, 0f, 0f));

        for (int step = 0; step < 60; step++)
        {
            drive.Step(new CarControls(1f, 1f, 1f), StepSeconds);
            dust.Raise(drive.Car, StepSeconds);
        }

        Assert.Equal(5, dust.Puffs.Count);
    }

    [Fact]
    public void TheEffectsMakeNoGarbage()
    {
        CarControls controls = new(1f, 0f, 0.3f);
        Run(600, controls);
        drive.StartAgain();
        long before = GC.GetAllocatedBytesForCurrentThread();

        Run(600, controls);

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    public void TheEffectsDoNotChangeTheDrive()
    {
        Drive other = CreateDrive();
        CarControls controls = new(1f, 0f, 0.3f);
        Run(600, controls);

        for (int step = 0; step < 600; step++)
        {
            other.Step(controls, StepSeconds);
        }

        Assert.Equal(other.Car.Body.Position, drive.Car.Body.Position);
    }

    /// <summary>In a corner to the right, the driver leans to the right and the ponytail stays behind on the left.</summary>
    [Theory]
    [InlineData(1f)]
    [InlineData(-1f)]
    public void ADriverLeansIntoTheCorner(float toRight)
    {
        Run(150, new CarControls(1f, 0f, 0f));
        DriverPose straight = effects.GetDriver(0).GetPose(1f);
        Run(60, new CarControls(0.5f, 0f, 0.5f * toRight));
        DriverPose corner = effects.GetDriver(0).GetPose(1f);

        Assert.Equal(0f, straight.Lean, 0.02f);
        Assert.True(corner.Lean * toRight < -0.05f, $"The lean is {corner.Lean}.");
        Assert.True(corner.TailAside * toRight > 0.05f, $"The ponytail is at {corner.TailAside}.");
        Assert.True(corner.Steering * toRight > 0f);
        Assert.InRange(MathF.Abs(corner.Lean), 0f, float.DegreesToRadians(TestFiles.Game.Buggy.Moves.LeanDegrees) + 0.001f);
    }

    [Fact]
    public void ThePonytailHangsDownAndFliesInTheWind()
    {
        Run(60, default);
        float standing = effects.GetDriver(0).GetPose(1f).TailUp;
        Run(400, new CarControls(1f, 0f, 0f));

        Assert.True(standing < -1f);
        Assert.True(effects.GetDriver(0).GetPose(1f).TailUp > standing + 0.4f);
    }

    private static Drive CreateDrive()
    {
        return new Drive(TestFiles.Game.Car, TestFiles.Game.World, TestFiles.Game.Rules, new TestArea(TestFiles.Game.Area));
    }

    private void Run(int steps, CarControls controls)
    {
        for (int step = 0; step < steps; step++)
        {
            drive.Step(controls, StepSeconds);
            effects.Step(StepSeconds);
        }
    }
}
