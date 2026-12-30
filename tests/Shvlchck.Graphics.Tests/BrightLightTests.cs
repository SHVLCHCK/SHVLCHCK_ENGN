// 261228_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Tests;

/// <summary>Tests the settings of bright light, blur and bending without drawing them.</summary>
public sealed class BrightLightTests
{
    private readonly Frame frame = FakeGraphics.CreateFrame();

    [Theory]
    [InlineData(-1f)]
    [InlineData(1001f)]
    [InlineData(float.NaN)]
    public void ImpossibleBrightnessIsAnError(float brightness)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BrightLight { Brightness = brightness });
        Assert.Throws<ArgumentOutOfRangeException>(() => new BrightLight { SunBrightness = brightness });
        Assert.Throws<ArgumentOutOfRangeException>(() => new BrightLight { GlareFrom = brightness });
        Assert.Throws<ArgumentOutOfRangeException>(() => new BrightLight { GlareStrength = brightness });
        Assert.Throws<ArgumentException>(() => new BrightLight { WhiteFrom = brightness });
        Assert.Throws<ArgumentException>(() => new BrightLight { SunDegrees = brightness });
        Assert.Throws<ArgumentOutOfRangeException>(
            () => frame.Draw(new Sprite(FakeGraphics.CreateSheet()) { Glow = new Glow(brightness) }));
        Assert.Throws<ArgumentOutOfRangeException>(() => frame.Draw(FakeGraphics.CreateMesh() with { OwnLight = brightness }));
    }

    [Fact]
    public void ImpossibleEyesAreAnError()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new EyeAdaptation(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new EyeAdaptation(60) { Strength = 1.1f });
        Assert.Throws<ArgumentOutOfRangeException>(() => new EyeAdaptation(60) { SecondsToDark = -1f });
        Assert.Throws<ArgumentOutOfRangeException>(() => new EyeAdaptation(60) { SecondsToBright = float.NaN });
        Assert.Throws<ArgumentException>(() => new EyeAdaptation(60) { MostBrighter = 0.5f });
        Assert.Throws<ArgumentException>(() => new EyeAdaptation(60) { MostDarker = 0.5f });
    }

    [Fact]
    public void AnImpossibleBlurOrBendIsAnError()
    {
        Bend good = new(BendShape.Heat, Vector2.One);

        Assert.Throws<ArgumentOutOfRangeException>(() => new BackgroundBlur { SharpUntil = 0f });
        Assert.Throws<ArgumentOutOfRangeException>(() => frame.Draw(new Bend(BendShape.Heat, new Vector2(-1f, 1f))));
        Assert.Throws<ArgumentOutOfRangeException>(() => frame.Draw(good with { WaveLength = 0f }));
        Assert.Throws<ArgumentOutOfRangeException>(() => frame.Draw(good with { RingWidth = 2f }));
        Assert.Throws<ArgumentOutOfRangeException>(() => frame.Draw(good with { PixelSize = -1f }));
        Assert.Throws<ArgumentException>(() => frame.Draw(good with { Strength = float.NaN }));
        Assert.Throws<ArgumentException>(() => frame.Draw(good with { Position = new Vector3(float.NaN) }));
        frame.Draw(good);
    }

    [Fact]
    public void ANewPictureStartsWithoutAnyOfThem()
    {
        frame.UseCamera(new Camera { View = CameraView.Perspective });
        frame.UseBrightLight(new BrightLight());
        frame.UseBackgroundBlur(new BackgroundBlur());
        frame.Draw(new Bend(BendShape.Ring, Vector2.One));
        Assert.NotNull(frame.BrightLightPose);
        Assert.NotNull(frame.VisibleBlur);

        frame.Begin(blend: 1f, new Core.ScreenSize(64, 64));

        Assert.Null(frame.BrightLightPose);
        Assert.Null(frame.VisibleBlur);
        Assert.True(frame.DrawList.Bends.IsEmpty);
    }

    [Fact]
    public void ChangesAfterTheCallDoNotCount()
    {
        BrightLight light = new() { Brightness = 2f };
        frame.UseBrightLight(light);
        light.Brightness = 5f;

        Assert.Equal(2f, frame.BrightLightPose!.Value.Brightness);
    }
}
