// 261229_code
// 261229_documentation
using System.Text;
using Shvlchck.Cli.Manuals;
using Shvlchck.Cli.Setup;
using Shvlchck.Manuals;

namespace Shvlchck.Cli.Export;

/// <summary>What lies beside the program in a download: the manual as one web page, and a short text for players.</summary>
/// <param name="game">The game.</param>
/// <param name="manualHtml">The manual, or null when the download has none.</param>
internal sealed class GameDownload(GameDetails game, string? manualHtml)
{
    public const string ManualPath = "docs/manual.html";

    /// <summary>Makes the web page of the manual. This is quick, so a mistake in the manual is known before the slow parts begin.</summary>
    /// <param name="game">The game.</param>
    /// <param name="projectPath">The full path of its project.</param>
    /// <param name="workplace">Where the game is.</param>
    /// <param name="output">Gets what the user should know.</param>
    /// <exception cref="ManualException">Thrown when the manual cannot become a web page.</exception>
    public static GameDownload Prepare(GameDetails game, string projectPath, Workplace workplace, TextWriter output)
    {
        if (!game.BringsManual)
        {
            return new GameDownload(game, manualHtml: null);
        }

        string folder = Manual.FindFolder(ExportedProgram.FindProgramFolder(projectPath));

        if (!Manual.Exists(folder))
        {
            output.WriteLine($"The download has no manual, because there is no {Path.Combine(folder, Manual.FirstPageName)}.");
            return new GameDownload(game, manualHtml: null);
        }

        List<string> notes = [];
        string html = ManualBook.CreateSingle(Manual.Read(folder), workplace, notes);
        notes.ForEach(output.WriteLine);
        return new GameDownload(game, html);
    }

    /// <summary>Writes the files into the folder that has the program.</summary>
    /// <param name="folder">The folder of the export.</param>
    /// <param name="platform">The system that the game was exported for.</param>
    public void Write(string folder, ExportPlatform platform)
    {
        // The mark at the beginning tells every text program that the file is UTF-8. TextEdit on a Mac would guess wrong without it.
        File.WriteAllText(
            Path.Combine(folder, PlayerNotes.FileName),
            PlayerNotes.Create(game, platform, manualHtml is not null),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        if (manualHtml is not null)
        {
            string path = Path.Combine(folder, ManualPath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, manualHtml);
        }
    }
}
