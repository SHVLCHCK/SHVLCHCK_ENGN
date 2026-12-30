// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using static Shvlchck.Graphics.Tests.PictureAssert;

namespace Shvlchck.Graphics.Tests;

/// <summary>Blurs what is far away with the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class BackgroundBlurDrawingTests : DrawingTest
{
    private const float Far = -200f;

    private readonly BackgroundBlur blur;

    public BackgroundBlurDrawingTests(GraphicsCard graphicsCard)
        : base(graphicsCard)
    {
        // One percent farther than everything at Z 0, so that this stays sharp.
        Camera camera = new() { ViewHeight = Size, View = CameraView.Perspective };
        blur = new BackgroundBlur { SharpUntil = camera.GetDistance(Vector3.Zero, new ScreenSize(Size, Size)) * 1.01f, Strength = 1f };
        StartFrame(CameraView.Perspective);
    }

    public static TheoryData<bool, bool> Kinds => new() { { false, false }, { true, false }, { false, true }, { true, true } };

    [Theory]
    [MemberData(nameof(Kinds))]
    public void WhatIsNearStaysSharpAndDoesNotGetIntoTheBlur(bool hasSmoothEdges, bool isBright)
    {
        // A white square in front of a black wall that is far away.
        DrawSprite(Color.Black, new Vector3(0f, 0f, Far), 2000f);
        DrawSprite(CreateGray(0.7f), Vector3.Zero, 20f);
        UseBlur(isBright);

        Image picture = Draw(hasSmoothEdges);

        AssertColor(CreateGray(0.7f), picture, Middle, Middle);
        AssertColor(CreateGray(0.7f), picture, Middle + 8, Middle);
        AssertColor(Color.Black, picture, Middle + 11, Middle);
        AssertColor(Color.Black, picture, Middle, Middle - 12);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void WhatIsFarAwayGetsSoft(bool hasSmoothEdges, bool isBright)
    {
        DrawWallsWithAnEdge(Far);
        UseBlur(isBright);

        Image picture = Draw(hasSmoothEdges);

        AssertColor(Color.Black, picture, 4, Middle);
        AssertColor(CreateGray(0.7f), picture, Size - 5, Middle);
        float middle = picture.GetPixel(Middle, Middle).Red;
        Assert.InRange(middle, 0.2f, 0.65f);
        Assert.InRange(picture.GetPixel(Middle - 1, Middle).Red, 0.15f, middle);
    }

    [Fact]
    public void NoBlurAndAFlatCameraChangeNothing()
    {
        DrawWallsWithAnEdge(Far);
        byte[] without = Draw().Pixels.ToArray();
        blur.Strength = 0f;
        Frame.UseBackgroundBlur(blur);
        Assert.Equal(without, Draw().Pixels.ToArray());

        StartFrame();
        DrawWallsWithAnEdge(Far);
        without = Draw().Pixels.ToArray();
        blur.Strength = 1f;
        Frame.UseBackgroundBlur(blur);
        Assert.Equal(without, Draw().Pixels.ToArray());
    }

    [Fact]
    public void FartherThingsAreSofter()
    {
        blur.SharpUntil *= 2f;
        int near = CountMixedPixels(-1.2f * blur.SharpUntil);
        int far = CountMixedPixels(-12f * blur.SharpUntil);

        Assert.True(far > near, $"There are {near} mixed pixels near and {far} far away.");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhatShinesIsBlurredTooAndKeepsItsLight(bool isBright)
    {
        // Were only the world blurred, the soft edge of the light would be dark.
        DrawSprite(CreateGray(0.7f), new Vector3(0f, 0f, Far), 100f, new Glow(1f));
        UseBlur(isBright);
        byte[] byDay = Draw().Pixels.ToArray();
        Frame.UseEffects(new WorldEffects { LightColor = Color.Black });

        byte[] byNight = Draw().Pixels.ToArray();

        for (int index = 0; index < byDay.Length; index++)
        {
            Assert.InRange(byNight[index], byDay[index] - 2, byDay[index] + 2);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThePictureCanChangeItsSize(bool hasSmoothEdges)
    {
        AssertThePictureCanChangeItsSize(hasSmoothEdges, () =>
        {
            Frame.UseCamera(new Camera { ViewHeight = Size, View = CameraView.Perspective });
            DrawWallsWithAnEdge(Far);
            DrawSprite(Orange, Vector3.Zero, 20f, new Glow(1f));
            UseBlur(isBright: false);
        });
    }

    [Fact]
    public void BlurMakesNoGarbage()
    {
        DrawWallsWithAnEdge(Far);
        long without = MeasureGarbage();
        UseBlur(isBright: true);

        Assert.Equal(without, MeasureGarbage());
    }

    private void UseBlur(bool isBright)
    {
        Frame.UseBackgroundBlur(blur);

        if (isBright)
        {
            // With this, colors stay the same as without bright light.
            Frame.UseBrightLight(new BrightLight { WhiteFrom = 1f, GlareStrength = 0f });
        }
    }

    /// <summary>The left half of the picture is black, and the right half is gray.</summary>
    private void DrawWallsWithAnEdge(float z)
    {
        const float Width = 100000f;
        DrawSprite(Color.Black, new Vector3(-Width / 2f, 0f, z), Width);
        DrawSprite(CreateGray(0.7f), new Vector3(Width / 2f, 0f, z), Width);
    }

    private int CountMixedPixels(float z)
    {
        StartFrame(CameraView.Perspective);
        DrawWallsWithAnEdge(z);
        UseBlur(isBright: false);
        Image picture = Draw();
        int count = 0;

        for (int x = 0; x < Size; x++)
        {
            count += picture.GetPixel(x, Middle).Red is > 0.02f and < 0.68f ? 1 : 0;
        }

        return count;
    }
}
