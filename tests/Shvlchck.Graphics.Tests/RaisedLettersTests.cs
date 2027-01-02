// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Graphics.Tests;

/// <summary>Large words whose letters come from outlines, with the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class RaisedLettersTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    /// <summary>A full block, and one with a hole. A small letter of a block exists too.</summary>
    private const string Usual = """
        {
          "I": { "width": 50, "shapes": ["M 0 0 H 50 V 100 H 0 Z"] },
          "O": { "width": 100, "shapes": ["M 0 0 H 100 V 100 H 0 Z"], "holes": ["M 25 25 H 75 V 75 H 25 Z"] },
          "i": { "width": 20, "shapes": ["M 0 50 H 20 V 100 H 0 Z"] }
        }
        """;

    private static readonly RaisedWords Paper = new()
    {
        Gap = 10f,
        SmallShare = 0.5f,
        Parts = [new RaisedPart { Look = new ReliefLook { Shape = ReliefShape.Sign, Material = ReliefMaterial.Paper }, Color = Orange }],
    };

    private readonly TemporaryFolder folder = new();

    public override void Dispose()
    {
        folder.Dispose();
        base.Dispose();
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((RaisedLettersFile.Format.CreateSchema(), "schemas/raised-letters.schema.json"));
    }

    [Theory]
    [InlineData("", 0f)]
    [InlineData("I", 25f)]
    [InlineData("IO", 80f)]
    [InlineData("I O", 100f)]
    [InlineData("o", 25f)]
    [InlineData("i", 10f)]
    public void AWordIsAsWideAsItsLettersAndGaps(string text, float expected)
    {
        using RaisedLetters letters = Load();

        Assert.Equal(expected, letters.MeasureWidth(text, Paper, height: 50f), 0.001f);
    }

    [Theory]
    [InlineData(TextAlignment.Left, 10)]
    [InlineData(TextAlignment.Center, 20)]
    [InlineData(TextAlignment.Right, 30)]
    public void AWordBeginsWhereItsAlignmentSays(TextAlignment alignment, int place)
    {
        using RaisedLetters letters = Load(Device);

        letters.DrawOnScreen(Frame, "I", Paper, new Vector2(place, 10f), height: 40f, alignment);
        Image picture = Draw();

        AssertIsLetter(picture, 12, 12);
        AssertIsLetter(picture, 28, 48);
        PictureAssert.AssertColor(Color.Black, picture, 7, 30);
        PictureAssert.AssertColor(Color.Black, picture, 33, 30);
        PictureAssert.AssertColor(Color.Black, picture, 20, 54);
    }

    [Fact]
    public void ASmallLetterStandsOnTheSameLine()
    {
        using RaisedLetters letters = Load(Device);

        letters.DrawOnScreen(Frame, "o", Paper, new Vector2(10f, 10f), height: 40f, TextAlignment.Left);
        Image picture = Draw();

        AssertIsLetter(picture, 12, 47);
        PictureAssert.AssertColor(Color.Black, picture, 20, 40);
        PictureAssert.AssertColor(Color.Black, picture, 12, 25);
    }

    [Fact]
    public void AMissingLetterIsExplained()
    {
        using RaisedLetters letters = Load();

        Assert.True(letters.CanWrite("I oi"));
        Assert.False(letters.CanWrite("IX"));
        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => letters.MeasureWidth("IX", Paper, height: 10f));
        Assert.Equal(GraphicsErrorCodes.WrongSign, mistake.Code);
        Assert.Contains("'X'", mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ANameOfSeveralLettersIsExplained()
    {
        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => Load(letters: Usual.Replace("\"O\"", "\"OO\"", StringComparison.Ordinal)));

        Assert.Contains("'OO' is not one letter", mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void WordsMakeNoGarbage()
    {
        using RaisedLetters letters = Load(Device);
        long without = MeasureGarbage();
        StartFrame();
        letters.DrawOnScreen(Frame, "IOI O", Paper, new Vector2(32f, 10f), height: 20f);

        Assert.Equal(without, MeasureGarbage());
        StartFrame();
        long before = GC.GetAllocatedBytesForCurrentThread();
        letters.DrawOnScreen(Frame, "IOI O", Paper, new Vector2(32f, 10f), height: 20f);
        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static void AssertIsLetter(Image picture, int x, int y)
    {
        Assert.True(picture.GetPixel(x, y).Red > 0.3f, $"There is no letter at ({x}, {y}).");
    }

    private RaisedLetters Load(GraphicsDevice? graphics = null, string letters = Usual)
    {
        File.WriteAllText(folder.PathTo("letters.json"), $$"""{ "formatVersion": 1, "wordGap": 30, "letters": {{letters}} }""");
        using GameData data = GameData.OpenFolder(folder.FullPath);
        return RaisedLetters.Load(data, "letters.json", graphics);
    }
}
