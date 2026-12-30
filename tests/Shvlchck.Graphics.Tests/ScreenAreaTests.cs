// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>Rectangles on the screen, and what is drawn only inside of one.</summary>
public sealed class ScreenAreaTests
{
    [Fact]
    public void SidesAndSizesBelongTogether()
    {
        ScreenArea area = ScreenArea.FromSides(10f, 20f, 50f, 100f);

        Assert.Equal(new ScreenArea(10f, 20f, 40f, 80f), area);
        Assert.Equal((50f, 100f), (area.Right, area.Bottom));
        Assert.Equal(new Vector2(30f, 60f), area.Center);
        Assert.False(area.IsEmpty);
    }

    [Theory]
    [InlineData(10f, 20f, true)]
    [InlineData(49.9f, 99.9f, true)]
    [InlineData(50f, 50f, false)]
    [InlineData(30f, 100f, false)]
    public void TheRightAndTheBottomBelongToTheNextArea(float x, float y, bool isInside)
    {
        Assert.Equal(isInside, new ScreenArea(10f, 20f, 40f, 80f).Contains(new Vector2(x, y)));
    }

    [Fact]
    public void AreasThatDoNotTouchHaveNothingInCommon()
    {
        ScreenArea area = new(0f, 0f, 10f, 10f);

        Assert.Equal(new ScreenArea(5f, 6f, 5f, 4f), area.Intersect(new ScreenArea(5f, 6f, 100f, 100f)));
        Assert.True(area.Intersect(new ScreenArea(20f, 0f, 5f, 5f)).IsEmpty);
        Assert.True(area.Shrink(5f).IsEmpty);
        Assert.Equal(new ScreenArea(-1f, -1f, 12f, 12f), area.Shrink(-1f));
    }

    [Fact]
    public void ASpriteIsCutOffAtTheArea()
    {
        Frame frame = FakeGraphics.CreateFrame();
        Sprite sprite = new(FakeGraphics.CreateSheet()) { Position = new Vector3(50f, 50f, 0f), Size = new Vector2(40f, 40f) };

        frame.DrawOnScreen(sprite, new ScreenArea(0f, 0f, 1000f, 1000f));
        frame.DrawOnScreen(sprite, new ScreenArea(40f, 0f, 100f, 60f));
        frame.DrawOnScreen(sprite, new ScreenArea(70f, 0f, 100f, 100f));

        SpriteInstance[] drawn = frame.ScreenDrawList.Sprites.ToArray();
        Assert.Equal(2, drawn.Length);
        Assert.Equal(new Vector2(40f, 40f), drawn[0].Size);
        Assert.Equal(new Vector4(0f, 0f, 1f, 1f), drawn[0].TextureArea);

        // From 40 to 70 and from 30 to 60. The list keeps Y pointing up.
        Assert.Equal(new Vector3(55f, -45f, 0f), drawn[1].Center);
        Assert.Equal(new Vector2(30f, 30f), drawn[1].Size);
        Assert.Equal(new Vector4(0.25f, 0f, 1f, 0.75f), drawn[1].TextureArea);
    }

    [Fact]
    public void ATurnedSpriteCannotBeCutOff()
    {
        Frame frame = FakeGraphics.CreateFrame();
        Sprite sprite = new(FakeGraphics.CreateSheet()) { Rotation = 1f };

        Assert.Throws<ArgumentException>(() => frame.DrawOnScreen(sprite, new ScreenArea(0f, 0f, 10f, 10f)));
    }

    [Fact]
    public void LinesOutsideTheAreaOfATextAreNotDrawn()
    {
        Font font = TestFonts.Create(
            new SpriteSheet(FakeGraphics.CreateTexture(TestFonts.PictureWidth, TestFonts.PictureHeight), pixelsPerUnit: 1f));
        Text text = new(font, "a\na\na\na") { LineHeight = 20f };
        Frame frame = FakeGraphics.CreateFrame();

        frame.DrawOnScreen(text with { Clip = new ScreenArea(0f, 20f, 100f, 30f) });

        SpriteInstance[] drawn = frame.ScreenDrawList.Sprites.ToArray();
        Assert.Equal(2, drawn.Length);
        Assert.All(drawn, sprite => Assert.InRange(-sprite.Center.Y, 20f, 50f));
    }
}
