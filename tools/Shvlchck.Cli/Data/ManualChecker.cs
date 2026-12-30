// 261229_code
// 261229_documentation
using System.Text;
using System.Text.Json;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Graphics.Fonts;
using Shvlchck.Manuals;
using Shvlchck.Menus;

namespace Shvlchck.Cli.Data;

/// <summary>Checks the manual that a program shows inside itself. A program without such a page is never told anything about its manual.</summary>
internal sealed class ManualChecker
{
    /// <summary>The name that the controls of a program give their file, whose format is in a library that the tools do not have.</summary>
    private const string PanelsFormatName = "panels";

    /// <summary>Only whether a character is there counts, and not how it looks.</summary>
    private const int FontCheckHeight = 16;

    private readonly string dataFolder;
    private readonly FolderSource source;
    private readonly HashSet<string> fonts = [];
    private bool showsManual;
    private (ManualScreen Page, string DisplayName)? page;

    /// <param name="dataFolder">The data folder.</param>
    /// <param name="source">The files in it.</param>
    public ManualChecker(string dataFolder, FolderSource source)
    {
        this.dataFolder = dataFolder;
        this.source = source;
    }

    /// <summary>Takes a data file that has no mistakes so far. Every other kind of file is ignored.</summary>
    public void AddFile(byte[] contents, string displayName, DataFileShape shape)
    {
        if (shape.Name == GameFile.Format.Shape.Name)
        {
            showsManual = Read(contents, displayName, GameFile.Format).ShowsManual == true;
        }
        else if (shape.Name == ManualScreen.Format.Shape.Name)
        {
            page = (Read(contents, displayName, ManualScreen.Format), displayName);
            fonts.Add(page.Value.Page.Font);
        }
        else if (shape.Name == PanelsFormatName)
        {
            using JsonDocument panels = JsonDocument.Parse(Encoding.UTF8.GetString(DataFileChecker.SkipByteOrderMark(contents)));
            fonts.UnionWith(panels.RootElement.GetProperty("fonts").EnumerateObject().Select(font => font.Value.GetString()!));
        }
    }

    /// <summary>Looks at the manual, after all files were added.</summary>
    public IEnumerable<DataProblem> FindMistakes()
    {
        if (!showsManual)
        {
            return page is null
                ? []
                : [new DataProblem(
                    page.Value.DisplayName,
                    null,
                    $"The game has a page for its manual, but the export would not put the manual into the game. Add \"showsManual\": true to {GameFile.FileName}.")];
        }

        IEnumerable<DataProblem> names = source.FileNames
            .Where(name => name.StartsWith(PackedManual.FolderName, StringComparison.Ordinal))
            .Select(name => new DataProblem(
                Describe(name), null, $"The export puts the manual into the folder {PackedManual.FolderName}, so the data cannot have one with this name. Rename it."));

        try
        {
            FolderManual manual = FolderManual.Read(dataFolder);
            return names.Concat(FindMistakes(manual)).ToList();
        }
        catch (ManualException exception)
        {
            return names.Append(ToProblem(exception)).ToList();
        }
    }

    private IEnumerable<DataProblem> FindMistakes(FolderManual source)
    {
        foreach (ManualException mistake in ManualCheck.FindWrongPlaces(source))
        {
            yield return ToProblem(mistake);
        }

        if (page is (ManualScreen screen, string displayName) && screen.KeysHeading is string heading
            && !source.Manual.Pages.Any(file => file.HeadingNames.Contains(heading)))
        {
            yield return new DataProblem(
                displayName, null, $"'keysHeading' is \"{heading}\", but the manual has no such heading. Write it in lowercase and with hyphens, as a link names it.");
        }

        foreach (string font in fonts.Order(StringComparer.Ordinal))
        {
            if (FindCharacters(font) is not HashSet<Rune> characters)
            {
                continue;
            }

            foreach (ManualException missing in ManualCheck.FindMissingCharacters(source.Manual, characters.Contains))
            {
                yield return ToProblem(missing);
            }
        }
    }

    /// <summary>Lists what a font can draw, or gives null for a damaged one, which has a problem of its own.</summary>
    private HashSet<Rune>? FindCharacters(string font)
    {
        if (!source.FileNames.Contains(font))
        {
            return null;
        }

        byte[] contents = source.Read(font);

        try
        {
            if (font.EndsWith(".ttf", StringComparison.Ordinal))
            {
                return [.. TrueTypePainter.PaintFile(contents, font, FontCheckHeight).Characters.Keys];
            }

            using JsonDocument file = JsonDocument.Parse(Encoding.UTF8.GetString(DataFileChecker.SkipByteOrderMark(contents)));
            return [.. file.RootElement.GetProperty("characters").EnumerateObject().Select(character => character.Name.EnumerateRunes().First())];
        }
        catch (Exception exception) when (exception is ShvlchckException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return null;
        }
    }

    private string Describe(string name)
    {
        return Path.Combine(dataFolder, name).Replace('\\', '/');
    }

    private DataProblem ToProblem(ManualException exception)
    {
        return new DataProblem(exception.File ?? Describe(GameFile.FileName), exception.Line, exception.Mistake);
    }

    private static T Read<T>(byte[] contents, string displayName, DataFormat<T> format)
        where T : class
    {
        return format.Read(contents, displayName, otherFiles: null, DataErrorCodes.MistakeInFile);
    }
}
