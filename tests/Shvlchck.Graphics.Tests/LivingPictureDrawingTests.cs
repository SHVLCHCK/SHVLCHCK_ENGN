// 270102_code
// 270102_documentation
using System.Numerics;
using System.Runtime.CompilerServices;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws pictures that move a little by themselves, with the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class LivingPictureDrawingTests : DrawingTest
{
    private const int Width = 60;
    private const int Height = 50;

    private static readonly Color Green = new(0f, 1f, 0f);

    /// <summary>A picture with a different color at each place, in the middle of a green texture.</summary>
    private readonly Texture texture;
    private readonly PixelRegion region = new(20, 15, Width * 2, Height * 2);

    public LivingPictureDrawingTests(GraphicsCard graphicsCard)
        : base(graphicsCard)
    {
        Image image = TestImages.CreatePlain((Width * 2) + 40, (Height * 2) + 30, Green);

        for (int y = 0; y < region.Height; y++)
        {
            for (int x = 0; x < region.Width; x++)
            {
                image.SetPixel(region.X + x, region.Y + y, new Color(0.1f + (0.5f * x / region.Width), 0f, 0.1f + (0.5f * y / region.Height)));
            }
        }

        texture = Device.CreateTexture(image, TextureFilter.Smooth, smallerCopies: 0);
    }

    public override void Dispose()
    {
        texture.Dispose();
        base.Dispose();
    }

    [Fact]
    public void WithoutALookItIsAnOrdinaryPicture()
    {
        Frame.Draw(new Sprite(new SpriteSheet(texture, pixelsPerUnit: 2f)) { Region = region });
        Image sprite = Draw();

        StartFrame();
        Frame.Draw(CreatePicture(null));

        PictureAssert.AssertAlike(sprite, Draw(), mostDifference: 2);
    }

    /// <summary>A card would show a strange edge otherwise, or a part of another picture.</summary>
    [Theory]
    [InlineData(LivingRippleForm.Water, 1f)]
    [InlineData(LivingRippleForm.Heat, 1f)]
    [InlineData(LivingRippleForm.Sway, 1f)]
    [InlineData(LivingRippleForm.Water, 1.3f)]
    public void NothingBesideThePictureIsEverSeen(LivingRippleForm form, float zoom)
    {
        LivingPictureLook look = new()
        {
            View = new LivingView { LeastZoom = zoom, GreatestZoom = zoom + 0.2f, Speed = 3f },
            Ripple = new LivingRipple { Form = form, Strength = 0.05f, Waves = 5f, Speed = 1f },
        };

        for (int moment = 0; moment < 30; moment++)
        {
            StartFrame();
            Frame.Draw(CreatePicture(look) with { Seconds = moment * 1.37f });
            Image picture = Draw();

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    bool isInside = x >= (Size - Width) / 2 && x < (Size + Width) / 2 && y >= (Size - Height) / 2 && y < (Size + Height) / 2;
                    Color color = picture.GetPixel(x, y);
                    Assert.True(color.Green < 0.02f, $"The neighbor shows at ({x}, {y}) in moment {moment}.");
                    Assert.Equal(isInside, color.Red > 0.02f);
                }
            }
        }
    }

    [Theory]
    [InlineData(LivingRippleForm.Water)]
    [InlineData(LivingRippleForm.Heat)]
    [InlineData(LivingRippleForm.Sway)]
    public void ARippleMovesThePicture(LivingRippleForm form)
    {
        LivingPictureLook look = new() { Ripple = new LivingRipple { Form = form, Strength = 0.05f, Waves = 2f, Speed = 1f } };

        Assert.True(FindDifference(DrawPicture(look, seconds: 0f), DrawPicture(look, seconds: 0.25f)) > 0.005f);
    }

    /// <summary>It is like grass: what is rooted does not move.</summary>
    [Fact]
    public void SwayingLeavesTheLowerEdgeWhereItIs()
    {
        LivingPictureLook look = new() { Ripple = new LivingRipple { Form = LivingRippleForm.Sway, Strength = 0.1f, Waves = 0f, Speed = 1f } };
        Image first = DrawPicture(look, seconds: 0.25f);
        Image second = DrawPicture(look, seconds: 0.75f);
        int bottom = (Size + Height) / 2;

        Assert.True(FindDifference(first, second, bottom - Height, bottom - Height + 10) > 10f * FindDifference(first, second, bottom - 5, bottom));
    }

    [Fact]
    public void TheGlowIsInTheMiddleAndBreathes()
    {
        LivingPictureLook look = new() { Glow = new LivingGlow { Color = Color.White, Least = 0f, Most = 0.5f, Seconds = 4f, Reach = 0.4f } };
        Image weakest = DrawPicture(look, seconds: 3f);
        Image strongest = DrawPicture(look, seconds: 1f);

        PictureAssert.AssertAlike(DrawPicture(new LivingPictureLook(), seconds: 0f), weakest, mostDifference: 1);
        Assert.Equal(0.5f, strongest.GetPixel(Middle, Middle).Green, 0.02f);
        Assert.Equal(0f, strongest.GetPixel(4, 9).Green, 0.01f);
    }

    [Theory]
    [InlineData(LivingBitForm.Spark, LivingBitWay.Up)]
    [InlineData(LivingBitForm.Bubble, LivingBitWay.Down)]
    [InlineData(LivingBitForm.Leaf, LivingBitWay.Aside)]
    [InlineData(LivingBitForm.Wisp, LivingBitWay.Inward)]
    public void SmallThingsDriftBy(LivingBitForm form, LivingBitWay way)
    {
        LivingPictureLook look = new()
        {
            Bits = new LivingBits { Form = form, Way = way, Color = Color.White, Count = 8, Size = 0.1f, Speed = 0.3f, Strength = 1f },
        };
        Image first = DrawPicture(look, seconds: 2f);

        Assert.True(CountGreen(first) > 20, $"Only {CountGreen(first)} pixels have something.");
        Assert.True(FindDifference(first, DrawPicture(look, seconds: 2.5f)) > 0.002f);
    }

    [Fact]
    public void TheShineSweepsOverAndIsThenGoneForAWhile()
    {
        LivingShine shine = new() { Color = Color.White, Strength = 1f, Width = 0.3f, Seconds = 1f, SecondsBetween = 5f };
        LivingPicture picture = CreatePicture(null) with { Shine = shine };

        Assert.True(DrawAt(picture, 0.5f).GetPixel(Middle, Middle).Green > 0.3f);
        Assert.Equal(0, CountGreen(DrawAt(picture, 2f)));
        Assert.True(DrawAt(picture, 5.5f).GetPixel(Middle, Middle).Green > 0.3f);
    }

    [Fact]
    public void AnEyeGlowsAtItsPlaceAndMovesWithThePicture()
    {
        LivingEye eye = new() { X = 0.25f, Y = 0.5f, Size = 0.08f };
        LivingPicture picture = CreatePicture(new LivingPictureLook { EyeColor = Green }) with { Eyes = [eye] };
        Image still = DrawAt(picture, 0f);
        int x = ((Size - Width) / 2) + (Width / 4);

        Assert.True(still.GetPixel(x, Middle).Green > 0.3f);
        Assert.Equal(0f, still.GetPixel(Size - 10, Middle).Green, 0.01f);

        LivingView near = new() { LeastZoom = 2f, GreatestZoom = 2f, Speed = 0f };
        Image zoomed = DrawAt(picture with { Look = picture.Look! with { View = near } }, 0f);
        Assert.True(zoomed.GetPixel((Size - Width) / 2, Middle).Green > 0.3f);
    }

    [Fact]
    public void CalmPicturesOnlyBreathe()
    {
        LivingPicture picture = CreatePicture(CreateFullLook() with { Glow = null }) with
        {
            IsCalm = true,
            Shine = new LivingShine { Color = Color.White, Strength = 1f, Width = 0.3f, Seconds = 5f, SecondsBetween = 5f },
            Eyes = [new LivingEye { X = 0.5f, Y = 0.5f, Size = 0.1f }],
        };

        Assert.Equal(DrawAt(picture, 0f).Pixels.ToArray(), DrawAt(picture, 7.3f).Pixels.ToArray());

        LivingPicture breathing = picture with { Look = CreateFullLook() };
        Assert.True(FindDifference(DrawAt(breathing, 0f), DrawAt(breathing, 1f)) > 0.005f);
    }

    [Fact]
    public void TwoPicturesWithTheSameLookDoNotMoveInStep()
    {
        LivingPicture picture = CreatePicture(CreateFullLook());

        Assert.True(FindDifference(DrawAt(picture, 3f), DrawAt(picture with { Seed = 0.3f }, 3f)) > 0.02f);
    }

    [Fact]
    public void ItCanBeTurnedAndStandsBehindWhatIsSolid()
    {
        StartFrame(CameraView.Perspective);
        Frame.Draw(CreatePicture(null) with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, 1.2f) });
        Image turned = Draw();
        Assert.True(turned.GetPixel(Middle, Middle).Red > 0.1f);
        Assert.Equal(0f, turned.GetPixel(6, Middle).Red, 0.01f);

        StartFrame(CameraView.Perspective);
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(0f, 0f, 10f) });
        Frame.Draw(CreatePicture(null));
        Assert.True(Draw().GetPixel(Middle, Middle).Green > 0.1f);
    }

    /// <summary>On a card, the frame of the card is drawn after the picture, at the same place.</summary>
    [Fact]
    public void WhatIsDrawnLaterAtTheSamePlaceIsInFront()
    {
        Frame.Draw(CreatePicture(null));
        DrawSprite(Color.White, Vector3.Zero, size: 10f);

        PictureAssert.AssertColor(Color.White, Draw(), Middle, Middle);
    }

    [Fact]
    public void TheTintMakesItSeeThrough()
    {
        Frame.Clear(Color.White);
        Frame.Draw(CreatePicture(null) with { Tint = new Color(1f, 1f, 1f, 0.5f) });

        Assert.Equal(0.5f, Draw().GetPixel(Middle, Middle).Green, 0.01f);
    }

    /// <summary>In plain light, the effects must not change the picture itself.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EffectsGiveItsLightsAHalo(bool isBright)
    {
        LivingEye eye = new() { X = 0.5f, Y = 0.5f, Size = 0.1f };
        LivingPicture picture = CreatePicture(new LivingPictureLook { EyeColor = Green }) with { Eyes = [eye], Brightness = isBright ? 4f : 1f };
        float without = DrawWithEffects(picture, isBright).GetPixel(Middle + 15, Middle).Green;
        float with = DrawWithEffects(picture with { Halo = 1f }, isBright).GetPixel(Middle + 15, Middle).Green;

        Assert.True(with > without + 0.01f, $"{with} is not brighter than {without}.");
    }

    [Fact]
    public void ThirtyPicturesMakeNoGarbage()
    {
        long without = MeasureGarbage();
        StartFrame();

        for (int count = 0; count < 30; count++)
        {
            Frame.Draw(CreatePicture(CreateFullLook()) with { Seed = count / 30f });
        }

        Assert.Equal(without, MeasureGarbage());
    }

    [Fact]
    public void WhatTheShaderReadsHasTheSameSizeHere()
    {
        Assert.Equal(3 * 16, Unsafe.SizeOf<LivingPicturePlacement>());
        Assert.Equal((11 + 4 + 4 + 16) * 16, Unsafe.SizeOf<LivingPictureUniforms>());
    }

    [Fact]
    public void ASmallPictureLeavesOutWhatNobodyWouldSee()
    {
        LivingPicture picture = CreatePicture(CreateFullLook()) with { Eyes = [new LivingEye { X = 0.5f, Y = 0.5f, Size = 0.1f }] };
        LivingPictureUniforms large = LivingPictureUniforms.From(picture, pixelsHigh: 300f);
        LivingPictureUniforms small = LivingPictureUniforms.From(picture, pixelsHigh: 30f);

        Assert.True(large.Ripple.Y > 0f && large.BitEdgeColor.W > 0f && large.Eyes[0].W > 0f);
        Assert.True(small.Ripple.Y == 0f && small.BitEdgeColor.W == 0f && small.Eyes[0].W == 0f);
        Assert.Equal(large.GlowColor, small.GlowColor);
    }

    [Fact]
    public void ImpossiblePicturesAreRefused()
    {
        LivingPicture picture = CreatePicture(CreateFullLook());
        LivingEye eye = new() { X = 0.5f, Y = 0.5f, Size = 0.1f };

        Assert.Throws<ArgumentException>(() => Frame.Draw(default(LivingPicture)));
        Assert.Throws<ArgumentException>(() => Frame.Draw(picture with { Rotation = default }));
        Assert.Throws<ArgumentException>(() => Frame.Draw(picture with { Region = new PixelRegion(0, 0, 9999, 1) }));
        Assert.Throws<ArgumentException>(() => Frame.Draw(picture with { Seconds = float.NaN }));
        Assert.Throws<ArgumentException>(() => Frame.Draw(picture with { Eyes = [eye, eye, eye, eye, eye] }));
        Assert.Throws<ArgumentException>(() => Frame.Draw(picture with { Eyes = [eye with { Size = 9f }] }));
        Assert.ThrowsAny<ArgumentException>(
            () => Frame.Draw(picture with { Look = CreateFullLook() with { Bits = CreateFullLook().Bits! with { Count = 17 } } }));
    }

    private static LivingPictureLook CreateFullLook()
    {
        return new LivingPictureLook
        {
            View = new LivingView { LeastZoom = 1.1f, GreatestZoom = 1.3f, Speed = 1f },
            Ripple = new LivingRipple { Form = LivingRippleForm.Water, Strength = 0.03f, Waves = 3f, Speed = 0.5f },
            Glow = new LivingGlow { Color = Color.White, Least = 0.1f, Most = 0.4f, Seconds = 4f, Reach = 0.5f },
            Bits = new LivingBits
            {
                Form = LivingBitForm.Spark, Way = LivingBitWay.Up, Color = Color.White, Count = 6, Size = 0.05f, Speed = 0.2f, Strength = 1f,
            },
            EyeColor = Green,
        };
    }

    private static float FindDifference(Image first, Image second, int top = 0, int bottom = Size)
    {
        float sum = 0f;

        for (int y = top; y < bottom; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                Color one = first.GetPixel(x, y);
                Color other = second.GetPixel(x, y);
                sum += MathF.Abs(one.Red - other.Red) + MathF.Abs(one.Green - other.Green) + MathF.Abs(one.Blue - other.Blue);
            }
        }

        return sum / ((bottom - top) * Size);
    }

    /// <summary>The picture itself has no green, so this counts the pixels with something else.</summary>
    private static int CountGreen(Image picture)
    {
        int count = 0;

        for (int pixel = 0; pixel < Size * Size; pixel++)
        {
            count += picture.GetPixel(pixel % Size, pixel / Size).Green > 0.05f ? 1 : 0;
        }

        return count;
    }

    private LivingPicture CreatePicture(LivingPictureLook? look)
    {
        return new LivingPicture(texture, new Vector2(Width, Height)) { Region = region, Look = look };
    }

    private Image DrawPicture(LivingPictureLook look, float seconds)
    {
        return DrawAt(CreatePicture(look), seconds);
    }

    private Image DrawAt(in LivingPicture picture, float seconds)
    {
        StartFrame();
        Frame.Draw(picture with { Seconds = seconds });
        return Draw();
    }

    private Image DrawWithEffects(in LivingPicture picture, bool isBright)
    {
        StartFrame();

        if (isBright)
        {
            Frame.UseBrightLight(new BrightLight());
        }

        Frame.UseEffects(new WorldEffects { HaloReach = 16f });

        Frame.Draw(picture);
        return Draw();
    }
}
