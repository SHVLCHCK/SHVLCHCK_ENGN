// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using static Shvlchck.Graphics.Tests.PictureAssert;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws light that is brighter than white with the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class BrightLightDrawingTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    private readonly WorldEffects dark = new() { LightColor = Color.Black };
    private readonly BrightLight noGlare = new() { GlareStrength = 0f };

    [Theory]
    [InlineData(6f, 203)]
    [InlineData(1f, 255)]
    public void AColorOfAFileStaysAsItIsUpToTheLimit(float whiteFrom, int highestExactStep)
    {
        using Texture steps = Device.CreateTexture(CreateGraySteps(), TextureFilter.Pixelated);
        Frame.Draw(new Sprite(new SpriteSheet(steps, pixelsPerUnit: 1f)));
        noGlare.WhiteFrom = whiteFrom;
        Frame.UseBrightLight(noGlare);

        Image picture = Draw();

        for (int step = 0; step < 256; step++)
        {
            int shown = (int)MathF.Round(picture.GetPixel(Middle - 2 + (step % 4), step / 4).Red * 255f);
            Assert.InRange(shown, step <= highestExactStep ? step : highestExactStep, step);
        }
    }

    /// <summary>The numbers were calculated by hand from the curve in ScreenLight.hlsli.</summary>
    [Theory]
    [InlineData(1f, 238)]
    [InlineData(2f, 254)]
    [InlineData(6f, 255)]
    public void SomethingWhiteIsShownAsBrightAsTheCurveSays(float brightness, int expected)
    {
        DrawSprite(Color.White, Vector3.Zero, Size, new Glow(brightness));
        Frame.UseBrightLight(noGlare);

        AssertPlain(CreateGray(expected / 255f), Draw());
    }

    /// <summary>Hot metal goes from red over orange to white, and never gets pink. The numbers were calculated by hand.</summary>
    [Theory]
    [InlineData(0f, 0f, 15, 15)]
    [InlineData(0.2f, 0.05f, 152, 96)]
    public void TheWeakPartsOfABrightColorCatchUpSlowly(float green, float blue, int shownGreen, int shownBlue)
    {
        Frame.UseBrightLight(noGlare);
        DrawSprite(new Color(1f, FromLinear(green), FromLinear(blue)), Vector3.Zero, Size, new Glow(5f));

        AssertPlain(new Color(1f, shownGreen / 255f, shownBlue / 255f), Draw());
    }

    [Fact]
    public void AVeryBrightColorTurnsWhite()
    {
        Frame.UseBrightLight(noGlare);
        DrawSprite(Red, Vector3.Zero, Size, new Glow(200f));

        AssertPlain(Color.White, Draw());
    }

    [Theory]
    [InlineData(0.5f)]
    [InlineData(2f)]
    public void TheBrightnessChangesTheLightAndNotTheNumberOfAColor(float brightness)
    {
        Frame.Clear(Gray);
        noGlare.Brightness = brightness;
        Frame.UseBrightLight(noGlare);

        AssertPlain(CreateGray(FromLinear(ToLinear(0.5f) * brightness)), Draw());
    }

    [Fact]
    public void LampsCanMakeSomethingBrighterThanItsFile()
    {
        Frame.Clear(new Color(0.2f, 0.3f, 0.1f));
        Frame.UseEffects(dark);
        Frame.Draw(new Lamp(10000f) { Strength = 3f });
        Frame.Draw(new Lamp(10000f) { Strength = 2f });
        Frame.UseBrightLight(noGlare);

        AssertPlain(
            new Color(FromLinear(ToLinear(0.2f) * 5f), FromLinear(ToLinear(0.3f) * 5f), FromLinear(ToLinear(0.1f) * 5f)), Draw());
    }

    [Fact]
    public void SeeThroughThingsMixAsLight()
    {
        DrawSprite(Color.White with { Alpha = 0.5f }, Vector3.Zero, Size);
        Frame.UseBrightLight(noGlare);

        AssertPlain(CreateGray(FromLinear(0.5f)), Draw());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhatIsOnTheScreenOrAboveTheEffectsKeepsItsExactColor(bool hasSmoothEdges)
    {
        DrawSprite(Color.White, new Vector3(0f, 0f, 0f), 60f, new Glow(50f));
        DrawSprite(Orange, new Vector3(10f, 0f, 0f), 8f, layer: 2);
        Frame.DrawOnScreen(new Sprite(White) { Position = new Vector3(8f, 8f, 0f), Size = new Vector2(8f), Tint = Color.White });
        Frame.DrawOnScreen(new Sprite(White) { Position = new Vector3(20f, 8f, 0f), Size = new Vector2(8f), Tint = Orange });
        Frame.UseEffects(new WorldEffects { LastLayer = 1 });
        Frame.UseBrightLight(new BrightLight { Brightness = 0.3f });

        Image picture = Draw(hasSmoothEdges);

        AssertColor(Orange, picture, Middle + 10, Middle);
        AssertColor(Color.White, picture, 8, 8);
        AssertColor(Orange, picture, 20, 8);
    }

    [Theory]
    [InlineData(CameraView.Flat, false)]
    [InlineData(CameraView.Perspective, true)]
    public void AMeshGivesOffLightByItself(CameraView view, bool hasSmoothEdges)
    {
        StartFrame(view);
        MeshInstance box = new(Box, White.Texture) { Tint = new Color(0.5f, 0.2f, 0.1f) };
        Frame.UseEffects(dark);
        Frame.UseBrightLight(noGlare);

        Frame.Draw(box with { OwnLight = 0f });
        AssertColor(Color.Black, Draw(hasSmoothEdges), Middle, Middle);

        Frame.Draw(box with { OwnLight = 2f, Layer = 1 });
        AssertColor(
            new Color(FromLinear(ToLinear(0.5f) * 2f), FromLinear(ToLinear(0.2f) * 2f), FromLinear(ToLinear(0.1f) * 2f)),
            Draw(hasSmoothEdges),
            Middle,
            Middle);
    }

    [Fact]
    public void WithoutBrightLightNothingIsBrighterThanItsFile()
    {
        StartFrame();
        DrawSprite(Orange, new Vector3(-15f, 0f, 0f), 10f, new Glow(1f));
        Frame.UseEffects(dark);
        byte[] expected = Draw().Pixels.ToArray();

        StartFrame();
        DrawSprite(Orange, new Vector3(-15f, 0f, 0f), 10f, new Glow(7f));
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(15f, 0f, 0f), OwnLight = 7f });
        Frame.UseEffects(dark);
        Assert.Equal(expected, Draw().Pixels.ToArray());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnlyVeryBrightThingsGlare(bool hasSmoothEdges)
    {
        Frame.UseBrightLight(new BrightLight { GlareStrength = 0.5f });
        DrawSprite(Color.White, Vector3.Zero, 8f, new Glow(1f));
        AssertColor(Color.Black, Draw(hasSmoothEdges), Middle + 10, Middle);

        DrawSprite(Color.White, Vector3.Zero, 8f, new Glow(30f));
        Image picture = Draw(hasSmoothEdges);

        float near = picture.GetPixel(Middle + 6, Middle).Red;
        float far = picture.GetPixel(Middle + 20, Middle).Red;
        Assert.True(near > far && far > 0.1f, $"The glare is {near} near and {far} far away.");
        Assert.Equal(near, picture.GetPixel(Middle - 7, Middle).Red, 0.04f);
        Assert.Equal(near, picture.GetPixel(Middle, Middle - 7).Red, 0.04f);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheSunStandsWhereTheLightComesFromAndCanBeCovered(bool hasSmoothEdges)
    {
        // The camera looks along the negative Z, so light that comes toward it has its sun in the middle.
        StartFrame(CameraView.Perspective);
        Color blue = new(0.1f, 0.2f, 0.4f);
        Frame.UseSky(new Sky { TopColor = blue, HorizonColor = blue });
        Frame.UseLight(new Light { Direction = new Vector3(0f, 0f, 1f) });
        noGlare.SunBrightness = 50f;
        noGlare.SunDegrees = 8f;
        Frame.UseBrightLight(noGlare);

        Image picture = Draw(hasSmoothEdges);
        AssertColor(Color.White, picture, Middle, Middle);
        AssertColor(blue, picture, Middle + 20, Middle);

        noGlare.GlareStrength = 0.5f;
        Frame.UseBrightLight(noGlare);
        Assert.True(Draw(hasSmoothEdges).GetPixel(Middle + 20, Middle).Red > 0.2f);

        Frame.Draw(new MeshInstance(Box, White.Texture) { Tint = Color.Black, IsLit = false, Scale = new Vector3(2f) });
        AssertColor(blue, Draw(hasSmoothEdges), Middle + 20, Middle);
    }

    [Fact]
    public void EyesGetUsedToTheDarkSlowlyAndToANewPlaceAtOnce()
    {
        const int StepsPerSecond = 60;
        EyeAdaptation eyes = new(StepsPerSecond) { SecondsToDark = 2f };
        noGlare.Eyes = eyes;

        float day = DrawWithEyes(Gray);
        eyes.Step();
        float atFirst = DrawWithEyes(CreateGray(0.1f));
        Wait(eyes, StepsPerSecond);
        float later = DrawWithEyes(CreateGray(0.1f));
        Wait(eyes, 20 * StepsPerSecond);
        float inTheEnd = DrawWithEyes(CreateGray(0.1f));
        eyes.AdaptAtOnce();
        float atOnce = DrawWithEyes(CreateGray(0.1f));

        Assert.Equal(0.5f, day, 0.05f);
        Assert.Equal(0.1f, atFirst, 0.02f);
        Assert.True(later > atFirst + 0.03f && inTheEnd > later + 0.03f, $"{atFirst}, {later}, {inTheEnd}");
        Assert.Equal(inTheEnd, atOnce, 0.01f);
    }

    [Fact]
    public void TwoViewsHaveEyesOfTheirOwn()
    {
        EyeAdaptation inTheDark = new(60);
        EyeAdaptation outside = new(60);
        noGlare.Eyes = inTheDark;
        float dim = DrawWithEyes(CreateGray(0.1f));
        noGlare.Eyes = outside;
        DrawWithEyes(Color.White);
        noGlare.Eyes = inTheDark;

        Assert.Equal(dim, DrawWithEyes(CreateGray(0.1f)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThePictureCanChangeItsSize(bool hasSmoothEdges)
    {
        AssertThePictureCanChangeItsSize(hasSmoothEdges, DrawBrightWorld);
    }

    [Fact]
    public void BrightLightMakesNoGarbage()
    {
        DrawSprite(Orange, Vector3.Zero, 10f);
        long without = MeasureGarbage();
        DrawBrightWorld();
        noGlare.Eyes = new EyeAdaptation(60);
        noGlare.GlareStrength = 0.2f;
        Frame.UseBrightLight(noGlare);

        Assert.Equal(without, MeasureGarbage());
    }

    [Fact]
    public void ALaterFrameWithoutBrightLightLooksAsIfThereWasNone()
    {
        DrawSprite(Color.White, Vector3.Zero, 20f);
        byte[] before = Draw().Pixels.ToArray();
        Frame.UseBrightLight(noGlare);
        Assert.NotEqual(before, Draw().Pixels.ToArray());

        StartFrame();
        DrawSprite(Color.White, Vector3.Zero, 20f);
        Assert.Equal(before, Draw().Pixels.ToArray());
    }

    /// <summary>Makes a picture of 4 by 64 pixels with every gray that a file can have.</summary>
    private static Image CreateGraySteps()
    {
        Image steps = new(4, Size);

        for (int step = 0; step < 256; step++)
        {
            steps.SetPixel(step % 4, step / 4, CreateGray(step / 255f));
        }

        return steps;
    }

    private static void Wait(EyeAdaptation eyes, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            eyes.Step();
        }
    }

    private float DrawWithEyes(Color world)
    {
        StartFrame();
        Frame.Clear(world);
        Frame.UseBrightLight(noGlare);
        return Draw().GetPixel(Middle, Middle).Red;
    }

    private void DrawBrightWorld()
    {
        Frame.UseCamera(new Camera { ViewHeight = Size, View = CameraView.Perspective });
        Frame.UseSky(new Sky());
        Frame.UseLight(new Light());
        Frame.UseHaze(new Haze());
        DrawSprite(Orange, Vector3.Zero, 10f, new Glow(20f, 1f));
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(15f, 0f, 0f), OwnLight = 3f });
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = new Vector3(-15f, 0f, 0f), Tint = Red with { Alpha = 0.5f } });
        Frame.UseEffects(new WorldEffects());
        Frame.UseBrightLight(new BrightLight { SunBrightness = 30f });
    }
}
