// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Art;
using Shvlchck.Games.ActionRoguelite.Art.Cartoon;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests.Art;

/// <summary>The pictures come from text files, so a change by hand would be lost the next time.</summary>
public sealed class GameArtTests
{
    private const string Command = "dotnet run --project games/prototypes/ActionRoguelite/art -- games/prototypes/ActionRoguelite";

    /// <summary>Another processor can round a place a tiny bit differently, and a pixel at an edge then changes.</summary>
    private const double SmallShareOfPixels = 0.0005;

    private static readonly string GameFolder = Path.Combine(SavedSchema.FindRepository(), "games", "prototypes", "ActionRoguelite");

    [Theory]
    [InlineData("heroine")]
    [InlineData("clod")]
    public void TheFiguresMatchTheTextFiles(string name)
    {
        using GameData textFiles = OpenTextFiles();
        CartoonSheet sheet = GameArt.DrawFigure(textFiles, name);

        AssertIsSaved(sheet.Picture, $"figures/{name}.png");
        string saved = File.ReadAllText(Path.Combine(GameFolder, "src", "data", "figures", $"{name}.json"));
        Assert.True(
            GameArt.DescribeFigure(sheet, name).ReplaceLineEndings("\n") == saved.ReplaceLineEndings("\n"), $"figures/{name}.json is old. Run:\n{Command}");
        AssertEverySideIsWhole(sheet);
    }

    [Fact]
    public void EveryFigureIsTestedAndSaved()
    {
        Assert.Equal(["heroine", "clod"], GameArt.FigureNames);
    }

    [Fact]
    public void TheSurfacesMatchTheTextFiles()
    {
        using GameData textFiles = OpenTextFiles();

        foreach ((string name, Image picture) in GameArt.DrawSurfaces(textFiles))
        {
            AssertIsSaved(picture, $"surfaces/{name}.png");
        }
    }

    /// <summary>The surfaces repeat, so their left edge must go on from their right one, and their top from their bottom.</summary>
    [Fact]
    public void TheSurfacesHaveNoSeam()
    {
        using GameData textFiles = OpenTextFiles();

        foreach ((string name, Image picture) in GameArt.DrawSurfaces(textFiles))
        {
            int last = picture.Width - 1;
            float across = Enumerable.Range(0, last).Max(x => CompareColumns(picture, x, x + 1));
            float down = Enumerable.Range(0, last).Max(y => CompareRows(picture, y, y + 1));

            Assert.True(CompareColumns(picture, last, 0) <= across, $"{name} has a seam between left and right.");
            Assert.True(CompareRows(picture, last, 0) <= down, $"{name} has a seam between top and bottom.");
        }
    }

    [Fact]
    public void AColorThatIsMissingIsNamed()
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-tests-");

        try
        {
            string art = Path.Combine(GameFolder, "art");
            Directory.CreateDirectory(Path.Combine(folder.FullName, "figures"));
            string figure = File.ReadAllText(Path.Combine(art, "figures", "clod.json"));
            File.WriteAllText(
                Path.Combine(folder.FullName, "colors.json"),
                """{ "formatVersion": 1, "colors": { "nothing": { "dark": "#000000", "middle": "#000000", "light": "#000000" } } }""");
            File.WriteAllText(Path.Combine(folder.FullName, "figures", "clod.json"), figure);
            using GameData textFiles = GameData.OpenFolder(folder.FullName);

            ShvlchckException exception = Assert.Throws<ShvlchckException>(() => GameArt.DrawFigure(textFiles, "clod"));

            Assert.Equal(CartoonFigure.ErrorCode, exception.Code);
            Assert.Contains("There is no color", exception.Message);
            Assert.Contains("figures/clod.json", exception.Message);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    private static GameData OpenTextFiles()
    {
        return GameData.OpenFolder(Path.Combine(GameFolder, "art"));
    }

    private static void AssertIsSaved(Image drawn, string fileName)
    {
        Image saved = Image.FromPng(File.ReadAllBytes(Path.Combine(GameFolder, "src", "data", fileName)), fileName);
        Assert.True((drawn.Width, drawn.Height) == (saved.Width, saved.Height), $"The size of {fileName} is old. Run:\n{Command}");

        int differentPixels = ListPlaces(drawn).Count(place => drawn.GetPixel(place.X, place.Y) != saved.GetPixel(place.X, place.Y));

        Assert.True(
            differentPixels <= SmallShareOfPixels * drawn.Width * drawn.Height,
            $"{fileName} does not match the text files in {differentPixels} pixels. Run:\n{Command}");
    }

    /// <summary>A shovel that is cut off at the edge looks broken, and a neighbor would shine through in the smaller copies.</summary>
    private static void AssertEverySideIsWhole(CartoonSheet sheet)
    {
        foreach ((int x, int y) in ListPlaces(sheet.Picture))
        {
            bool isAtEdge = x % sheet.CellWidth == 0 || x % sheet.CellWidth == sheet.CellWidth - 1 || y == 0 || y == sheet.CellHeight - 1;
            Assert.False(isAtEdge && sheet.Picture.GetPixel(x, y).Alpha > 0f, $"The pixel {x}, {y} is cut off.");
        }
    }

    private static IEnumerable<(int X, int Y)> ListPlaces(Image picture)
    {
        return from y in Enumerable.Range(0, picture.Height) from x in Enumerable.Range(0, picture.Width) select (x, y);
    }

    private static float CompareColumns(Image picture, int first, int second)
    {
        return Enumerable.Range(0, picture.Height).Average(y => Compare(picture.GetPixel(first, y), picture.GetPixel(second, y)));
    }

    private static float CompareRows(Image picture, int first, int second)
    {
        return Enumerable.Range(0, picture.Width).Average(x => Compare(picture.GetPixel(x, first), picture.GetPixel(x, second)));
    }

    private static float Compare(Color first, Color second)
    {
        return MathF.Abs(first.Red - second.Red) + MathF.Abs(first.Green - second.Green) + MathF.Abs(first.Blue - second.Blue);
    }
}
