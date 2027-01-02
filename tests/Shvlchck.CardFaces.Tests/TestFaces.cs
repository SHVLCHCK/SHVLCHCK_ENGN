// 270102_code
// 270102_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CardFaces.Tests;

/// <summary>Files with a few plain faces. A test replaces a part of them to make a mistake or another look.</summary>
internal sealed class TestFaces : IDisposable
{
    private const string Signs =
        """
        { "formatVersion": 1, "signs": {
          "drop": { "shapes": ["M 50 0 L 90 70 L 50 100 L 10 70 Z"] },
          "wing": { "shapes": ["M 0 20 H 100 L 50 80 Z"] }
        } }
        """;

    private const string Faces =
        """
        {
          "formatVersion": 1,
          "font": "fonts/plain.json",
          "signs": "signs.json",
          "width": 100,
          "height": 140,
          "colors": { "white": "#ffffff", "black": "#000000", "plain": "#808080", "better": "#00ff00", "worse": "#ff8000", "damaged": "#ff0000" },
          "looks": {
            "plate": { "shape": "box", "material": "paper" },
            "glow": { "shape": "box", "material": "light", "border": 4 },
            "crest": { "shape": "sign", "material": "paper" }
          },
          "groups": {
            "sea": { "colors": { "plain": "#2040ff" }, "signs": { "crest": "drop" } },
            "sky": { "colors": { "plain": "#40c0ff" }, "signs": { "crest": "wing" } }
          },
          "grades": { "rare": { "colors": { "plain": "#ffff00" } } },
          "numbers": {
            "usual": { "color": "white" },
            "better": { "color": "better", "sign": "wing" },
            "worse": { "color": "worse", "sign": "drop" },
            "damaged": { "color": "damaged", "sign": "drop" }
          },
          "faces": {
            "small": [
              { "x": 0, "y": 0, "width": 100, "height": 140, "relief": { "look": "plate", "color": "plain" } },
              { "x": 10, "y": 10, "width": 80, "height": 60, "picture": {} },
              { "x": 5, "y": 75, "width": 90, "height": 20, "text": { "blocks": [{ "source": "title", "color": "white" }], "size": 14, "leastSize": 6 } },
              { "x": 70, "y": 110, "width": 25, "height": 25, "needs": "health", "text": { "blocks": [{ "source": "health", "color": "white" }], "size": 22, "leastSize": 10 } }
            ],
            "large": [
              { "x": 5, "y": 80, "width": 90, "height": 50, "text": { "blocks": [{ "source": "rules", "color": "black" }, { "source": "flavor", "color": "black" }], "size": 8, "leastSize": 4 } },
              { "x": 70, "y": 110, "width": 20, "height": 20, "relief": { "look": "crest", "color": "white", "sign": "crest" } }
            ]
          },
          "marks": { "chosen": { "below": [{ "x": -4, "y": -4, "width": 108, "height": 148, "relief": { "look": "glow", "color": "white" } }] } }
        }
        """;

    private readonly TemporaryFolder folder = new();

    public TestFaces()
    {
        string fonts = Path.Combine(SavedSchema.FindRepository(), "games", "Starter", "src", "data", "fonts");
        Directory.CreateDirectory(Path.Combine(folder.FullPath, "fonts"));

        foreach (string file in Directory.GetFiles(fonts))
        {
            File.Copy(file, Path.Combine(folder.FullPath, "fonts", Path.GetFileName(file)));
        }

        File.WriteAllText(Path.Combine(folder.FullPath, "signs.json"), Signs);
    }

    /// <summary>Loads the faces.</summary>
    /// <param name="graphics">The graphics card, or null only to measure.</param>
    /// <param name="replaced">A part of the file that is replaced.</param>
    /// <param name="by">What is there instead.</param>
    public CardPainter Load(GraphicsDevice? graphics = null, string replaced = "", string by = "")
    {
        Assert.True(replaced.Length == 0 || Faces.Contains(replaced, StringComparison.Ordinal), $"The file has no '{replaced}'.");
        File.WriteAllText(Path.Combine(folder.FullPath, "faces.json"), replaced.Length == 0 ? Faces : Faces.Replace(replaced, by, StringComparison.Ordinal));
        using GameData data = GameData.OpenFolder(folder.FullPath);
        return CardPainter.Load(data, "faces.json", graphics);
    }

    public void Dispose()
    {
        folder.Dispose();
    }
}
