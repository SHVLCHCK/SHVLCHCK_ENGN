// 261228_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.CallASpade;
using Shvlchck.Games.CallASpade.Art;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CallASpade.Tests.Art;

/// <summary>The pictures come from code, so a change by hand would be lost the next time.</summary>
public sealed class ArtTests
{
    private const string HowToDrawThem = "Run this from the repository folder:\ndotnet run --project games/prototypes/CallASpade/art -- games/prototypes/CallASpade/src/data";

    private static readonly CardPictures Cells = TestFiles.Game.Look.Cards;
    private static readonly Image Cards = CardArt.Draw();

    [Fact]
    public void ThePicturesMatchTheCodeThatDrawsThem()
    {
        using GameData data = GameData.Open(typeof(CallASpadeGame).Assembly);
        List<string?> differences = [.. AllArt.Pictures.Select(picture => PictureComparison.DescribeDifference(Image.Load(data, picture.Name), picture.Draw()))];

        foreach (SheetWriter sheet in AllArt.CreateSheets())
        {
            differences.Add(PictureComparison.DescribeDifference(Image.Load(data, AllArt.GetPictureName(sheet)), sheet.CreateImage()));
            string saved = File.ReadAllText(Path.Combine(TestFiles.GameFolder, AllArt.GetTextName(sheet))).ReplaceLineEndings("\n");
            differences.Add(saved == sheet.CreateText() ? null : $"{AllArt.GetTextName(sheet)} is not what the code writes.");
        }

        Assert.All(differences, difference => Assert.True(difference is null, $"{difference} {HowToDrawThem}"));
    }

    /// <summary>The export command makes the icon of the program from this picture, and needs exactly this size.</summary>
    [Fact]
    public void TheGameHasItsIcon()
    {
        using GameData data = GameData.Open(typeof(CallASpadeGame).Assembly);
        Image icon = IconArt.Draw();

        Assert.Equal("art/icon.png", data.ReadGameFile().Icon);
        Assert.Equal((1024, 1024), (icon.Width, icon.Height));
        Assert.Equal(0f, icon.GetPixel(0, 0).Alpha);
    }

    /// <summary>The engine draws a picture with clear pixels in another way, without shadows.</summary>
    [Fact]
    public void TheCardsHaveNoClearPixels()
    {
        for (int y = 0; y < Cards.Height; y++)
        {
            for (int x = 0; x < Cards.Width; x++)
            {
                Assert.Equal(1f, Cards.GetPixel(x, y).Alpha);
            }
        }
    }

    /// <summary>In the smaller copies of the picture, neighbors come together. With the same color around every card, nobody sees it.</summary>
    [Fact]
    public void EveryCardHasTheSameColorAtItsEdge()
    {
        Color edge = Cards.GetPixel(0, 0);

        for (int y = 0; y < Cards.Height; y++)
        {
            for (int x = 0; x < Cards.Width; x++)
            {
                bool isEdge = x % Cells.Width == 0 || y % Cells.Height == 0 || x % Cells.Width == Cells.Width - 1 || y % Cells.Height == Cells.Height - 1;
                Assert.True(!isEdge || Cards.GetPixel(x, y) == edge, $"The pixel at {x}, {y} has another color.");
            }
        }
    }

    /// <summary>For people who see red and green alike, brightness and shape must be enough to tell two tools apart.</summary>
    [Fact]
    public void TheToolsDifferWithoutTheirColors()
    {
        for (int number = 1; number <= CardArt.HighestNumber; number++)
        {
            Tool[] tools = [Tool.Shovel, Tool.Pick, Tool.Hoe];

            for (int first = 0; first < tools.Length; first++)
            {
                for (int second = first + 1; second < tools.Length; second++)
                {
                    float difference = CompareBrightness(new Card(CardKind.Digging, number, tools[first]), new Card(CardKind.Digging, number, tools[second]));
                    Assert.True(difference > 0.08f, $"{tools[first]} and {tools[second]} with {number} differ by only {difference}.");
                }
            }
        }
    }

    /// <summary>Gives the average difference in brightness between two cards.</summary>
    private static float CompareBrightness(Card first, Card second)
    {
        PictureCell firstCell = Shvlchck.Games.CallASpade.Drawing.CardMeshes.GetCell(Cells, first);
        PictureCell secondCell = Shvlchck.Games.CallASpade.Drawing.CardMeshes.GetCell(Cells, second);
        float sum = 0f;

        for (int y = 0; y < Cells.Height; y += CardArt.PixelSize)
        {
            for (int x = 0; x < Cells.Width; x += CardArt.PixelSize)
            {
                sum += MathF.Abs(GetBrightness(firstCell, x, y) - GetBrightness(secondCell, x, y));
            }
        }

        return sum * CardArt.PixelSize * CardArt.PixelSize / (Cells.Width * Cells.Height);
    }

    private static float GetBrightness(PictureCell cell, int x, int y)
    {
        Color color = Cards.GetPixel((cell.Column * Cells.Width) + x, (cell.Row * Cells.Height) + y);
        return (0.3f * color.Red) + (0.59f * color.Green) + (0.11f * color.Blue);
    }
}
