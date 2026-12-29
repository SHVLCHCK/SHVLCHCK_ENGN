// 261228_code
// 261228_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Effects.Tests;

/// <summary>Makes small effect files for tests.</summary>
internal static class EffectSamples
{
    public const string Sparks =
        """{ "id": "sparks", "kind": "particles", "picture": "disk", "color": "hot", "count": 10, "life": 1, "size": 0.2 }""";

    public const string Smoke =
        """{ "id": "smoke", "kind": "particles", "picture": "glow", "color": "hot", "perSecond": 20, "life": 0.5, "size": 0.2 }""";

    public static string Write(string parts, string more = "")
    {
        // A bend has no color, and a color that nothing uses is a mistake.
        string colors = parts.Contains("\"hot\"", StringComparison.Ordinal) ? "\"hot\": \"#ffaa00\"" : "";
        return $$"""
            {
              "formatVersion": 1,
              "name": "Test",
              "about": "For tests.",
              "theme": "hits",
              "group": "Tests",
              "tags": [],
              "views": ["2d", "3d"],
              "style": "realistic",
              "colors": { {{colors}} },
              {{more}}
              "parts": [
                {{parts}}
              ]
            }
            """;
    }

    public static Effect Read(string parts, string more = "", ArtStyle? style = null)
    {
        ArtStyle usedStyle = style ?? ArtStyle.Realistic;
        byte[] contents = Encoding.UTF8.GetBytes(Write(parts, more));
        Assert.Empty(EffectChecker.Check(contents, "test.json", otherFiles: null));
        return new Effect(EffectReader.Read(contents, "test.json", usedStyle.Name), usedStyle);
    }

    /// <summary>Loads a font for effects with words.</summary>
    public static Font LoadFont(GraphicsDevice graphics)
    {
        const int LineHeight = 24;
        GameData library = GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data"));
        return Font.LoadTrueType(library, "fonts/roboto-bold.ttf", LineHeight, graphics);
    }

    /// <summary>Gives the only mistake in a file.</summary>
    public static string FindMistake(string json)
    {
        return Assert.Single(EffectChecker.Check(Encoding.UTF8.GetBytes(json), "test.json", otherFiles: null)).Message;
    }
}
