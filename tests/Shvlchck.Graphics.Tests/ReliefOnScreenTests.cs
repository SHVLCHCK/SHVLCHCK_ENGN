// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Tests;

/// <summary>Raised things on the screen, for menus, and the parts that data files make them of.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class ReliefOnScreenTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    private static readonly ReliefLook Plate = new() { Shape = ReliefShape.Box, Material = ReliefMaterial.Paper };

    /// <summary>No camera changes its place, and nothing of the world covers it.</summary>
    [Fact]
    public void ItsPlaceIsInPixelsFromTheUpperLeftCorner()
    {
        Frame.UseCamera(new Camera { ViewHeight = 7f, Target = new Vector3(100f, 50f, 0f) });
        Frame.DrawOnScreen(new Relief(Plate, new Vector2(20f, 10f)) { Color = Orange, Position = new Vector3(20f, 12f, 0f) });
        Image picture = Draw();

        Assert.True(picture.GetPixel(12, 9).Red > 0.3f);
        Assert.True(picture.GetPixel(28, 15).Red > 0.3f);
        PictureAssert.AssertColor(Color.Black, picture, 20, 20);
        PictureAssert.AssertColor(Color.Black, picture, 33, 12);
        PictureAssert.AssertColor(Color.Black, picture, 20, 52);
    }

    [Fact]
    public void ThingsOnTheScreenKeepTheirOrder()
    {
        Frame.DrawOnScreen(new Relief(Plate, new Vector2(40f)) { Color = Orange, Position = new Vector3(32f, 32f, 0f) });
        Frame.DrawOnScreen(new Sprite(White) { Position = new Vector3(32f, 32f, 0f), Size = new Vector2(10f), Tint = new Color(0f, 0f, 1f) });
        Image picture = Draw();

        PictureAssert.AssertColor(new Color(0f, 0f, 1f), picture, Middle, Middle);
        Assert.True(picture.GetPixel(16, 16).Red > 0.3f);
    }

    /// <summary>The corners and edges of a button are as many times larger as the button is.</summary>
    [Fact]
    public void APartGrowsWithItsMarginAndScale()
    {
        RaisedPart part = new() { Look = Plate, Color = Orange, Margin = 3f };

        Relief relief = part.CreateRelief(new Vector2(20f, 10f), scale: 2f);

        Assert.Equal(new Vector2(52f, 32f), relief.Size);
        Assert.Equal(2f, relief.Scale);
        Assert.Equal((Orange, Color.Black, Color.White), (relief.Color, relief.SecondColor, relief.GlowColor));
        Assert.Equal(Vector2.Zero, (part with { Margin = -50f }).CreateRelief(new Vector2(20f, 10f)).Size);
    }
}
