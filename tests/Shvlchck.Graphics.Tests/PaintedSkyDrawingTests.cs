// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws painted skies, fog on the ground and beams of light with the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class PaintedSkyDrawingTests : DrawingTest
{
    private static readonly Color DarkBlue = new(0.02f, 0.03f, 0.08f);

    public PaintedSkyDrawingTests(GraphicsCard graphicsCard)
        : base(graphicsCard)
    {
    }

    [Fact]
    public void ASkyWithoutPartsLooksAsItAlwaysDid()
    {
        Sky plain = CreateSky();
        Look(degreesUp: 20f);
        Frame.UseSky(plain);
        Image expected = Draw();

        // Parts that nobody sees still draw it with the other shader, which must give the same colors.
        plain.Clouds = new SkyClouds { Cover = 0f };
        Look(degreesUp: 20f);
        Frame.UseSky(plain);
        Image painted = Draw();

        AssertClose(expected, painted, most: 0.012f);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheSunIsWhereItsLightComesFrom(bool isBright)
    {
        Sky sky = CreateSky();
        sky.Sun = new SkySun { Direction = FromDegrees(30f), Degrees = 8f };

        Image picture = DrawSky(sky, degreesUp: 30f, isBright);

        Assert.True(GetBrightness(picture, Middle, Middle) > 0.95f);
        Assert.True(GetBrightness(picture, Middle, Middle) > GetBrightness(picture, 2, 2) + 0.2f);
    }

    [Fact]
    public void AHalfMoonHasABrightAndADarkSide()
    {
        Sky sky = CreateNight();
        sky.Moon = new SkyMoon { Direction = FromDegrees(30f), Degrees = 20f, Phase = 0.25f };
        Image picture = DrawSky(sky, degreesUp: 30f);
        float left = GetBrightness(picture, Middle - 6, Middle);
        float right = GetBrightness(picture, Middle + 6, Middle);
        Assert.True(MathF.Abs(left - right) > 0.3f, $"The sides are {left} and {right}.");

        sky.Moon.Phase = 0.5f;
        picture = DrawSky(sky, degreesUp: 30f);
        Assert.True(GetBrightness(picture, Middle - 6, Middle) > 0.4f);
        Assert.True(GetBrightness(picture, Middle + 6, Middle) > 0.4f);
    }

    [Fact]
    public void StarsAreOnlyAboveTheHorizonAndTurnWithTheSky()
    {
        Sky sky = CreateNight();
        sky.Stars = new SkyStars { Amount = 1f, Twinkle = 0f, MilkyWay = 0f };
        Image above = DrawSky(sky, degreesUp: 60f);
        Assert.True(CountBright(above) > 5);
        Assert.Equal(0, CountBright(DrawSky(sky, degreesUp: -60f)));

        sky.Stars.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, 0.5f);
        Assert.NotEqual(above.Pixels.ToArray(), DrawSky(sky, degreesUp: 60f).Pixels.ToArray());
    }

    [Fact]
    public void MoreCloudsCoverMoreOfTheSkyAndTheWindMovesThem()
    {
        Sky sky = CreateSky();
        sky.Clouds = new SkyClouds { Cover = 0.2f, Color = Color.White, ShadeColor = Color.White };
        float few = FindShareOfRed(DrawSky(sky, degreesUp: 40f));
        sky.Clouds.Cover = 0.95f;
        Image covered = DrawSky(sky, degreesUp: 40f);
        Assert.True(FindShareOfRed(covered) > few + 0.3f);

        sky.Clouds.Cover = 0.5f;
        Image before = DrawSky(sky, degreesUp: 40f);
        sky.Seconds = 30f;
        Assert.NotEqual(before.Pixels.ToArray(), DrawSky(sky, degreesUp: 40f).Pixels.ToArray());
    }

    [Fact]
    public void NorthernLightsBringTheirColors()
    {
        Sky sky = CreateNight();
        sky.NorthernLights = new SkyNorthernLights { Strength = 2f, LowColor = new Color(0f, 1f, 0f), HighColor = new Color(0f, 1f, 0f) };

        Image picture = DrawSky(sky, degreesUp: 25f);

        Color[] pixels = GetPixels(picture);
        Assert.True(pixels.Max(pixel => pixel.Green) > 0.2f);
        Assert.True(pixels.Average(pixel => pixel.Green) > pixels.Average(pixel => pixel.Red) + 0.02f);
    }

    [Fact]
    public void ARainbowStandsOppositeTheSun()
    {
        Sky sky = CreateNight();
        sky.Rainbow = new SkyRainbow { Strength = 1f };

        // The sun is behind the viewer, just above the horizon.
        sky.Sun = new SkySun { Direction = Vector3.Normalize(new Vector3(0f, -0.05f, -1f)), Glow = 0f };
        Assert.True(CountColorful(DrawSky(sky, degreesUp: 38f)) > 20);

        sky.Sun.Direction = Vector3.Normalize(new Vector3(0f, -0.05f, 1f));
        Assert.Equal(0, CountColorful(DrawSky(sky, degreesUp: 38f)));
    }

    [Fact]
    public void FogHidesWhatIsLowAndLeavesWhatIsHigh()
    {
        GroundFog fog = new() { Color = Red, Top = -10f, FadeHeight = 0.5f, HalfDistance = 5f, Lumps = 0f };

        Image without = DrawWall(fog: null);
        Image with = DrawWall(fog);

        // The wall is 40 away, and the camera is above the fog.
        Color low = with.GetPixel(Middle, Size - 3);
        Assert.True(low.Red > low.Green + 0.4f, $"Below, the fog is seen, but the color is {low}.");
        PictureAssert.AssertColor(without.GetPixel(Middle, 3), with, Middle, 3);
    }

    [Fact]
    public void FogWithoutStrengthChangesNothing()
    {
        Image expected = DrawWall(fog: null);

        Assert.Equal(expected.Pixels.ToArray(), DrawWall(new GroundFog { Strength = 0f }).Pixels.ToArray());
    }

    [Fact]
    public void BeamsAreOnlyWhereTheLightGetsThrough()
    {
        Image open = DrawBeams(hasRoof: false, new Sunbeams { Strength = 1f, Reach = 20f });
        Image covered = DrawBeams(hasRoof: true, new Sunbeams { Strength = 1f, Reach = 20f });
        Image none = DrawBeams(hasRoof: true, beams: null);

        Assert.True(GetBrightness(open, Middle, Middle) > GetBrightness(none, Middle, Middle) + 0.05f);
        Assert.Equal(GetBrightness(none, Middle, Middle), GetBrightness(covered, Middle, Middle), 0.02f);
    }

    [Fact]
    public void TheSkyIsMirroredInWaterWithoutAMirrorOfItsOwn()
    {
        Sky sky = CreateSky();
        WaterLook look = new() { RippleStrength = 0f, Mirror = 1f };
        SeaWaves calm = SeaWaves.CreateWind(10f, 0f);
        Image plain = DrawSea(sky, look, calm);

        sky.Clouds = new SkyClouds { Cover = 1f, Softness = 1f, Color = Red, ShadeColor = Red };
        Image cloudy = DrawSea(sky, look, calm);

        Color before = plain.GetPixel(Middle, Middle + 6);
        Color after = cloudy.GetPixel(Middle, Middle + 6);
        Assert.True(after.Red > before.Red + 0.1f, $"The red clouds are not in the sea: {before} became {after}.");
    }

    [Fact]
    public void TheNextPictureHasNoFogAndNoBeamsUnlessTheGameAsksAgain()
    {
        Image expected = DrawWall(fog: null);
        DrawWall(new GroundFog { Color = Red, HalfDistance = 1f, Top = 100f });

        Assert.Equal(expected.Pixels.ToArray(), DrawWall(fog: null).Pixels.ToArray());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AllOfItCanChangeItsSize(bool hasSmoothEdges)
    {
        Sky sky = CreateFullSky();
        AssertThePictureCanChangeItsSize(hasSmoothEdges, () => AskForEverything(sky, new GroundFog { Top = 1f }, new Sunbeams { Dust = 1f }));
    }

    [Fact]
    public void AllOfItMakesNoGarbage()
    {
        Look(degreesUp: 10f);
        long picture = MeasureGarbage();
        AskForEverything(CreateFullSky(), new GroundFog { Top = 1f }, new Sunbeams { Dust = 1f });

        Assert.Equal(picture, MeasureGarbage());
    }

    private static Sky CreateSky()
    {
        return new Sky { TopColor = new(0.05f, 0.1f, 0.6f), HorizonColor = new(0.3f, 0.4f, 0.7f), GroundColor = new(0.1f, 0.2f, 0.1f), HorizonDegrees = 15f };
    }

    private static Sky CreateNight()
    {
        return new Sky { TopColor = DarkBlue, HorizonColor = DarkBlue, GroundColor = DarkBlue };
    }

    private static Sky CreateFullSky()
    {
        Sky sky = CreateSky();
        sky.Sun = new SkySun();
        sky.Moon = new SkyMoon();
        sky.Stars = new SkyStars();
        sky.Clouds = new SkyClouds();
        sky.NorthernLights = new SkyNorthernLights();
        sky.ShootingStars = new SkyShootingStars { PerMinute = 120f };
        sky.Rainbow = new SkyRainbow();
        sky.Seconds = 5f;
        return sky;
    }

    /// <summary>Gives the direction in which light goes that comes from so many degrees above the middle of the view.</summary>
    private static Vector3 FromDegrees(float degreesUp)
    {
        (float sine, float cosine) = MathF.SinCos(float.DegreesToRadians(degreesUp));
        return new Vector3(0f, -sine, cosine);
    }

    private static float GetBrightness(Image picture, int x, int y)
    {
        Color color = picture.GetPixel(x, y);
        return (color.Red + color.Green + color.Blue) / 3f;
    }

    private static Color[] GetPixels(Image picture)
    {
        return [.. Enumerable.Range(0, Size * Size).Select(index => picture.GetPixel(index % Size, index / Size))];
    }

    private static int CountBright(Image picture)
    {
        return GetPixels(picture).Count(pixel => pixel.Red > 0.2f);
    }

    private static int CountColorful(Image picture)
    {
        return GetPixels(picture).Count(pixel => MathF.Max(pixel.Red, MathF.Max(pixel.Green, pixel.Blue)) - MathF.Min(pixel.Red, MathF.Min(pixel.Green, pixel.Blue)) > 0.2f);
    }

    private static float FindShareOfRed(Image picture)
    {
        return GetPixels(picture).Average(pixel => pixel.Red);
    }

    private static void AssertClose(Image expected, Image actual, float most)
    {
        Color[] others = GetPixels(actual);
        float largest = GetPixels(expected).Select((pixel, index) => MathF.Max(
            MathF.Abs(pixel.Red - others[index].Red), MathF.Max(MathF.Abs(pixel.Green - others[index].Green), MathF.Abs(pixel.Blue - others[index].Blue)))).Max();
        Assert.InRange(largest, 0f, most);
    }

    private void Look(float degreesUp)
    {
        StartFrame(CameraView.Perspective);
        Frame.UseCamera(new Camera
        {
            View = CameraView.Perspective,
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, float.DegreesToRadians(degreesUp)),
        });
    }

    private Image DrawSky(Sky sky, float degreesUp, bool isBright = false)
    {
        Look(degreesUp);
        Frame.UseSky(sky);

        if (isBright)
        {
            Frame.UseBrightLight(new BrightLight { GlareStrength = 0f });
        }

        return Draw();
    }

    private Image DrawWall(GroundFog? fog)
    {
        Look(degreesUp: 0f);
        Frame.Clear(Color.Black);
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(0f, 0f, -46f), Scale = new Vector3(20f, 20f, 1f), Tint = Gray });

        if (fog is not null)
        {
            Frame.UseGroundFog(fog);
        }

        return Draw();
    }

    private Image DrawBeams(bool hasRoof, Sunbeams? beams)
    {
        Look(degreesUp: 0f);
        Frame.Clear(Color.Black);
        Frame.UseLight(new Light { Direction = -Vector3.UnitY, Strength = 1f, AmbientStrength = 0f, ShadowDistance = 60f });
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(0f, 0f, -36f), Scale = new Vector3(6f, 6f, 1f), Tint = Gray });

        if (hasRoof)
        {
            Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(0f, 40f, 0f), Scale = new Vector3(20f, 0.1f, 20f) });
        }

        if (beams is not null)
        {
            Frame.UseSunbeams(beams);
        }

        return Draw();
    }

    private Image DrawSea(Sky sky, WaterLook look, SeaWaves waves)
    {
        Look(degreesUp: 0f);
        Frame.UseSky(sky);
        Frame.Draw(new Sea(waves, look) { Height = -3f });
        return Draw();
    }

    private void AskForEverything(Sky sky, GroundFog fog, Sunbeams beams)
    {
        Frame.UseCamera(new Camera { View = CameraView.Perspective });
        Frame.UseSky(sky);
        Frame.UseLight(new Light { Direction = new Vector3(0.3f, -1f, 0.4f), ShadowDistance = 40f });
        Frame.UseGroundFog(fog);
        Frame.UseSunbeams(beams);
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(0f, -8f, -30f) });
    }
}
