// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Menus;

namespace Shvlchck.Cli.Data;

/// <summary>
/// Collects the page for settings and the files that it depends on, and then finds lines that the game cannot have. Without a page, it finds
/// nothing.
/// </summary>
internal sealed class SettingsPageChecker
{
    private (SettingsScreen Page, string DisplayName)? page;
    private PlayerSettings? ofNewPlayer;
    private bool canBePortable;

    /// <summary>Takes a data file that has no mistakes so far. Every other kind of file is ignored.</summary>
    public void AddFile(byte[] contents, string displayName, DataFileShape shape)
    {
        if (shape.Name == SettingsScreen.Format.Shape.Name)
        {
            page = (Read(contents, displayName, SettingsScreen.Format), displayName);
        }
        else if (shape.Name == PlayerSettings.Format.Shape.Name)
        {
            ofNewPlayer = Read(contents, displayName, PlayerSettings.Format);
        }
        else if (shape.Name == GameFile.Format.Shape.Name)
        {
            canBePortable = Read(contents, displayName, GameFile.Format).CanBePortable == true;
        }
    }

    /// <summary>Compares everything, after all files were added.</summary>
    /// <param name="hasVoices">Whether the game has a file with voices, also one with mistakes.</param>
    public IEnumerable<DataProblem> FindMistakes(bool hasVoices)
    {
        if (page is not (SettingsScreen screen, string displayName))
        {
            return [];
        }

        IEnumerable<string> mistakes = SettingsScreenCheck.FindMistakes(screen).ToList();

        // A line with a mistake of its own could cause others here, which would only confuse.
        if (!mistakes.Any())
        {
            mistakes = FindImpossibleLines(screen, hasVoices)
                .Concat(ofNewPlayer is null ? [] : SettingsScreenCheck.FindMistakes(screen, ofNewPlayer));
        }

        return mistakes.Select(mistake => new DataProblem(displayName, null, $"The page {mistake}"));
    }

    private IEnumerable<string> FindImpossibleLines(SettingsScreen screen, bool hasVoices)
    {
        foreach (SettingsLine line in screen.Parts.SelectMany(part => part.Lines))
        {
            if (line.Setting == SettingsLineKind.Portable && !canBePortable)
            {
                yield return $"has the line \"{line.Text}\", but the game cannot be portable. Add \"canBePortable\": true to "
                    + $"{GameFile.FileName}, or remove the line.";
            }
            else if (line.Setting is SettingsLineKind.Voices or SettingsLineKind.VoicesVolume && !hasVoices)
            {
                yield return $"has the line \"{line.Text}\", but the game has no file with voices, so nobody speaks. Remove the line, or add "
                    + "the file of the voice editor.";
            }
        }
    }

    private static T Read<T>(byte[] contents, string displayName, DataFormat<T> format)
        where T : class
    {
        return format.Read(contents, displayName, otherFiles: null, DataErrorCodes.MistakeInFile);
    }
}
