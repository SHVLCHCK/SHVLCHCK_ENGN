// 261228_code
// 261228_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Graphics.Fonts;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Graphics.Tests;

/// <summary>Uses the font of SFXEDTR, because a real file has everything that such files can have.</summary>
public sealed class TrueTypeFontTests : IDisposable
{
    private const string Name = "roboto-regular.ttf";

    private static readonly byte[] FileContents = File.ReadAllBytes(
        Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data/fonts", Name));

    private readonly TemporaryFolder folder = new();
    private readonly GameData data;

    public TrueTypeFontTests()
    {
        File.WriteAllBytes(folder.PathTo(Name), FileContents);
        data = GameData.OpenFolder(folder.FullPath);
    }

    public void Dispose()
    {
        data.Dispose();
        folder.Dispose();
    }

    [Theory]
    [InlineData(14)]
    [InlineData(18)]
    [InlineData(27)]
    [InlineData(36)]
    public void EveryLetterOfEuropeHasAShape(int lineHeight)
    {
        using Font font = Font.LoadTrueType(data, Name, lineHeight, graphics: null);

        Assert.Equal(lineHeight, font.LineHeight);
        Assert.True(font.CanDraw("Größe für Zoë, déjà vu, señor, Łódź, Ελλάδα, Привет – “100 %” €"));
        Assert.True(font.MeasureWidth("mmm", lineHeight) > font.MeasureWidth("iii", lineHeight));
        Assert.Equal(font.MeasureWidth("ab", lineHeight), new Text(font, "ab") { LineHeight = lineHeight }.Measure().X);
    }

    /// <summary>Then a letter looks the same at every place in a line, and is as sharp as it can be.</summary>
    [Fact]
    public void EveryLetterIsAWholeNumberOfPixelsWide()
    {
        using Font font = Font.LoadTrueType(data, Name, 18, graphics: null);

        foreach (char letter in "abcdefghijklmnopqrstuvwxyzäéß0123456789")
        {
            float width = font.MeasureWidth([letter], 18f);
            Assert.Equal(MathF.Round(width), width);
        }
    }

    [Fact]
    public void ACharacterWithoutAShapeIsABoxAndNoMistake()
    {
        using Font font = Font.LoadTrueType(data, Name, 18, graphics: null);

        Assert.False(font.CanDraw("🙂"));
        Assert.True(font.MeasureWidth("🙂", 18f) > 0f);
    }

    [Fact]
    public void ALetterIsPaintedWithSoftEdges()
    {
        PaintedFont painted = TrueTypePainter.Paint(new TrueTypeFont(FileContents), 36);
        FontCharacter letter = painted.Characters[new System.Text.Rune('O')];
        List<byte> middleRow = [];

        for (int x = 0; x < letter.Width; x++)
        {
            middleRow.Add(painted.Picture.Pixels[(((((int)(letter.Y + (letter.Height / 2))) * painted.Picture.Width) + (int)letter.X + x) * 4) + 3]);
        }

        // An O is solid at both sides and has a hole in the middle.
        Assert.Contains((byte)255, middleRow[..(middleRow.Count / 2)]);
        Assert.Contains((byte)255, middleRow[(middleRow.Count / 2)..]);
        Assert.Equal(0, middleRow[middleRow.Count / 2]);
        Assert.Contains(middleRow, alpha => alpha is > 0 and < 255);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(100)]
    [InlineData(5000)]
    [InlineData(60000)]
    public void AFileThatEndsTooEarlyIsExplained(int length)
    {
        ShvlchckException error = Assert.Throws<ShvlchckException>(() => Load(FileContents[..length]));

        Assert.Equal(GraphicsErrorCodes.WrongFont, error.Code);
        Assert.Contains("other.ttf", error.Message);
    }

    /// <summary>A damaged file must end in a clear message, never in an endless loop or another kind of error.</summary>
    [Fact]
    public void ADamagedFileNeverDoesAnythingElse()
    {
        Random random = new(Seed: 3);

        for (int attempt = 0; attempt < 12; attempt++)
        {
            byte[] damaged = [.. FileContents];

            for (int change = 0; change < 200; change++)
            {
                damaged[random.Next(damaged.Length)] = (byte)random.Next(256);
            }

            try
            {
                Load(damaged);
            }
            catch (ShvlchckException error)
            {
                Assert.Equal(GraphicsErrorCodes.WrongFont, error.Code);
            }
        }
    }

    [Theory]
    [InlineData(3)]
    [InlineData(401)]
    public void ALineHeightOutsideTheLimitsIsRefused(int lineHeight)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Font.LoadTrueType(data, Name, lineHeight, graphics: null));
    }

    /// <summary>The names of the files are read when the folder is opened, so each file needs a new look at it.</summary>
    private void Load(byte[] contents)
    {
        File.WriteAllBytes(folder.PathTo("other.ttf"), contents);
        using GameData newData = GameData.OpenFolder(folder.FullPath);
        Font.LoadTrueType(newData, "other.ttf", 12, graphics: null).Dispose();
    }
}
