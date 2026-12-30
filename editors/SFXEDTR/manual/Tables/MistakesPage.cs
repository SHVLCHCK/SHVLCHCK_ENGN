// 261229_code
// 261229_documentation
using System.Globalization;
using System.Text;

namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>Writes the page with every message about a mistake in a file, from the code that finds the mistakes.</summary>
internal static class MistakesPage
{
    private static readonly (string Heading, string Introduction, string File)[] sources =
    [
        ("In an effect", "These are about the effect as a whole, its colors, its controls and its curves, and about effects without parts.",
            "src/Shvlchck.Effects/Files/EffectChecker.cs"),
        ("In a part", "These are about the values of one part, which do not fit each other.", "src/Shvlchck.Effects/Files/PartChecker.cs"),
        ("In any file", "These are about how a file is written. You see them when somebody changed it in a text editor.",
            "src/Shvlchck.Core/Data/DataFileChecker.cs"),
        ("In a scene", "Only somebody who writes a scene sees these.", "editors/SFXEDTR/src/Scenes/SceneLibrary.cs"),
    ];

    /// <summary>Finds the messages in a file of the repository.</summary>
    public static IReadOnlyList<string> FindMessages(string file)
    {
        string path = Path.GetFullPath(Path.Combine(ManualFiles.EditorFolder, "..", "..", file));
        IReadOnlyList<string> sentences = SentenceFinder.Find(File.ReadAllText(path).ReplaceLineEndings("\n"));

        // What begins with a small letter is only a piece of a message.
        return [.. sentences.Where(sentence => !char.IsLower(sentence[0]))];
    }

    public static string Write()
    {
        StringBuilder page = new();
        page.Append(
            """
            # Every message about a mistake

            This page is for looking something up. [When something goes wrong](Problems.md) comes first, and has the messages that you are likely to see.

            The editor does not let you save an effect that has a mistake. It says "It cannot be saved like this." and then one of these messages. Each one says what is wrong and what helps. Three dots stand for a name or a number from your effect.

            Names between single quotes are those in the file. [Every value](Every-Value.md) says what they are called on the screen.

            A program writes this page from the code that finds the mistakes, so none is missing.


            """.ReplaceLineEndings("\n"));

        foreach ((string heading, string introduction, string file) in sources)
        {
            page.Append(CultureInfo.InvariantCulture, $"## {heading}\n\n{introduction}\n\n");

            foreach (string message in FindMessages(file))
            {
                page.Append(CultureInfo.InvariantCulture, $"- {message.Replace("[", "\\[", StringComparison.Ordinal).Replace("*", "\\*", StringComparison.Ordinal)}\n");
            }

            page.Append('\n');
        }

        page.Append("***\n\n❰ [Back to the manual](README.md)\n");
        return page.ToString();
    }
}
