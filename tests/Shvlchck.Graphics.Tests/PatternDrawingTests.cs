// 261228_code
// 261228_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws mixed patterns on flat things, balls, walls, bands and figures with the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class PatternDrawingTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    private const float PaintingSize = 40f;

    private static readonly PaintingLook Cartoon = new(ColorSteps: 3, HasHardEdges: true);
    private static readonly PaintingLook PixelArt = new(ColorSteps: 3, HasHardEdges: true, PixelSize: 4f);

    public static TheoryData<PatternForm> Forms => [.. Enum.GetValues<PatternForm>().Where(form => form != PatternForm.None)];

    public static TheoryData<PatternMask> Masks => [.. Enum.GetValues<PatternMask>()];

    [Theory]
    [MemberData(nameof(Forms))]
    public void EveryPatternIsSeenInEveryStyleAndStaysInItsSquare(PatternForm form)
    {
        foreach (PaintingLook look in (PaintingLook[])[default, Cartoon, PixelArt])
        {
            StartFrame();
            Image before = Draw();
            Frame.Draw(Create(form) with { Look = look });

            Image after = Draw();

            // In pixel art, a square of the art that is only partly inside belongs to it.
            AssertOnlyInside(before, after, (PaintingSize / 2f) + look.PixelSize);
        }
    }

    [Theory]
    [MemberData(nameof(Masks))]
    public void EveryMaskShowsAPartOfThePattern(PatternMask mask)
    {
        MixedPattern solid = new(PatternForm.Clouds) { Mask = PatternMask.Whole, Fill = 1f };
        float all = PaintLight(solid);

        float light = PaintLight(solid with { Mask = mask });

        Assert.InRange(light, all * 0.05f, all * 1.001f);
        Assert.Equal(mask == PatternMask.Whole, light > all * 0.95f);
    }

    [Theory]
    [MemberData(nameof(Forms))]
    public void PixelArtKeepsToWholePixels(PatternForm form)
    {
        const int ArtPixel = 4;
        Frame.Draw(Create(form) with { Position = new Vector3(1.3f, -2.7f, 0f), Rotation = 0.8f, Look = PixelArt });

        Image picture = Draw();

        for (int index = 0; index < Size * Size; index++)
        {
            (int y, int x) = Math.DivRem(index, Size);
            Assert.Equal(picture.GetPixel(x / ArtPixel * ArtPixel, y / ArtPixel * ArtPixel), picture.GetPixel(x, y));
        }
    }

    [Fact]
    public void TwoPatternsAreMixedInFourWays()
    {
        MixedPattern pattern = new(PatternForm.Rays) { Second = PatternForm.Rings, Repeat = 6f, SecondRepeat = 3f };
        float[] light = [.. Enum.GetValues<PatternMix>().Select(mix => PaintLight(pattern with { Mix = mix }))];
        float first = PaintLight(pattern with { Second = PatternForm.None });

        Assert.True(light[(int)PatternMix.Both] < first);
        Assert.True(light[(int)PatternMix.Without] < first);
        Assert.True(light[(int)PatternMix.Either] > first);
        Assert.Equal(light.Length, light.Distinct().Count());
    }

    [Theory]
    [InlineData(PatternGrowth.Spots)]
    [InlineData(PatternGrowth.Outward)]
    [InlineData(PatternGrowth.Upward)]
    [InlineData(PatternGrowth.Pieces)]
    [InlineData(PatternGrowth.Around)]
    public void APatternGrowsFromNothingToAllOfIt(PatternGrowth growth)
    {
        MixedPattern pattern = new(PatternForm.Honeycomb) { Growth = growth, Fill = 0.5f };

        float[] light = [.. ((float[])[0f, 0.3f, 0.6f, 1f]).Select(grown => PaintLight(pattern with { Grown = grown }))];

        Assert.Equal(0f, light[0], 0.01f);
        Assert.Equal(light.Order(), light);
        Assert.Equal(PaintLight(pattern), light[^1]);
        Assert.InRange(light[1], light[^1] * 0.02f, light[^1] * 0.8f);
    }

    /// <summary>
    /// On a ball, a way around it begins and ends at one line. When a pattern did not fit together there, that line would be a step from top to
    /// bottom, which is larger than those of the pattern itself.
    /// </summary>
    [Theory]
    [MemberData(nameof(Forms))]
    public void NoPatternHasASeamOnABall(PatternForm form)
    {
        const int Turns = 48;
        const int RowsFromMiddle = 12;
        const int ColumnsFromMiddle = 4;

        // With three quarters of a turn, that line looks at the viewer.
        const int TurnWithLine = Turns * 3 / 4;
        float largestAtLine = 0f;
        float largestElsewhere = 0f;

        for (int turn = 0; turn < Turns; turn++)
        {
            StartFrame(CameraView.Perspective);
            LookFrom(new Vector3(0f, 0f, 60f));
            Frame.Draw(Create(form) with { IsBall = true, Rotation = turn * MathF.Tau / Turns });
            Image picture = Draw();

            float step = Enumerable.Range(-ColumnsFromMiddle, ColumnsFromMiddle * 2).Max(x => FindStep(picture, x));

            if (Math.Abs(turn - TurnWithLine) <= 1)
            {
                largestAtLine = MathF.Max(largestAtLine, step);
            }
            else
            {
                largestElsewhere = MathF.Max(largestElsewhere, step);
            }
        }

        Assert.True(largestAtLine <= largestElsewhere + 0.01f, $"The step at the line is {largestAtLine}, and others are at most {largestElsewhere}.");

        static float FindStep(Image picture, int x)
        {
            return Enumerable.Range(-RowsFromMiddle, RowsFromMiddle * 2).Average(y => MathF.Abs(GetLight(picture, x, y) - GetLight(picture, x - 1, y)));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ARippleSpreadsFromWhereABallIsHit(bool isInSpace)
    {
        Image calm = DrawShield(default);

        foreach (Vector2 way in (Vector2[])[new(12f, 0f), new(-12f, 0f), new(0f, 12f), new(0f, -12f)])
        {
            PatternPainting shield = CreateShield();
            PatternHits hits = default;
            hits.Add(shield.FindHitPlace(new Vector3(way, isInSpace ? 16f : 0f), isFlatWorld: !isInSpace), 0.2f, isOnBall: true);

            Image hit = DrawShield(hits);

            // The middle of what changed lies where it was hit.
            Vector2 sum = Vector2.Zero;
            float weight = 0f;

            for (int index = 0; index < Size * Size; index++)
            {
                Vector2 place = new((index % Size) - Middle, (index / Size) - Middle);
                float change = MathF.Abs(GetLight(hit, (int)place.X, (int)place.Y) - GetLight(calm, (int)place.X, (int)place.Y));
                sum += place * change;
                weight += change;
            }

            Assert.True(weight > 1f, $"The ripple at {way} is not seen.");
            Assert.InRange(Vector2.Dot(sum / weight, Vector2.Normalize(way)), 5f, 20f);
        }

        PatternPainting CreateShield()
        {
            return Create(PatternForm.Honeycomb) with { IsBall = true, Heat = 0.5f, Brightness = 0.6f };
        }

        Image DrawShield(PatternHits hits)
        {
            StartFrame(isInSpace ? CameraView.Perspective : CameraView.Flat);

            if (isInSpace)
            {
                LookFrom(new Vector3(0f, 0f, 60f));
            }

            Frame.Draw(CreateShield() with { Hits = hits });
            return Draw();
        }
    }

    [Fact]
    public void ThereAreAtMostEightRipplesAndTheOldestGoesFirst()
    {
        PatternHits hits = default;

        for (int index = 0; index < 12; index++)
        {
            hits.Add(Vector3.UnitX, age: 1f - (index * 0.05f), isOnBall: true);
        }

        PatternHits expected = default;

        for (int index = 4; index < 12; index++)
        {
            expected.Add(Vector3.UnitX, age: 1f - (index * 0.05f), isOnBall: true);
        }

        Assert.Equal(Unpack(expected).Order(), Unpack(hits).Order());

        static uint[] Unpack(PatternHits hits)
        {
            (PackedFour first, PackedFour second) = hits.GetPacked();
            return [first.First, first.Second, first.Third, first.Fourth, second.First, second.Second, second.Third, second.Fourth];
        }
    }

    [Fact]
    public void AShieldGlowsWhereItMeetsTheGround()
    {
        Image without = DrawAtTheGround(groundGlow: 0f);
        Image with = DrawAtTheGround(groundGlow: 6f);

        float[] more = [.. Enumerable.Range(0, Middle).Select(x => GetLight(with, x, 0) - GetLight(without, x, 0))];
        Assert.True(more.Max() > 0.1f, string.Join(" ", more));
        Assert.InRange(Array.IndexOf(more, more.Max()), 14, 26);
        Assert.Equal(0f, more[0], 0.02f);

        Image DrawAtTheGround(float groundGlow)
        {
            StartFrame(CameraView.Perspective);
            LookFrom(new Vector3(0f, 0f, 60f));

            // A wall through the front half of the ball, so that the ball meets it in a circle around the middle of the picture.
            Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(0f, 0f, 4f), Scale = new Vector3(5f, 5f, 1f), Tint = CreateGray(0.1f) });
            Frame.Draw(Create(PatternForm.Honeycomb) with { IsBall = true, Color = CreateGray(0.3f), HotColor = Color.White, GroundGlow = groundGlow });
            return Draw();
        }
    }

    [Fact]
    public void ABandHasItsPatternAlongItsWay()
    {
        PatternPainting painting = Create(PatternForm.Pulses) with { Pattern = new MixedPattern(PatternForm.Pulses) { Repeat = 0.5f, RingWidth = 0.3f } };
        RibbonPoint[] way = [new(new Vector3(-28f, 0f, 0f), 12f, Color.White), new(new Vector3(28f, 0f, 0f), 12f, Color.White)];
        Image before = Draw();
        Frame.Draw(painting, way);

        Image after = Draw();

        float[] along = [.. Enumerable.Range(-24, 48).Select(x => GetLight(after, x, 3))];
        Assert.True(along.Max() - along.Min() > 0.05f);

        for (int index = 0; index < Size * Size; index++)
        {
            (int row, int column) = Math.DivRem(index, Size);

            if (MathF.Abs(row + 0.5f - Middle) > 7f || MathF.Abs(column + 0.5f - Middle) > 29f)
            {
                Assert.Equal(before.GetPixel(column, row), after.GetPixel(column, row));
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ATintStaysOnTheFigure(bool isMesh)
    {
        using Texture texture = Device.CreateTexture(TestImages.CreatePlain(12, 12, Color.White));
        SpriteSheet picture = new(texture, pixelsPerUnit: 1f);

        // The repeat counts in units of the world, and one unit is one pixel here.
        SilhouettePattern ice = new(new MixedPattern(PatternForm.Crystals) { Fill = 0.5f, Repeat = 0.3f }) { Center = Vector3.Zero, Reach = 6f };
        Silhouette look = new(new Color(0.3f, 0.6f, 1f)) { Pattern = ice };
        DrawFigure();
        Image before = Draw();

        if (isMesh)
        {
            Frame.Draw(look, new MeshInstance(Box, White.Texture));
        }
        else
        {
            Frame.Draw(look, new Sprite(picture));
        }

        Image after = Draw();

        AssertOnlyInside(before, after, half: 6.6f);

        // A pattern, and not only one color.
        Assert.InRange(Enumerable.Range(0, 100).Select(index => after.GetPixel(Middle - 5 + (index % 10), Middle - 5 + (index / 10))).Distinct().Count(), 6, 100);

        void DrawFigure()
        {
            if (isMesh)
            {
                Frame.Draw(new MeshInstance(Box, White.Texture) { Tint = Gray });
            }
            else
            {
                DrawSprite(Gray, Vector3.Zero, 12f);
            }
        }
    }

    /// <summary>A game that uses no pattern must be drawn as before, also after a frame that had some.</summary>
    [Fact]
    public void WhatHasNoPatternIsDrawnAsBefore()
    {
        DrawWorld();
        byte[] before = Draw().Pixels.ToArray();
        Frame.Draw(Create(PatternForm.Runes) with { Halo = 1f });
        Draw();
        StartFrame();
        DrawWorld();

        Assert.Equal(before, Draw().Pixels.ToArray());

        void DrawWorld()
        {
            DrawSprite(Orange, new Vector3(3f, 2f, 0f), 20f, layer: 1);
            Frame.Draw(new Painting(PaintingPattern.Cloud, new Vector2(30f)));
            Frame.Draw(new Silhouette(Red), new Sprite(White) { Size = new Vector2(8f) });
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PatternsMakeNoGarbage(bool hasBrightLight)
    {
        if (hasBrightLight)
        {
            Frame.UseBrightLight(new BrightLight());
        }

        long without = MeasureGarbage();
        RibbonPoint[] way = [new(new Vector3(-20f, 0f, 0f), 4f, Color.White), new(new Vector3(20f, 9f, 0f), 4f, Color.White)];

        foreach (PatternForm form in Enum.GetValues<PatternForm>())
        {
            Frame.Draw(Create(form) with { Halo = 0.5f });
            Frame.Draw(Create(form) with { IsBall = true });
            Frame.Draw(Create(form), way);
            Frame.Draw(new Silhouette(Red) { Pattern = new SilhouettePattern(new MixedPattern(form)) }, new Sprite(White) { Size = new Vector2(8f) });
        }

        Assert.Equal(without, MeasureGarbage());
    }

    [Fact]
    public void WrongNumbersAreFoundAtOnce()
    {
        PatternPainting good = Create(PatternForm.Clouds);
        Assert.ThrowsAny<ArgumentException>(() => Frame.Draw(good with { Size = new Vector2(-1f) }));
        Assert.ThrowsAny<ArgumentException>(() => Frame.Draw(good with { Position = new Vector3(float.NaN) }));
        Assert.ThrowsAny<ArgumentException>(() => Frame.Draw(good with { Heat = 1.1f }));
        Assert.ThrowsAny<ArgumentException>(() => Frame.Draw(good with { Pattern = good.Pattern with { Repeat = 0f } }));
        Assert.ThrowsAny<ArgumentException>(() => Frame.Draw(good with { Pattern = new MixedPattern((PatternForm)99) }));
        Assert.ThrowsAny<ArgumentException>(() => Frame.Draw(good with { Pattern = good.Pattern with { Mask = (PatternMask)PatternInstance.BandMask } }));
    }

    /// <summary>The shader reads 16 numbers of four bytes in each row, so nothing may move by even one byte.</summary>
    [Fact]
    public void AnInstanceIsLaidOutAsTheShaderReadsIt()
    {
        Assert.Equal(240, Marshal.SizeOf<PatternInstance>());
        Assert.Equal(192, (int)Marshal.OffsetOf<PatternInstance>(nameof(PatternInstance.Color)));
        Assert.Equal(208, (int)Marshal.OffsetOf<PatternInstance>(nameof(PatternInstance.FirstHits)));
        Assert.Equal(224, (int)Marshal.OffsetOf<PatternInstance>(nameof(PatternInstance.LastHits)));
    }

    private static PatternPainting Create(PatternForm form)
    {
        return new PatternPainting(new MixedPattern(form), new Vector2(PaintingSize)) { Seconds = 0.4f, Chance = 0.3f };
    }

    private float PaintLight(MixedPattern pattern)
    {
        StartFrame();
        float without = AddUpLight(Draw());
        Frame.Draw(new PatternPainting(pattern, new Vector2(PaintingSize)) { Seconds = 0.4f });
        return AddUpLight(Draw()) - without;
    }

    private void LookFrom(Vector3 eye)
    {
        Camera camera = new() { View = CameraView.Perspective };
        camera.LookFrom(eye, Vector3.Zero);
        Frame.UseCamera(camera);
    }

    private static void AssertOnlyInside(Image before, Image after, float half)
    {
        int painted = 0;

        for (int index = 0; index < Size * Size; index++)
        {
            (int y, int x) = Math.DivRem(index, Size);

            if (before.GetPixel(x, y) == after.GetPixel(x, y))
            {
                continue;
            }

            painted++;
            Assert.True(MathF.Abs(x + 0.5f - Middle) <= half && MathF.Abs(y + 0.5f - Middle) <= half, $"The pixel at ({x}, {y}) is painted, but it lies outside.");
        }

        Assert.True(painted > 10, $"Only {painted} pixels are painted.");
    }

    /// <summary>Gives how bright a pixel is, counted from the middle of the picture to the right and up.</summary>
    private static float GetLight(Image picture, int x, int y)
    {
        Color pixel = picture.GetPixel(Middle + x, Middle - 1 - y);
        return (pixel.Red + pixel.Green + pixel.Blue) / 3f;
    }

    private static float AddUpLight(Image picture)
    {
        return Enumerable.Range(0, Size * Size).Sum(index => GetLight(picture, (index % Size) - Middle, (index / Size) - Middle));
    }
}
