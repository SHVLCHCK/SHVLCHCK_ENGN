// 270102_code
// 270102_documentation
using System.Numerics;
using System.Runtime.CompilerServices;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws a painting with depth, with the real graphics card: an orange square that is near, before something blue that is far away.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class DeepPictureDrawingTests : DrawingTest
{
    private static readonly Color Blue = new(0f, 0f, 0.8f);

    /// <summary>Everything that can move.</summary>
    private static readonly DeepPictureLook Lively = new()
    {
        Clouds = new DeepClouds { Aside = 0.1f, Up = 0.02f, Whirl = 0.5f, Seconds = 4f },
        Falls = new DeepFalls { Speed = 0.2f, Seconds = 1f, Color = Color.White, Strength = 0.8f },
        Fogs = [new DeepFog { Depth = 0.6f, Y = 0.6f, Reach = 0.4f, Color = Gray, Strength = 0.8f, Size = 0.3f, Speed = 0.1f }],
        Floats = [new DeepFloat { X = 0.5f, Y = 0.5f, Size = 0.1f, Way = 0.05f, Seconds = 3f }],
    };

    private readonly Texture painting;
    private readonly Texture guide;

    public DeepPictureDrawingTests(GraphicsCard graphicsCard)
        : base(graphicsCard)
    {
        Image colors = TestImages.CreatePlain(Size, Size, Blue);
        Image depths = TestImages.CreatePlain(Size, Size, new Color(0f, 1f, 0f));

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                bool isNear = x is >= 24 and < 40 && y is >= 24 and < 40;

                // The clouds have light and dark stripes, so that one sees them move.
                colors.SetPixel(x, y, isNear ? Orange : Blue with { Blue = x % 8 < 4 ? 0.8f : 0.4f });
                depths.SetPixel(x, y, isNear ? new Color(1f, 0f, 0f) : new Color(0f, y < 20 ? 1f : 0f, y > 48 ? 1f : 0f));
            }
        }

        painting = Device.CreateTexture(colors, TextureFilter.Smooth, smallerCopies: 0);
        guide = Device.CreateTexture(depths, TextureFilter.Smooth);
    }

    public override void Dispose()
    {
        painting.Dispose();
        guide.Dispose();
        base.Dispose();
    }

    /// <summary>The cbuffer of the shader has as many numbers.</summary>
    [Fact]
    public void TheNumbersFitToTheShader()
    {
        Assert.Equal(76 * 16, Unsafe.SizeOf<DeepPictureUniforms>());
    }

    [Fact]
    public void WithoutALookItIsAnOrdinaryPicture()
    {
        Frame.Draw(new Sprite(new SpriteSheet(painting, pixelsPerUnit: 1f)));
        Image sprite = Draw();

        PictureAssert.AssertAlike(sprite, Draw(CreatePicture()), mostDifference: 2);
    }

    /// <summary>The square moves, and what is far away stays. Behind the square, something far shows, and not a second square.</summary>
    [Theory]
    [InlineData(0f, 45, 26)]
    [InlineData(0.5f, 41, 22)]
    public void NearThingsMoveFartherThanFarOnes(float still, int square, int gap)
    {
        DeepPicture picture = CreatePicture(new DeepPictureLook { Still = still }) with { Shift = new Vector2(0.1f, 0f) };
        Image image = Draw(picture);

        PictureAssert.AssertColor(Orange, image, square, Middle);
        Assert.True(image.GetPixel(gap, Middle).Red < 0.2f);
        Assert.Equal(6.4f * (1f - still), picture.FindPlace(new Vector2(0.5f), depth: 1f).X, 0.001f);
        Assert.Equal(-6.4f * still, picture.FindPlace(new Vector2(0.5f), depth: 0f).X, 0.001f);
    }

    [Fact]
    public void EverythingMovesButNotForCalmPictures()
    {
        DeepPicture picture = CreatePicture(Lively) with { Shift = new Vector2(0.05f, 0f) };
        DeepPicture calm = picture with { IsCalm = true };

        Assert.NotEqual(Draw(picture).Pixels.ToArray(), Draw(picture with { Seconds = 1.3f }).Pixels.ToArray());
        PictureAssert.AssertAlike(Draw(calm), Draw(calm with { Seconds = 1.3f }), mostDifference: 0);
        PictureAssert.AssertColor(Orange, Draw(calm with { Look = null }), 25, 25);
    }

    /// <summary>A moon in the sky is before the clouds and behind the towers.</summary>
    [Fact]
    public void AThingCanStandBetweenNearAndFar()
    {
        Frame.Draw(CreatePicture() with { To = 0.5f });
        DrawSprite(Red, new Vector3(0f, 0f, 0f), 30f, layer: 1);
        Frame.Draw(CreatePicture() with { From = 0.5f, Layer = 2 });
        Image image = Draw();

        PictureAssert.AssertColor(Orange, image, Middle, Middle);
        PictureAssert.AssertColor(Red, image, 20, Middle);
        Assert.True(image.GetPixel(8, Middle).Blue > 0.3f);
    }

    [Fact]
    public void ALightBreathesAndFlashesOnlyWhenThePicturesAreNotCalm()
    {
        DeepLight light = new()
        {
            X = 0.5f, Y = 0.5f, Width = 0.3f, Height = 0.3f, Color = Color.White, Least = 0.1f, Most = 0.5f, Seconds = 4f,
            Flash = new DeepFlash { Strength = 1f, Seconds = 0.5f, SecondsBetween = 3f },
        };
        float[] lively = [.. Enumerable.Range(0, 3600).Select(step => DeepPictureUniforms.FindStrength(light, 0, step / 60f, isCalm: false))];
        float[] calm = [.. Enumerable.Range(0, 3600).Select(step => DeepPictureUniforms.FindStrength(light, 0, step / 60f, isCalm: true))];

        Assert.True(lively.Max() > 0.9f);
        Assert.InRange(calm.Min(), 0.1f, 0.15f);
        Assert.InRange(calm.Max(), 0.45f, 0.5f);
        Assert.All(calm.Zip(calm.Skip(1)), pair => Assert.True(MathF.Abs(pair.First - pair.Second) < 0.01f));

        Image dark = Draw(CreatePicture());
        Image bright = Draw(CreatePicture(new DeepPictureLook { Lights = [light with { Least = 0.5f, Flash = null }] }));
        Assert.True(bright.GetPixel(Middle, Middle).Blue > dark.GetPixel(Middle, Middle).Blue + 0.05f);
        PictureAssert.AssertColor(dark.GetPixel(3, 30), bright, 3, 30);
    }

    [Fact]
    public void ItMakesNoGarbage()
    {
        long without = MeasureGarbage();
        StartFrame();
        Frame.Draw(CreatePicture(Lively) with { Shift = new Vector2(0.05f, 0.02f), Seconds = 2f });

        Assert.Equal(without, MeasureGarbage());
    }

    [Fact]
    public void WhatIsImpossibleIsRefused()
    {
        DeepPicture picture = CreatePicture();

        Assert.ThrowsAny<ArgumentException>(() => Frame.Draw(picture with { Shift = new Vector2(0.2f, 0f) }));
        Assert.ThrowsAny<ArgumentException>(() => Frame.Draw(picture with { From = 1.5f }));
        Assert.ThrowsAny<ArgumentException>(() => Frame.Draw(picture with { Size = new Vector2(0f, 1f) }));
        Assert.ThrowsAny<ArgumentException>(() => Frame.Draw(picture with { Guide = null! }));
        Assert.ThrowsAny<ArgumentException>(() => Frame.Draw(picture with { Look = new DeepPictureLook { Fogs = [.. Enumerable.Repeat(Lively.Fogs![0], 5)] } }));
    }

    private DeepPicture CreatePicture(DeepPictureLook? look = null)
    {
        return new DeepPicture(painting, guide, new Vector2(Size)) { Look = look };
    }

    private Image Draw(DeepPicture picture)
    {
        StartFrame();
        Frame.Draw(picture);
        return Draw();
    }
}
