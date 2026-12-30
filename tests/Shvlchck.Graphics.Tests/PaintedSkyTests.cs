// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.CompilerServices;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>The parts of a sky, the fog and the beams without a graphics card.</summary>
public sealed class PaintedSkyTests
{
    /// <summary>The shaders read these blocks in groups of four numbers, and no part may lie across two of them.</summary>
    [Fact]
    public void TheBlocksForTheShadersHaveTheirSizes()
    {
        Assert.Equal(464, Unsafe.SizeOf<PaintedSkyUniforms>());
        Assert.Equal(240, Unsafe.SizeOf<AirUniforms>());
    }

    [Fact]
    public void ShootingStarsAreTheSameEachTimeAndAboutAsManyAsAskedFor()
    {
        SkyShootingStars stars = new() { PerMinute = 30f };
        HashSet<Vector3> ways = [];
        Span<ShootingStar> found = stackalloc ShootingStar[8];
        Span<ShootingStar> again = stackalloc ShootingStar[8];

        for (float seconds = 0f; seconds < 60f; seconds += 0.1f)
        {
            int count = ShootingStar.FindAll(stars, seconds, found);
            Assert.Equal(count, ShootingStar.FindAll(stars, seconds, again));

            for (int index = 0; index < count; index++)
            {
                Assert.Equal(found[index], again[index]);
                Assert.True(found[index].Head.Y > 0f, "A shooting star is above the horizon.");
                Assert.Equal(1f, found[index].Head.Length(), 0.001f);

                // Each keeps to one great circle, which tells it from the others.
                Vector3 way = Vector3.Cross(found[index].Tail, found[index].Head);
                ways.Add(Round(way.Length() > 0.001f ? Vector3.Normalize(way) : default));
            }
        }

        Assert.InRange(ways.Count, 24, 40);
    }

    [Fact]
    public void AnotherChanceGivesOtherShootingStars()
    {
        Assert.NotEqual(FindFirst(chance: 1), FindFirst(chance: 2));

        static ShootingStar FindFirst(int chance)
        {
            SkyShootingStars stars = new() { PerMinute = 60f, Chance = chance };
            ShootingStar[] found = new ShootingStar[8];
            float seconds = 0f;

            while (ShootingStar.FindAll(stars, seconds, found) == 0)
            {
                seconds += 0.05f;
            }

            return found[0];
        }
    }

    [Fact]
    public void WrongValuesAreRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SkySun { Brightness = -1f });
        Assert.Throws<ArgumentOutOfRangeException>(() => new SkySun { Degrees = 0f });
        Assert.Throws<ArgumentException>(() => new SkySun { Direction = Vector3.Zero });
        Assert.Throws<ArgumentException>(() => new SkyMoon { Direction = new Vector3(float.NaN) });
        Assert.Throws<ArgumentOutOfRangeException>(() => new SkyMoon { Phase = 1.1f });
        Assert.Throws<ArgumentOutOfRangeException>(() => new SkyStars { Amount = 2f });
        Assert.Throws<ArgumentOutOfRangeException>(() => new SkyClouds { Cover = -0.1f });
        Assert.Throws<ArgumentOutOfRangeException>(() => new SkyClouds { Size = 0f });
        Assert.Throws<ArgumentOutOfRangeException>(() => new SkyNorthernLights { Strength = -1f });
        Assert.Throws<ArgumentException>(() => new SkyShootingStars { PerMinute = SkyShootingStars.MostPerMinute + 1f });
        Assert.Throws<ArgumentOutOfRangeException>(() => new SkyRainbow { Strength = 1.5f });
        Assert.Throws<ArgumentOutOfRangeException>(() => new GroundFog { HalfDistance = 0f });
        Assert.Throws<ArgumentOutOfRangeException>(() => new GroundFog { FadeHeight = 0f });
        Assert.Throws<ArgumentException>(() => new GroundFog { Offset = new Vector2(float.PositiveInfinity) });
        Assert.Throws<ArgumentOutOfRangeException>(() => new Sunbeams { Reach = 0f });
        Assert.Throws<ArgumentOutOfRangeException>(() => new Sunbeams { Dust = 2f });
        Assert.Throws<ArgumentException>(() => new Light { TurnAxis = Vector3.Zero });
    }

    /// <summary>The edges of shadows only move the way that the light goes, when it turns around the axis that the map of the shadows knows.</summary>
    [Fact]
    public void AMapOfShadowsWithAnAxisTurnsOnlyAroundIt()
    {
        Vector3 axis = Vector3.Normalize(new Vector3(0.3f, 0.5f, -0.8f));
        Vector3 onAxis = axis * 7f;
        Vector3 start = Vector3.Normalize(Vector3.Cross(axis, Vector3.UnitX));
        List<float> places = [];

        for (int step = 0; step < 40; step++)
        {
            Light light = new()
            {
                Direction = Vector3.Transform(start, Quaternion.CreateFromAxisAngle(axis, step * 0.01f)),
                TurnAxis = axis,
                ShadowDistance = 30f,
            };
            ShadowPose pose = new(new LightPose(light), new CameraPose(new Camera(), aspectRatio: 1f), 2048);
            places.Add(Vector3.Transform(onAxis, pose.WorldToShadow).Y);
        }

        // Along the axis, nothing moves by even a part of a pixel, so no edge crawls to the side.
        Assert.InRange(places.Max() - places.Min(), 0f, 0.1f / 2048f);
    }

    private static Vector3 Round(Vector3 way)
    {
        return new Vector3(MathF.Round(way.X, 1), MathF.Round(way.Y, 1), MathF.Round(way.Z, 1));
    }
}
