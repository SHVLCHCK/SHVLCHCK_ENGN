// 261228_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth;
using Shvlchck.Graphics;
using Shvlchck.PixelArt;
using Shvlchck.PixelArt.Figures;
using Shvlchck.PixelArt.People;
using Shvlchck.PixelArt.Scenery;
using Shvlchck.Tests.Shared;

namespace Shvlchck.TurnedEarth.Tests.Art;

/// <summary>What the art program draws from the text files, once for all tests, and how to compare it with the saved files.</summary>
internal static class ArtPictures
{
    private const string Command = "dotnet run -c Release --project games/prototypes/TurnedEarth/art -- games/prototypes/TurnedEarth";

    /// <summary>Another processor can round a place a tiny bit differently, and a pixel at an edge then changes.</summary>
    private const double SmallShareOfPixels = 0.0005;

    private static readonly Lazy<WorldArt> DrawnWorld = new(() => Draw("world", WorldArt.Draw));
    private static readonly Lazy<IReadOnlyDictionary<string, MotionSheet>> DrawnFigures = new(() => Draw("figures", FigureSheets.Draw));
    private static readonly Lazy<IReadOnlyDictionary<string, MotionSheet>> DrawnHero = new(() => Draw("hero", PersonSheets.Draw).Sheets);

    public static WorldArt World => DrawnWorld.Value;

    public static IReadOnlyDictionary<string, MotionSheet> Figures => DrawnFigures.Value;

    /// <summary>The heroine is a person from key poses, and everybody else is made of simple parts.</summary>
    public static IReadOnlyDictionary<string, MotionSheet> Hero => DrawnHero.Value;

    public static string GameFolder { get; } = Path.Combine(SavedSchema.FindRepository(), "games", "prototypes", "TurnedEarth");

    /// <summary>A picture that somebody changed by hand would be lost the next time.</summary>
    public static void AssertIsSaved(Image drawn, string fileName)
    {
        using GameData data = GameData.Open(typeof(TurnedEarthGame).Assembly);
        Image saved = Image.Load(data, fileName);
        Assert.True((drawn.Width, drawn.Height) == (saved.Width, saved.Height), $"The size of {fileName} is old. Run:\n{Command}");

        int differentPixels = ListPixels(drawn).Zip(ListPixels(saved)).Count(pair => pair.First != pair.Second);

        Assert.True(
            differentPixels <= SmallShareOfPixels * drawn.Width * drawn.Height,
            $"{fileName} does not match the text files in {differentPixels} pixels. Run:\n{Command}");
    }

    public static void AssertIsSaved(string text, string fileName)
    {
        string saved = File.ReadAllText(Path.Combine(GameFolder, "src", "data", fileName)).ReplaceLineEndings("\n");
        Assert.True(text == saved, $"{fileName} does not match the text files. Run:\n{Command}");
    }

    public static IEnumerable<Color> ListPixels(Image picture)
    {
        return ListPixels(picture, 0, 0, picture.Width, picture.Height);
    }

    public static IEnumerable<Color> ListPixels(Image picture, int x, int y, int width, int height)
    {
        return Enumerable.Range(0, width * height).Select(index => picture.GetPixel(x + (index % width), y + (index / width)));
    }

    private static T Draw<T>(string folder, Func<GameData, T> draw)
    {
        using GameData data = GameData.OpenFolder(Path.Combine(GameFolder, "art", folder));
        return draw(data);
    }
}
