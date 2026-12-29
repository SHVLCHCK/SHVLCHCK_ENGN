// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws things that dissolve, turn into light, hide or shimmer, with the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class GuiseDrawingTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    private const float ThingSize = 24f;

    private readonly SpriteSheet figure = new(CreateFigure(graphicsCard.Device, TextureFilter.Smooth), pixelsPerUnit: 1f);
    private readonly SpriteSheet pixelFigure = new(CreateFigure(graphicsCard.Device, TextureFilter.Pixelated), pixelsPerUnit: 1f);

    /// <summary>A guise that has no effect yet, for each form that has such a moment.</summary>
    public static TheoryData<GuiseForm, bool, bool, bool> FormsAtRest()
    {
        TheoryData<GuiseForm, bool, bool, bool> cases = [];

        foreach (GuiseForm form in new[] { GuiseForm.Dissolved, GuiseForm.Hologram, GuiseForm.BrokenSignal, GuiseForm.InLight })
        {
            foreach (int number in Enumerable.Range(0, 8))
            {
                cases.Add(form, (number & 1) != 0, (number & 2) != 0, (number & 4) != 0);
            }
        }

        return cases;
    }

    public override void Dispose()
    {
        figure.Texture.Dispose();
        pixelFigure.Texture.Dispose();
        base.Dispose();
    }

    /// <summary>Otherwise a figure would jump when it begins to dissolve.</summary>
    [Theory]
    [MemberData(nameof(FormsAtRest))]
    public void AtRestAThingLooksAsWithoutAGuise(GuiseForm form, bool isMesh, bool isBright, bool hasSmoothEdges)
    {
        StartScene(isMesh, isBright);
        DrawThing(isMesh);
        Image plain = Draw(hasSmoothEdges);

        StartScene(isMesh, isBright);
        DrawThing(CreateGuise(form) with { Strength = 0f, Share = 1f }, isMesh);

        PictureAssert.AssertAlike(plain, Draw(hasSmoothEdges), mostDifference: 1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhatHasDissolvedIsGone(bool isMesh)
    {
        StartScene(isMesh, isBright: false);
        Image nothing = Draw();

        foreach (GuiseWay way in Enum.GetValues<GuiseWay>())
        {
            StartScene(isMesh, isBright: false);
            DrawThing(CreateGuise(GuiseForm.Dissolved) with { Share = 0f, Way = way }, isMesh);
            Assert.Equal(nothing.Pixels.ToArray(), Draw().Pixels.ToArray());
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AThingGoesLittleByLittle(bool isMesh)
    {
        int before = int.MaxValue;

        foreach (float share in new[] { 1f, 0.6f, 0.4f, 0.2f, 0f })
        {
            StartScene(isMesh, isBright: false);
            Image nothing = Draw();
            StartScene(isMesh, isBright: false);
            DrawThing(CreateGuise(GuiseForm.Dissolved) with { Share = share }, isMesh);
            int seen = CountDifferentPixels(nothing, Draw());
            Assert.True(seen < before, $"With {share} of it, {seen} pixels are seen, and before it were {before}.");
            before = seen;
        }
    }

    [Fact]
    public void TheChosenSideGoesFirst()
    {
        StartFrame();
        Image nothing = Draw();
        DrawThing(
            CreateGuise(GuiseForm.Dissolved) with { Share = 0.5f, Way = GuiseWay.FromSide, Side = Vector3.UnitX, Roughness = 0f, EdgeWidth = 0f },
            isMesh: false);
        Image picture = Draw();

        Assert.NotEqual(nothing.GetPixel(Middle - 6, Middle), picture.GetPixel(Middle - 6, Middle));
        Assert.Equal(nothing.GetPixel(Middle + 6, Middle), picture.GetPixel(Middle + 6, Middle));
    }

    [Fact]
    public void ThePlaceOfAHitGoesFirst()
    {
        StartFrame();
        Image nothing = Draw();
        DrawThing(
            CreateGuise(GuiseForm.Dissolved) with
            {
                Share = 0.7f,
                Way = GuiseWay.FromPoint,
                Point = new Vector3(0f, -8f, 0f),
                Roughness = 0f,
                EdgeWidth = 0f,
            },
            isMesh: false);
        Image picture = Draw();

        Assert.Equal(nothing.GetPixel(Middle, Middle + 8), picture.GetPixel(Middle, Middle + 8));
        Assert.NotEqual(nothing.GetPixel(Middle, Middle - 6), picture.GetPixel(Middle, Middle - 6));
    }

    /// <summary>An arm and a body must have one border, as if they were one picture.</summary>
    [Fact]
    public void TwoHalvesOfAFigureDissolveAsOne()
    {
        Guise guise = CreateGuise(GuiseForm.Dissolved) with { Share = 0.5f, Center = Vector3.Zero, Reach = 12f };
        StartFrame();
        Frame.Draw(guise, new Sprite(White) { Size = new Vector2(ThingSize), Tint = Orange });
        Image whole = Draw();

        StartFrame();
        Frame.Draw(guise, new Sprite(White) { Position = new Vector3(-6f, 0f, 0f), Size = new Vector2(12f, ThingSize), Tint = Orange });
        Frame.Draw(guise, new Sprite(White) { Position = new Vector3(6f, 0f, 0f), Size = new Vector2(12f, ThingSize), Tint = Orange });

        PictureAssert.AssertAlike(whole, Draw(), mostDifference: 2);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AThingIsSeenOnlyInTheLightOfItsLamp(bool isMesh)
    {
        StartScene(isMesh, isBright: false);
        Image nothing = Draw();
        Guise guise = CreateGuise(GuiseForm.InLight);

        DrawThing(guise with { Lamp = new Lamp(4f) { Position = new Vector3(500f, 0f, 0f) } }, isMesh);
        Assert.Equal(nothing.Pixels.ToArray(), Draw().Pixels.ToArray());

        StartScene(isMesh, isBright: false);
        DrawThing(guise with { Lamp = new Lamp(9f) { Position = new Vector3(-8f, 0f, isMesh ? 14f : 0f) } }, isMesh);
        Image picture = Draw();
        Assert.NotEqual(nothing.GetPixel(Middle - 8, Middle), picture.GetPixel(Middle - 8, Middle));
        Assert.Equal(nothing.GetPixel(Middle + 9, Middle), picture.GetPixel(Middle + 9, Middle));
    }

    [Fact]
    public void AScannerShowsAThingOnlyForAMoment()
    {
        StartFrame();
        Image nothing = Draw();

        foreach (float share in new[] { 0f, 1f })
        {
            StartFrame();
            DrawThing(CreateGuise(GuiseForm.Scanned) with { Share = share, Way = GuiseWay.FromSide, Roughness = 0f }, isMesh: false);
            PictureAssert.AssertAlike(nothing, Draw(), mostDifference: 1);
        }

        StartFrame();
        DrawThing(CreateGuise(GuiseForm.Scanned) with { Share = 0.5f, Way = GuiseWay.FromSide, Roughness = 0f }, isMesh: false);
        Assert.True(CountDifferentPixels(nothing, Draw()) > 20);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void AShimmerOnlyBendsWhatIsBehindIt(bool isMesh, bool isBright)
    {
        StartScene(isMesh, isBright);
        Image plain = Draw();
        DrawThing(CreateGuise(GuiseForm.Shimmer) with { Strength = 0f }, isMesh);
        Assert.Equal(plain.Pixels.ToArray(), Draw().Pixels.ToArray());

        // Something striped is behind it.
        StartScene(isMesh, isBright);
        DrawStripes();
        Image stripes = Draw();
        DrawThing(CreateGuise(GuiseForm.Shimmer), isMesh);
        Image bent = Draw();
        Assert.True(CountDifferentPixels(stripes, bent) > 30);
        Assert.Equal(stripes.GetPixel(2, 2), bent.GetPixel(2, 2));
    }

    [Fact]
    public void AShimmerAboveTheEffectsIsFoundAtOnce()
    {
        Frame.UseEffects(new WorldEffects { LastLayer = 1 });
        Frame.Draw(new Guise(GuiseForm.Shimmer), CreateSprite() with { Layer = 2 });

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(Frame.ThrowIfWrong);
        Assert.Contains("shimmer on layer 2", exception.Message);
    }

    /// <summary>One would otherwise see something behind a wall.</summary>
    [Fact]
    public void ADissolvedMeshStillHidesWhatIsBehindIt()
    {
        StartScene(isMesh: true, isBright: false);
        DrawThing(CreateGuise(GuiseForm.Dissolved) with { Share = 1f }, isMesh: true);
        Image alone = Draw();

        StartScene(isMesh: true, isBright: false);
        DrawThing(CreateGuise(GuiseForm.Dissolved) with { Share = 1f }, isMesh: true);
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(0f, 0f, -20f), Scale = new Vector3(0.4f), Tint = Red });

        Assert.Equal(alone.GetPixel(Middle, Middle), Draw().GetPixel(Middle, Middle));
    }

    /// <summary>The whole light of a frame is in the places of other shaders, so a guise must not change them.</summary>
    [Fact]
    public void AThingWithoutAGuiseIsDrawnAsBefore()
    {
        StartScene(isMesh: true, isBright: false);
        DrawThing(isMesh: true);
        byte[] mesh = Draw().Pixels.ToArray();
        StartFrame();
        DrawThing(isMesh: false);
        byte[] sprite = Draw().Pixels.ToArray();

        foreach (GuiseForm form in Enum.GetValues<GuiseForm>())
        {
            StartScene(isMesh: true, isBright: false);
            DrawThing(CreateGuise(form), isMesh: true);
            DrawThing(CreateGuise(form), isMesh: false);
            Draw();
        }

        StartScene(isMesh: true, isBright: false);
        DrawThing(isMesh: true);
        Assert.Equal(mesh, Draw().Pixels.ToArray());
        StartFrame();
        DrawThing(isMesh: false);
        Assert.Equal(sprite, Draw().Pixels.ToArray());
    }

    /// <summary>In pixel art, a border must not go through the middle of a pixel.</summary>
    [Theory]
    [InlineData(GuiseForm.Dissolved)]
    [InlineData(GuiseForm.Hologram)]
    [InlineData(GuiseForm.BrokenSignal)]
    [InlineData(GuiseForm.InLight)]
    [InlineData(GuiseForm.Scanned)]
    public void PixelArtKeepsWholePixels(GuiseForm form)
    {
        const int PixelSize = 4;
        Frame.Draw(
            CreateGuise(form) with { Share = 0.5f, Seconds = 0.4f, Look = new PaintingLook(HasHardEdges: true), Reach = 16f },
            new Sprite(pixelFigure) { Position = Vector3.Zero, Size = new Vector2(8 * PixelSize) });
        Image picture = Draw();

        for (int y = 0; y < Size; y += PixelSize)
        {
            for (int x = 0; x < Size; x += PixelSize)
            {
                for (int inside = 0; inside < PixelSize * PixelSize; inside++)
                {
                    Assert.Equal(picture.GetPixel(x, y), picture.GetPixel(x + (inside % PixelSize), y + (inside / PixelSize)));
                }
            }
        }
    }

    [Fact]
    public void GuisesMakeNoGarbage()
    {
        StartScene(isMesh: true, isBright: false);
        long without = MeasureGarbage();

        foreach (GuiseForm form in Enum.GetValues<GuiseForm>())
        {
            DrawThing(CreateGuise(form), isMesh: true);
            DrawThing(CreateGuise(form), isMesh: false);
        }

        Assert.Equal(without, MeasureGarbage());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThePictureCanChangeItsSize(bool hasSmoothEdges)
    {
        AssertThePictureCanChangeItsSize(hasSmoothEdges, () =>
        {
            Frame.UseCamera(new Camera { ViewHeight = Size });
            DrawStripes();
            DrawThing(CreateGuise(GuiseForm.Dissolved) with { Share = 0.6f }, isMesh: false);
            DrawThing(CreateGuise(GuiseForm.Shimmer), isMesh: false);
        });
    }

    [Fact]
    public void WrongNumbersAndFreedTexturesAreFoundAtOnce()
    {
        Assert.ThrowsAny<ArgumentException>(() => DrawThing(new Guise((GuiseForm)77), isMesh: false));
        Assert.ThrowsAny<ArgumentException>(() => DrawThing(new Guise(GuiseForm.Dissolved) { Share = 1.5f }, isMesh: true));
        Assert.ThrowsAny<ArgumentException>(() => DrawThing(new Guise(GuiseForm.Dissolved) { Reach = 0f }, isMesh: false));
        Assert.ThrowsAny<ArgumentException>(() => DrawThing(new Guise(GuiseForm.Dissolved) { Side = Vector3.Zero }, isMesh: false));
        ArgumentException noLamp = Assert.ThrowsAny<ArgumentException>(() => DrawThing(new Guise(GuiseForm.InLight), isMesh: false));
        Assert.Contains("needs one", noLamp.Message);

        SpriteSheet freed = new(Device.CreateTexture(TestImages.CreatePlain(1, 1, Color.White)), pixelsPerUnit: 1f);
        Frame.Draw(new Guise(GuiseForm.Hologram), new Sprite(freed));
        freed.Texture.Dispose();
        Assert.Throws<ObjectDisposedException>(Frame.ThrowIfSomethingWasFreed);
        Assert.Throws<ObjectDisposedException>(() => Frame.Draw(new Guise(GuiseForm.Hologram), new Sprite(freed)));
    }

    private static Texture CreateFigure(GraphicsDevice device, TextureFilter filter)
    {
        Image image = new(8, 8);

        for (int index = 0; index < 64; index++)
        {
            bool isEmpty = index is 0 or 7 or 56 or 63;
            image.SetPixel(index % 8, index / 8, isEmpty ? default : new Color(0.3f + (0.08f * (index % 8)), 0.8f - (0.08f * (index / 8)), 0.4f));
        }

        return device.CreateTexture(image, filter);
    }

    /// <summary>In a bright yard, a figure of light is lost when too much of the yard is seen through it.</summary>
    [Theory]
    [InlineData(GuiseForm.Hologram, 0.6f)]
    [InlineData(GuiseForm.Scanned, 0.08f)] // Only a band of it is seen at a time.
    public void AThingOfLightIsClearInFrontOfSomethingBright(GuiseForm form, float leastShare)
    {
        const float LeastDifference = 0.65f;
        StartFrame();
        Frame.Clear(Color.White);
        DrawThing(
            CreateGuise(form) with { Share = 0.7f, Way = GuiseWay.FromSide, Roughness = 0f, Color = new Color(0.12f, 0.6f, 0.9f), HotColor = new Color(0.12f, 0.6f, 0.9f) },
            isMesh: false);
        Image picture = Draw();
        int clear = 0;

        for (int index = 0; index < Size * Size; index++)
        {
            clear += picture.GetPixel(index % Size, index / Size).Red < 1f - LeastDifference ? 1 : 0;
        }

        Assert.True(clear > ThingSize * ThingSize * leastShare, $"Only {clear} pixels are clear.");
    }

    private static Guise CreateGuise(GuiseForm form)
    {
        return new Guise(form)
        {
            Reach = 14f,
            Pattern = new MixedPattern(PatternForm.Clouds) { Repeat = 0.15f },
            Lamp = form == GuiseForm.InLight ? new Lamp(20f) : null,
            Seconds = 0.7f,
        };
    }

    private static int CountDifferentPixels(Image first, Image second)
    {
        int count = 0;

        for (int index = 0; index < Size * Size; index++)
        {
            count += first.GetPixel(index % Size, index / Size) == second.GetPixel(index % Size, index / Size) ? 0 : 1;
        }

        return count;
    }

    private void StartScene(bool isMesh, bool isBright)
    {
        StartFrame(isMesh ? CameraView.Perspective : CameraView.Flat);
        Frame.Clear(new Color(0.1f, 0.15f, 0.2f));

        if (isMesh)
        {
            Camera camera = new() { View = CameraView.Perspective };
            camera.LookFrom(new Vector3(0f, 10f, 60f), Vector3.Zero);
            Frame.UseCamera(camera);
            Frame.UseLight(new Light { Direction = new Vector3(-0.5f, -1f, -0.7f) });
        }

        if (isBright)
        {
            Frame.UseBrightLight(new BrightLight());
        }
    }

    private void DrawStripes()
    {
        for (int stripe = -8; stripe < 8; stripe++)
        {
            Frame.Draw(new Sprite(White)
            {
                Position = new Vector3((stripe * 4f) + 1f, 0f, -10f),
                Size = new Vector2(2f, Size * 2f),
                Tint = stripe % 2 == 0 ? Red : Orange,
            });
        }
    }

    private void DrawThing(bool isMesh)
    {
        if (isMesh)
        {
            Frame.Draw(CreateMesh());
        }
        else
        {
            Frame.Draw(CreateSprite());
        }
    }

    private void DrawThing(in Guise guise, bool isMesh)
    {
        if (isMesh)
        {
            Frame.Draw(guise, CreateMesh());
        }
        else
        {
            Frame.Draw(guise, CreateSprite());
        }
    }

    private MeshInstance CreateMesh()
    {
        return new MeshInstance(Box, figure.Texture) { Scale = new Vector3(1.6f), Rotation = Quaternion.CreateFromYawPitchRoll(0.5f, 0.3f, 0f) };
    }

    private Sprite CreateSprite()
    {
        return new Sprite(figure) { Size = new Vector2(ThingSize), Rotation = 0.2f };
    }
}
