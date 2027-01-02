// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws raised metal, stone, gems and light with the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class ReliefDrawingTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    private static readonly ReliefLook Plate = new() { Shape = ReliefShape.Box, Material = ReliefMaterial.Paper };

    public static TheoryData<ReliefMaterial> Materials => [.. Enum.GetValues<ReliefMaterial>()];

    [Theory]
    [InlineData(ReliefShape.Box, true)]
    [InlineData(ReliefShape.Oval, false)]
    [InlineData(ReliefShape.Diamond, false)]
    [InlineData(ReliefShape.Hexagon, false)]
    public void AShapeCoversItsMiddleAndOnlyABoxItsCorners(ReliefShape shape, bool coversCorner)
    {
        Frame.Draw(new Relief(Plate with { Shape = shape }, new Vector2(40f)) { Color = Orange });
        Image picture = Draw();

        Assert.True(IsBright(picture.GetPixel(Middle, Middle)));
        Assert.Equal(coversCorner, IsBright(picture.GetPixel(Middle - 18, Middle - 18)));
        Assert.Equal(Color.Black, picture.GetPixel(3, 3));
    }

    [Fact]
    public void ABorderLeavesTheMiddleEmpty()
    {
        Frame.Draw(new Relief(Plate with { Border = 6f }, new Vector2(40f)) { Color = Orange });
        Image picture = Draw();

        Assert.True(IsBright(picture.GetPixel(Middle - 17, Middle)));
        Assert.Equal(Color.Black, picture.GetPixel(Middle, Middle));
    }

    [Theory]
    [MemberData(nameof(Materials))]
    public void EveryMaterialCanBeDrawnWithEveryPattern(ReliefMaterial material)
    {
        foreach (ReliefPattern pattern in Enum.GetValues<ReliefPattern>())
        {
            StartFrame();
            DrawSprite(Gray, new Vector3(0f, 0f, -1f), Size);
            Frame.Draw(new Relief(Plate with { Material = material, Pattern = pattern, Bevel = 3f, Foil = 0.5f }, new Vector2(40f)) { Color = Red, Seconds = 1f });
            Image picture = Draw();

            Assert.True(picture.GetPixel(Middle, Middle - 18) != Gray || picture.GetPixel(Middle, Middle) != picture.GetPixel(2, 2), $"{material} with {pattern} cannot be seen.");
        }
    }

    /// <summary>The upper edge is bright while the light is above, and the lower one when it is below.</summary>
    [Fact]
    public void TheLightComesFromItsPlace()
    {
        ReliefLook stone = new() { Shape = ReliefShape.Box, Material = ReliefMaterial.Stone, Bevel = 8f, Gloss = 0f };
        Assert.True(Compare(new Vector3(0f, 80f, 40f)) > 0f);
        Assert.True(Compare(new Vector3(0f, -80f, 40f)) < 0f);

        float Compare(Vector3 light)
        {
            StartFrame();
            Frame.Draw(new Relief(stone, new Vector2(48f)) { Color = Gray, LightPlace = light });
            Image picture = Draw();
            return picture.GetPixel(Middle, Middle - 20).Green - picture.GetPixel(Middle, Middle + 20).Green;
        }
    }

    [Fact]
    public void LightReachesBeyondItsLine()
    {
        ReliefLook light = new() { Shape = ReliefShape.Box, Material = ReliefMaterial.Light, Border = 2f, Reach = 10f };
        Frame.Draw(new Relief(light, new Vector2(30f)) { Color = Orange });
        Image picture = Draw();

        Assert.True(picture.GetPixel(Middle - 18, Middle).Red > 0.01f);
        Assert.True(picture.GetPixel(Middle - 14, Middle).Red > picture.GetPixel(Middle - 20, Middle).Red);
    }

    [Fact]
    public void AReliefFadesWithItsStrength()
    {
        Frame.Draw(new Relief(Plate, new Vector2(40f)) { Color = Orange, Strength = 0f });

        PictureAssert.AssertPlain(Color.Black, Draw());
    }

    /// <summary>Without BeginTogether, the nearer picture would cover the plate that was drawn after it.</summary>
    [Fact]
    public void WhatIsTogetherIsDrawnInItsOrder()
    {
        StartFrame(CameraView.Perspective);
        Frame.BeginTogether(Vector3.Zero);
        DrawSprite(Orange with { Alpha = 0.99f }, new Vector3(0f, 0f, 1f), 30f);
        Frame.Draw(new Relief(Plate with { Material = ReliefMaterial.Glass }, new Vector2(20f)) { Color = new Color(0f, 0f, 1f) });
        Frame.EndTogether();

        Color middle = Draw().GetPixel(Middle, Middle);
        Assert.True(middle.Blue > middle.Red, $"The middle is {middle}.");
    }

    [Fact]
    public void ForgottenOrDoubleTogetherIsExplained()
    {
        Frame.BeginTogether(Vector3.Zero);
        Assert.Throws<InvalidOperationException>(() => Frame.BeginTogether(Vector3.Zero));
        Assert.Throws<InvalidOperationException>(Frame.ThrowIfWrong);
        Frame.EndTogether();
        Assert.Throws<InvalidOperationException>(Frame.EndTogether);
    }

    [Fact]
    public void WrongReliefsAreExplained()
    {
        Assert.Throws<ArgumentException>(() => Frame.Draw(default(Relief)));
        Assert.Throws<ArgumentException>(() => Frame.Draw(new Relief(Plate with { Shape = ReliefShape.Sign }, Vector2.One)));
    }

    [Fact]
    public void ReliefsMakeNoGarbage()
    {
        long without = MeasureGarbage();

        for (int count = 0; count < 40; count++)
        {
            Frame.Draw(new Relief(Plate, new Vector2(10f)) { Position = new Vector3(count - 20f, 0f, 0f) });
        }

        Assert.Equal(without, MeasureGarbage());
    }

    private static bool IsBright(Color color)
    {
        return color.Red > 0.2f;
    }
}
