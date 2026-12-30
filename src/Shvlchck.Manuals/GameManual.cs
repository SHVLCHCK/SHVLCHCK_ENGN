// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Manuals;

/// <summary>The manual of a program, for a page inside it.</summary>
/// <remarks>
/// Every manual is written once, as Markdown in <c>docs/man</c>, and this reads the same files as GitHub and the web page. Each main heading,
/// a line with <c>##</c>, begins a page on the screen. Give it to a <c>ManualMenu</c> of <c>Shvlchck.Menus</c> in a game, or to a
/// <c>ManualPanel</c> of <c>Shvlchck.Panels</c> in an editor.
/// </remarks>
public sealed class GameManual
{
    private GameManual(IManualSource source)
    {
        Source = source;
        Pages = ScreenPages.Split(source.Manual);
    }

    /// <summary>Gets the titles of all pages on the screen, in their order.</summary>
    /// <remarks>
    /// What stands before the first main heading of a file is a page of its own only when it has more than titles, such as a sentence or a
    /// picture. A title alone is on the page of the first main heading.
    /// </remarks>
    public IReadOnlyList<string> PageTitles => [.. Pages.Select(page => page.Title)];

    internal IManualSource Source { get; }

    internal IReadOnlyList<ScreenPage> Pages { get; }

    /// <summary>
    /// Opens the manual of a program: the one that the export put inside it, or <c>docs/man</c> while the program runs from its source.
    /// </summary>
    /// <param name="data">The program's data. Its <c>game.json</c> needs <c>"showsManual": true</c>.</param>
    /// <returns>The manual.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when <c>game.json</c> does not say that the program shows its manual, when there is no manual, or when it has something that
    /// a page cannot show.
    /// </exception>
    public static GameManual Open(GameData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        // Without the line, the program would find the manual only until it is exported.
        if (data.ReadGameFile().ShowsManual != true)
        {
            throw new ShvlchckException(
                ManualErrorCodes.MistakeInManual,
                $"The program shows its manual, but {GameFile.FileName} does not say so. Add \"showsManual\": true, or the exported program would "
                    + "have no manual inside.");
        }

        try
        {
            return data.Folder is string folder ? OpenFolder(folder) : data.ReadChecked(() => new GameManual(new PackedManual(data)));
        }
        catch (ManualException exception)
        {
            throw new ShvlchckException(ManualErrorCodes.MistakeInManual, exception.Message, exception);
        }
    }

    /// <summary>Says whether the manual has a page, such as in a test of a program that opens one by its name.</summary>
    /// <param name="page">The page as a link would name it from <c>README.md</c>, such as "Keys.md" or "Keys.md#mouse".</param>
    /// <returns>True when it is there.</returns>
    public bool HasPage(string page)
    {
        ArgumentNullException.ThrowIfNull(page);
        return FindPage(page) is not null;
    }

    /// <summary>Opens a manual whatever game.json says, such as one of a finished game in a test.</summary>
    internal static GameManual OpenAnyway(IManualSource source)
    {
        return new GameManual(source);
    }

    /// <summary>Finds a page by the name that a link from README.md would use.</summary>
    internal ManualGoal? FindPage(string page)
    {
        string[] parts = page.Split('#', 2);
        string fileName = parts[0].Length == 0 ? Manual.FirstPageName : parts[0];
        string? heading = parts.Length > 1 ? parts[1] : null;
        return Source.Manual.FindPage(fileName) is ManualPage file && (heading is null || file.HeadingNames.Contains(heading))
            ? FindPlace(file, heading)
            : null;
    }

    /// <summary>Finds out on which page of the screen a heading of a file is.</summary>
    internal ManualGoal FindPlace(ManualPage file, string? heading)
    {
        int first = -1;

        for (int index = 0; index < Pages.Count; index++)
        {
            if (Pages[index].File != file)
            {
                continue;
            }

            first = first < 0 ? index : first;

            if (heading is not null && Pages[index].HeadingNames.Contains(heading))
            {
                return ManualGoal.ToPage(index, heading);
            }
        }

        return ManualGoal.ToPage(first, null);
    }

    /// <summary>Makes sure that every link and picture leads somewhere, so that a mistake is known when the program starts.</summary>
    private static GameManual OpenFolder(string dataFolder)
    {
        FolderManual source = FolderManual.Read(dataFolder);

        if (ManualCheck.FindWrongPlaces(source).FirstOrDefault() is ManualException mistake)
        {
            throw mistake;
        }

        return new GameManual(source);
    }
}
