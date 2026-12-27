// 261227_code
// 261227_documentation
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Playback;
using Shvlchck.Roadworks.Tests.Driving;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Roadworks.Tests.Playback;

/// <summary>How the engine sounds follow the car, and whether their files can be played so high.</summary>
public sealed class EngineTests
{
    private const int SamplesPerSecond = 48_000;

    private static readonly SoundsFile Sounds = TestFiles.Game.Sounds;
    private static readonly CarControls FullThrottle = new(1f, 0f, 0f);

    private readonly CarLab lab = new();
    private readonly EngineRevs revs = new(Sounds.Engine, TestFiles.Game.Car.Engine);

    [Fact]
    public void TheEngineIdlesAndRisesWithTheSpeed()
    {
        Run(60, default);
        Assert.Equal(Sounds.Engine.IdleRevs, revs.Revs, 0.02f);
        Assert.Equal(0f, revs.Load, 0.01f);

        Run(30, FullThrottle);
        float slow = revs.Pitch;
        Assert.True(revs.Load > 0.8f);
        Run(20, FullThrottle);
        Assert.Equal(1, lab.Car.Gear);
        Assert.True(revs.Pitch > slow * 1.1f, $"The pitch went from {slow} to {revs.Pitch}.");
    }

    /// <summary>This is what tells the player that there is a new gear.</summary>
    [Fact]
    public void ANewGearSoundsLowerAndStopsPullingForAMoment()
    {
        float highest = 0f;
        float lowestLoad = 1f;
        Run(20, FullThrottle);

        while (lab.Car.Gear == 1)
        {
            Run(1, FullThrottle);
            highest = MathF.Max(highest, revs.Pitch);
        }

        for (int step = 0; step < 20; step++)
        {
            Run(1, FullThrottle);
            lowestLoad = MathF.Min(lowestLoad, revs.Load);
        }

        Assert.True(revs.Pitch < highest * 0.8f, $"The pitch went from {highest} to {revs.Pitch}.");
        Assert.InRange(lowestLoad, 0f, 0.5f);
        Assert.True(revs.Load > 0.7f);
    }

    [Fact]
    public void InTheCountdownThePlayerCanPlayWithTheThrottle()
    {
        for (int step = 0; step < 60; step++)
        {
            revs.Step(lab.Car, FullThrottle, isWaiting: true, CarLab.StepSeconds);
        }

        Assert.Equal(Sounds.Engine.FreeRevs, revs.Revs, 0.02f);
        Assert.Equal(1f, revs.Load, 0.02f);
    }

    /// <summary>
    /// The mixer adds false tones when it plays high tones even higher. So nearly nothing in these files may be higher than what still
    /// fits below half of the sample rate at the highest pitch, and most of it has to be far lower.
    /// </summary>
    [Fact]
    public void TheEngineFilesHaveNoTonesThatAreTooHighForTheirPitch()
    {
        float othersHighest = 1f + ((TestFiles.Game.Drivers.Drivers.Count - 1) * Sounds.OtherCars.PitchStep);
        (string File, float Pitch)[] loops =
        [
            (Sounds.Engine.Running.File, Sounds.Engine.HighestPitch),
            (Sounds.Engine.Pulling.File, Sounds.Engine.HighestPitch),
            (Sounds.OtherCars.Sound.File, Sounds.Engine.HighestPitch * othersHighest * 1.3f),
        ];

        foreach ((string file, float pitch) in loops)
        {
            Assert.InRange(GetShareAbove(file, SamplesPerSecond / 2f / pitch), 0.0, 0.0001);
            Assert.InRange(GetShareAbove(file, 2_000f), 0.0, 0.01);
        }
    }

    /// <summary>Gives the part of the energy of a sound that is in tones above a pitch.</summary>
    private static double GetShareAbove(string file, float vibrationsPerSecond)
    {
        const int HeaderLength = 44;
        const int Length = 1 << 16;
        byte[] wav = File.ReadAllBytes(Path.Combine(TestFiles.GameFolder, file));
        Assert.Equal(SamplesPerSecond, BitConverter.ToInt32(wav, startIndex: 24));

        // The ends fade out, because a piece that is cut off has high tones of its own.
        double[] samples =
        [
            .. Enumerable.Range(0, Length).Select(index => BitConverter.ToInt16(wav, HeaderLength + (index * sizeof(short)))
                * Math.Pow(Math.Sin(Math.PI * index / Length), 4)),
        ];
        double[] energies = Spectrum.GetEnergies(samples);
        int first = (int)(vibrationsPerSecond * Length / SamplesPerSecond);
        return energies.Skip(first).Sum() / energies.Sum();
    }

    private void Run(int steps, CarControls controls)
    {
        lab.Run(steps, controls, () => revs.Step(lab.Car, controls, isWaiting: false, CarLab.StepSeconds));
    }
}
