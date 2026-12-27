// 261227_code
// 261227_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>What a sky and a haze accept, and what the frame remembers of them. No graphics card is needed.</summary>
public sealed class SkyAndHazeTests
{
    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void DistancesThatHalveSomethingMustBeAboveZero(float value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Sky { HorizonDegrees = value });
        Assert.Throws<ArgumentOutOfRangeException>(() => new Haze { HalfDistance = value });
    }

    [Theory]
    [InlineData(-0.1f)]
    [InlineData(1.1f)]
    [InlineData(float.NaN)]
    public void TheMostHazeIsAShare(float value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Haze { MostHaze = value });
    }

    [Fact]
    public void AHazeCannotBeginBehindTheCamera()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Haze { StartDistance = -1f });
    }

    [Fact]
    public void AFrameRemembersTheLastSkyAndHazeAsTheyWere()
    {
        Frame frame = new(device: null);
        frame.Begin(blend: 1f, new ScreenSize(100, 100));
        Assert.Null(frame.SkyPose);
        Assert.Null(frame.HazePose);

        Sky sky = new() { HorizonDegrees = 5f };
        Haze haze = new() { HalfDistance = 5f };
        frame.UseSky(new Sky());
        frame.UseHaze(new Haze());
        frame.UseSky(sky);
        frame.UseHaze(haze);
        sky.HorizonDegrees = 6f;
        haze.HalfDistance = 6f;

        Assert.Equal(5f, frame.SkyPose!.Value.HorizonDegrees);
        Assert.Equal(5f, frame.HazePose!.Value.HalfDistance);

        frame.Begin(blend: 1f, new ScreenSize(100, 100));
        Assert.Null(frame.SkyPose);
        Assert.Null(frame.HazePose);
    }

    [Fact]
    public void NullIsNoSkyAndNoHaze()
    {
        Frame frame = new(device: null);

        Assert.Throws<ArgumentNullException>(() => frame.UseSky(null!));
        Assert.Throws<ArgumentNullException>(() => frame.UseHaze(null!));
    }

    /// <summary>The graphics card reads groups of four numbers, and three numbers must not begin in one group and end in the next.</summary>
    [Fact]
    public void TheNumbersForTheShadersAreInCompleteGroups()
    {
        Assert.Equal(48, Marshal.SizeOf<HazeUniforms>());
        Assert.Equal(16, (int)Marshal.OffsetOf<HazeUniforms>(nameof(HazeUniforms.Color)));
        Assert.Equal(32, (int)Marshal.OffsetOf<HazeUniforms>(nameof(HazeUniforms.MostHaze)));
        Assert.Equal(64, Marshal.SizeOf<SkyUniforms>());
        Assert.Equal(48, (int)Marshal.OffsetOf<SkyUniforms>(nameof(SkyUniforms.HalvingsPerDegree)));
        Assert.Equal(48, Marshal.SizeOf<SkyViewUniforms>());
    }

    [Fact]
    public void OnlyAPerspectiveViewHasAPlaceAndAnglesToItsEdges()
    {
        CameraPose flat = new(new Camera(), aspectRatio: 2f);
        CameraPose deep = new(
            new Camera { View = CameraView.Perspective, FieldOfView = MathF.PI / 2f, ViewHeight = 20f }, aspectRatio: 2f);

        Assert.Null(flat.Eye);
        Assert.Equal((Vector3.Zero, Vector3.Zero), flat.GetWaysToEdges(2f));
        Assert.Equal(10f, deep.Eye!.Value.Z, 0.001f);
        Assert.Equal(2f, deep.GetWaysToEdges(2f).ToRight.X, 0.001f);
        Assert.Equal(1f, deep.GetWaysToEdges(2f).ToTop.Y, 0.001f);
    }
}
