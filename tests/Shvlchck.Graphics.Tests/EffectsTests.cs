// 261228_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Tests;

/// <summary>Tests the light and the moods without drawing them.</summary>
public sealed class EffectsTests
{
    private readonly Frame frame = FakeGraphics.CreateFrame();

    [Fact]
    public void NewEffectsChangeNothing()
    {
        WorldEffects effects = new();

        Assert.Equal(Color.White, effects.LightColor);
        Assert.Equal(ColorMood.None, effects.Mood);
        Assert.Equal(0f, effects.DarkCorners);
        Assert.Equal(0f, effects.Flash.Alpha);
        Assert.Null(effects.LastLayer);
    }

    [Theory]
    [InlineData(-0.1f)]
    [InlineData(1.1f)]
    [InlineData(float.NaN)]
    public void AShareIsFromNoneToAll(float share)
    {
        ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(
            () => new WorldEffects { DarkCorners = share });
        Assert.StartsWith("DarkCorners must be a number from 0 to 1.", error.Message);
        Assert.Throws<ArgumentOutOfRangeException>(() => new BackgroundBlur { Strength = share });
        Assert.Throws<ArgumentOutOfRangeException>(() => DrawSprite(new Glow(1f, share)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LampFlicker(share, 1f));
    }

    [Fact]
    public void ImpossibleNumbersAreErrors()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new WorldEffects { HaloReach = 0f });
        Assert.Throws<ArgumentOutOfRangeException>(() => new WorldEffects { HaloStrength = -1f });
        Assert.Throws<ArgumentOutOfRangeException>(() => new WorldEffects { Mood = ColorMood.None with { Contrast = -1f } });
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new WorldEffects { Mood = ColorMood.None with { Colorfulness = float.NaN } });
        Assert.Throws<ArgumentOutOfRangeException>(() => frame.Draw(new Lamp(0f)));
        Assert.Throws<ArgumentOutOfRangeException>(() => frame.Draw(new Lamp(1f) { Strength = -1f }));
        Assert.Throws<ArgumentOutOfRangeException>(() => frame.Draw(new Lamp(1f) { HeightForWidth = 0f }));
        Assert.Throws<ArgumentException>(() => frame.Draw(new Lamp(1f) { Position = new Vector3(float.NaN) }));
        Assert.Throws<ArgumentOutOfRangeException>(() => frame.Draw(default(Lamp)));
        Assert.Throws<ArgumentException>(() => frame.Draw(new Lamp(1f) { Direction = new Vector3(float.NaN) }));
    }

    [Fact]
    public void AMoodThatWasNeverSetIsAnError()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(() => new WorldEffects { Mood = default });
        Assert.Contains("ColorMood.None", error.Message);
    }

    [Fact]
    public void OneMoodChangesIntoAnother()
    {
        ColorMood from = new(new Color(1f, 0.5f, 0f), Colorfulness: 0f, Contrast: 2f);
        ColorMood to = new(new Color(0f, 0.5f, 1f), Colorfulness: 1f, Contrast: 1f);

        Assert.Equal(from, ColorMood.Blend(from, to, 0f));
        Assert.Equal(to, ColorMood.Blend(from, to, 1f));
        Assert.Equal(new ColorMood(new Color(0.5f, 0.5f, 0.5f), 0.5f, 1.5f), ColorMood.Blend(from, to, 0.5f));
    }

    [Fact]
    public void ALampWithoutEffectsIsAnErrorThatSaysWhatToDo()
    {
        frame.UseCamera(new Camera { View = CameraView.Flat });
        frame.Draw(new Lamp(3f));

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(frame.ThrowIfWrong);

        Assert.Contains("frame.UseEffects(effects)", error.Message);
    }

    [Fact]
    public void ALampInSpaceNeedsALightWhateverComesFirst()
    {
        frame.UseCamera(new Camera { View = CameraView.Perspective });
        frame.Draw(new Lamp(3f));
        frame.UseEffects(new WorldEffects());

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(frame.ThrowIfWrong);

        Assert.Contains("frame.UseLight(light)", error.Message);
        Assert.False(frame.CanShowLamps);
        frame.UseLight(new Light());
        frame.ThrowIfWrong();
        Assert.True(frame.CanShowLamps);
    }

    [Fact]
    public void AConeNeedsAPerspectiveCamera()
    {
        frame.UseCamera(new Camera { View = CameraView.Flat });
        frame.UseEffects(new WorldEffects());
        frame.UseLight(new Light());
        frame.Draw(new Lamp(3f) { Direction = -Vector3.UnitY });

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(frame.ThrowIfWrong);

        Assert.Contains("CameraView.Perspective", error.Message);
        frame.UseCamera(new Camera { View = CameraView.Perspective });
        frame.ThrowIfWrong();
    }

    [Theory]
    [InlineData(0f, 0.5f)]
    [InlineData(181f, 0.5f)]
    [InlineData(60f, -0.1f)]
    [InlineData(60f, 1.1f)]
    [InlineData(float.NaN, 0.5f)]
    public void AConeHasLimits(float degrees, float softness)
    {
        Lamp cone = new(3f) { Direction = Vector3.UnitX, ConeDegrees = degrees, ConeSoftness = softness };

        Assert.Throws<ArgumentOutOfRangeException>(() => frame.Draw(cone));
    }

    [Fact]
    public void ChangingTheEffectsLaterChangesNothingOnThePicture()
    {
        WorldEffects effects = new() { DarkCorners = 0.5f };
        frame.UseEffects(effects);
        effects.DarkCorners = 1f;

        Assert.Equal(0.5f, frame.EffectsPose!.Value.DarkCorners);
    }

    [Fact]
    public void AFlameStaysInItsLimitsAndChangesSlowlyAndUnevenly()
    {
        LampFlicker flicker = new(amount: 0.3f, changesPerSecond: 4f);
        List<float> brightness = [];

        for (int frameNumber = 0; frameNumber < 6000; frameNumber++)
        {
            brightness.Add(flicker.GetBrightness(frameNumber / 60.0, lampNumber: 3));
        }

        Assert.All(brightness, value => Assert.InRange(value, 0.7f, 1f));
        Assert.True(brightness.Max() - brightness.Min() > 0.25f);

        // The steepest part of a change is one and a half times as fast as the whole change.
        float steepest = 0.3f * 1.5f * 4f / 60f;
        Assert.All(brightness.Zip(brightness.Skip(1)), pair => Assert.InRange(pair.Second - pair.First, -steepest * 1.01f, steepest * 1.01f));
        Assert.Contains(brightness.Take(600).Zip(brightness.Skip(600)), pair => MathF.Abs(pair.First - pair.Second) > 0.1f);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(-7)]
    [InlineData(123456)]
    public void NoFlameFlashesMoreThanThreeTimesInOneSecond(int lampNumber)
    {
        LampFlicker flicker = new(amount: 1f, LampFlicker.MostChangesPerSecond);
        const int StepsPerSecond = 120;
        bool[] turnsDown = new bool[StepsPerSecond * 60];

        for (int step = 1; step < turnsDown.Length - 1; step++)
        {
            float before = flicker.GetBrightness((step - 1.0) / StepsPerSecond, lampNumber);
            float now = flicker.GetBrightness((double)step / StepsPerSecond, lampNumber);
            float after = flicker.GetBrightness((step + 1.0) / StepsPerSecond, lampNumber);
            turnsDown[step] = now > before && now >= after;
        }

        for (int start = 0; start < turnsDown.Length - StepsPerSecond; start++)
        {
            Assert.InRange(turnsDown.AsSpan(start, StepsPerSecond).Count(true), 0, 3);
        }
    }

    [Fact]
    public void FlamesFlickerApartAndTheSameMomentLooksTheSame()
    {
        LampFlicker flicker = new(amount: 1f, changesPerSecond: 3f);

        Assert.Equal(flicker.GetBrightness(12.34, 5), flicker.GetBrightness(12.34, 5));
        Assert.True(MathF.Abs(flicker.GetBrightness(12.34, 5) - flicker.GetBrightness(12.34, 6)) > 0.01f);
        Assert.Equal(1f, new LampFlicker(0f, 3f).GetBrightness(12.34, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LampFlicker(0.5f, 7f));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LampFlicker(0.5f, 0f));
    }

    private void DrawSprite(Glow glow)
    {
        frame.Draw(new Sprite(FakeGraphics.CreateSheet()) { Glow = glow });
    }
}
