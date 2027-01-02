// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws letters that stay sharp, turned texts and lines around letters with the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class SharpTextDrawingTests : DrawingTest
{
    private readonly GameData data = GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "games", "Starter", "src", "data"));
    private readonly Font font;

    public SharpTextDrawingTests(GraphicsCard graphicsCard)
        : base(graphicsCard)
    {
        font = Font.LoadSharp(data, "fonts/plain.json", Device);
    }

    public override void Dispose()
    {
        font.Dispose();
        data.Dispose();
        base.Dispose();
    }

    [Fact]
    public void ASharpFontMeasuresLikeTheUsualOne()
    {
        using Font usual = Font.Load(data, "fonts/plain.json", graphics: null);

        foreach (string content in new[] { "Hello, world!", "10/10", "A longer text with many words" })
        {
            Vector2 expected = new Text(usual, content) { LineHeight = 12f }.Measure();
            Assert.Equal(expected, new Text(font, content) { LineHeight = 12f }.Measure());
        }
    }

    /// <summary>Between the letter and what is behind it are only few pixels, also when the letter is many times larger than in its picture.</summary>
    [Fact]
    public void AVeryLargeLetterHasASharpEdge()
    {
        Frame.Draw(new Text(font, "I") { LineHeight = 90f, Position = new Vector3(-10f, 45f, 0f), Turn = Quaternion.Identity });
        Image picture = Draw();

        int[] halfWay = [.. Enumerable.Range(0, Size).Where(x => picture.GetPixel(x, Middle).Red is > 0.1f and < 0.9f)];

        Assert.Contains(Enumerable.Range(0, Size), x => picture.GetPixel(x, Middle).Red > 0.95f);
        Assert.InRange(halfWay.Length, 0, 4);
    }

    [Fact]
    public void AnOutlineIsAroundTheLetters()
    {
        Text letter = new(font, "I") { LineHeight = 60f, Position = new Vector3(-8f, 30f, 0f), Turn = Quaternion.Identity };
        Frame.Draw(letter);
        int without = CountPixels(Draw(), IsRed);

        StartFrame();
        Frame.Draw(letter with { Outline = Red, OutlineWidth = 0.1f });
        Image picture = Draw();

        Assert.Equal(0, without);
        Assert.True(CountPixels(picture, IsRed) > 40);
        Assert.True(CountPixels(picture, color => color is { Red: > 0.95f, Green: > 0.95f }) > 40);
    }

    [Fact]
    public void ATurnedTextLiesAsItsTurnSays()
    {
        Text text = new(font, "MMMM") { LineHeight = 12f, Position = new Vector3(-20f, 6f, 0f), Turn = Quaternion.Identity };
        Frame.Draw(text);
        (int width, int height) = MeasureBright(Draw());
        Assert.True(width > height);

        StartFrame();
        Frame.Draw(text with { Position = new Vector3(-6f, -20f, 0f), Turn = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f) });
        (int turnedWidth, int turnedHeight) = MeasureBright(Draw());

        Assert.InRange(turnedHeight, width - 2, width + 2);
        Assert.InRange(turnedWidth, height - 2, height + 2);
    }

    [Fact]
    public void ATurnedTextMakesNoGarbage()
    {
        long without = MeasureGarbage();
        Frame.Draw(new Text(font, "12/20") { LineHeight = 20f, Turn = Quaternion.Identity, Outline = Red });

        Assert.Equal(without, MeasureGarbage());
    }

    private static bool IsRed(Color color)
    {
        return color is { Red: > 0.8f, Green: < 0.3f };
    }

    private static int CountPixels(Image picture, Func<Color, bool> isWanted)
    {
        return (from y in Enumerable.Range(0, Size) from x in Enumerable.Range(0, Size) where isWanted(picture.GetPixel(x, y)) select x).Count();
    }

    private static (int Width, int Height) MeasureBright(Image picture)
    {
        (int X, int Y)[] bright = [.. from y in Enumerable.Range(0, Size) from x in Enumerable.Range(0, Size) where picture.GetPixel(x, y).Red > 0.5f select (x, y)];
        Assert.NotEmpty(bright);
        return (bright.Max(pixel => pixel.X) - bright.Min(pixel => pixel.X), bright.Max(pixel => pixel.Y) - bright.Min(pixel => pixel.Y));
    }
}
