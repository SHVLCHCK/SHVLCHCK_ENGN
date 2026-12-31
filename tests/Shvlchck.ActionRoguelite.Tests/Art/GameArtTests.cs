// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Art;
using Shvlchck.Games.ActionRoguelite.Art.Cartoon;
using Shvlchck.Games.ActionRoguelite.Art.Textures;
using Shvlchck.Graphics;
using Shvlchck.JointedFigures;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests.Art;

/// <summary>The pictures come from text files, so a change by hand would be lost the next time.</summary>
public sealed class GameArtTests
{
    private const string Command = "dotnet run --project games/prototypes/ActionRoguelite/art -- games/prototypes/ActionRoguelite";

    /// <summary>Another processor can round a place a tiny bit differently, and a pixel at an edge then changes.</summary>
    private const double SmallShareOfPixels = 0.0005;

    /// <summary>The smallest copy on the graphics card mixes so many pixels, so each piece begins at a multiple of it.</summary>
    private const int PixelsOfSmallestCopy = 8;

    private static readonly string GameFolder = Path.Combine(SavedSchema.FindRepository(), "games", "prototypes", "ActionRoguelite");

    [Theory]
    [InlineData("heroine")]
    [InlineData("clod")]
    [InlineData("big-clod")]
    [InlineData("rat")]
    [InlineData("boar")]
    [InlineData("toad")]
    [InlineData("lantern-mole")]
    [InlineData("landlord")]
    [InlineData("visitor")]
    [InlineData("villager-baker")]
    [InlineData("villager-smith")]
    [InlineData("villager-beekeeper")]
    [InlineData("villager-grandmother")]
    public void TheFiguresMatchTheTextFiles(string name)
    {
        using GameData textFiles = OpenTextFiles();
        CartoonSheet sheet = GameArt.DrawFigure(textFiles, name);

        AssertIsSaved(sheet.Picture, $"figures/{name}.png");
        string saved = File.ReadAllText(Path.Combine(GameFolder, "src", "data", "figures", $"{name}.json"));
        Assert.True(
            GameArt.DescribeFigure(sheet).ReplaceLineEndings("\n") == saved.ReplaceLineEndings("\n"), $"figures/{name}.json is old. Run:\n{Command}");
        AssertEveryPieceIsWhole(sheet);
        Assert.InRange(sheet.BytesOnTheCard, 1, GameArt.MostBytesOfAFigure);
    }

    [Fact]
    public void EveryFigureIsTestedAndSaved()
    {
        Assert.Equal(
            [
                "heroine", "clod", "big-clod", "rat", "boar", "toad", "lantern-mole", "landlord",
                "visitor", "villager-baker", "villager-smith", "villager-beekeeper", "villager-grandmother",
            ],
            GameArt.FigureNames);
    }

    /// <summary>The game loads all of them at its start, and an older computer has little memory for pictures.</summary>
    [Fact]
    public void AllFiguresTogetherFitOnTheGraphicsCard()
    {
        int bytes = GameArt.FigureNames
            .Select(name => Image.FromPng(File.ReadAllBytes(Path.Combine(GameFolder, "src", "data", "figures", $"{name}.png")), name))
            .Sum(CartoonSheet.CountBytesOnTheCard);

        Assert.InRange(bytes, 1, GameArt.MostBytesOfAllFigures);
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

    [Fact]
    public void TheIconMatchesTheTextFile()
    {
        using GameData textFiles = OpenTextFiles();
        AssertIsSaved(GameArt.DrawIcon(textFiles), GameArt.IconName);
    }

    [Fact]
    public void TheThingsMatchTheTextFile()
    {
        using GameData textFiles = OpenTextFiles();
        IReadOnlyDictionary<string, Image> things = GameArt.DrawThings(textFiles);
        string[] saved = [.. Directory.GetFiles(Path.Combine(GameFolder, "src", "data", "things")).Select(path => Path.GetFileNameWithoutExtension(path)!)];

        Assert.Equal(things.Keys.Order(), saved.Order());

        foreach ((string name, Image picture) in things)
        {
            AssertIsSaved(picture, $"things/{name}.png");
        }
    }

    /// <summary>
    /// The surfaces repeat, so their left edge must go on from their right one, and their top from their bottom. Wood below and paper above fill a
    /// wall exactly once, so there only the sides count.
    /// </summary>
    [Fact]
    public void TheSurfacesHaveNoSeam()
    {
        using GameData textFiles = OpenTextFiles();
        IReadOnlyDictionary<string, PanelSurface> panels = textFiles.Read(SurfacesFile.FileName, SurfacesFile.Format).Panels;

        foreach ((string name, Image picture) in GameArt.DrawSurfaces(textFiles))
        {
            int last = picture.Width - 1;
            float across = Enumerable.Range(0, last).Max(x => CompareColumns(picture, x, x + 1));
            float down = Enumerable.Range(0, last).Max(y => CompareRows(picture, y, y + 1));

            Assert.True(CompareColumns(picture, last, 0) <= across, $"{name} has a seam between left and right.");
            Assert.True(panels.ContainsKey(name) || CompareRows(picture, last, 0) <= down, $"{name} has a seam between top and bottom.");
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
    private static void AssertEveryPieceIsWhole(CartoonSheet sheet)
    {
        foreach ((string name, JointedPartPicture picture) in sheet.Figure.Pictures)
        {
            foreach (IReadOnlyList<float> area in picture.Sides.SelectMany(side => new[] { side.Inside, side.Line }))
            {
                (int left, int top, int width, int height) = ((int)area[0], (int)area[1], (int)area[2], (int)area[3]);
                Assert.Equal((0, 0), (left % PixelsOfSmallestCopy, top % PixelsOfSmallestCopy));
                IEnumerable<(int X, int Y)> edge = ListPlaces(width, height).Where(place => place.X == 0 || place.Y == 0 || place.X == width - 1 || place.Y == height - 1);
                Assert.All(edge, place => Assert.True(sheet.Picture.GetPixel(left + place.X, top + place.Y).Alpha == 0f, $"'{name}' is cut off at {place}."));
            }
        }
    }

    private static IEnumerable<(int X, int Y)> ListPlaces(Image picture)
    {
        return ListPlaces(picture.Width, picture.Height);
    }

    private static IEnumerable<(int X, int Y)> ListPlaces(int width, int height)
    {
        return from y in Enumerable.Range(0, height) from x in Enumerable.Range(0, width) select (x, y);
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
