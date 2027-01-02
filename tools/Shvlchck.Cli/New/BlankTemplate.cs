// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;
using Shvlchck.Composing;
using Shvlchck.Composing.Files;
using Shvlchck.Core.Data;

namespace Shvlchck.Cli.New;

/// <summary>Blank, a nearly empty game with a title screen, settings and a place to play in, from which a new game is made.</summary>
/// <remarks>
/// Blank has every extra, and marks in its code such as <c>// Only with the music.</c> say what belongs to which. A new game gets only those
/// that somebody asked for.
/// </remarks>
internal sealed partial class BlankTemplate
{
    private const string Name = "Blank";
    private const string TestsFolder = "tests/Shvlchck.Blank.Tests";
    private const string DataFolder = "src/data/";
    private const string SchemasFolder = "src/schemas/";
    private const string SettingsPage = DataFolder + "settings-page.json";
    private const string Manual = "docs/man/README.md";
    private const string Song = DataFolder + "music/theme.song";

    private readonly string engineFolder;
    private readonly IReadOnlyList<GameExtra> extras;

    /// <param name="engineFolder">The engine's repository.</param>
    /// <param name="extras">What the new game begins with.</param>
    public BlankTemplate(string engineFolder, IReadOnlyList<GameExtra> extras)
    {
        this.engineFolder = engineFolder;
        this.extras = extras;
    }

    /// <summary>Gets the folder of the template, from the engine's folder.</summary>
    public string Folder => "games/Blank";

    /// <summary>Gets the file with the texts that name keys while the player plays, from the game's folder.</summary>
    public string HelpFile => "src/data/play/play.json";

    private string[] Marks => [.. extras.Select(extra => extra.Mark)];

    /// <summary>Writes the name of the new game wherever a text has the name of Blank.</summary>
    public static string ReplaceName(string text, GameName name)
    {
        // All of them in one go, because the new name can contain the old one, as in BlankPage.
        return Names().Replace(text, found =>
            found.Groups["title"].Success ? name.Title
            : found.Groups["id"].Success ? name.Id
            : name.Code);
    }

    /// <summary>Copies the game itself, with its manual.</summary>
    /// <param name="target">The full path of the new game's folder.</param>
    /// <param name="name">The name of the new game.</param>
    /// <param name="adapt">
    /// Gets the full path and the text of each text file, and returns what to write instead. The text still has the
    /// name of the template.
    /// </param>
    public void CopyGame(string target, GameName name, Func<string, string, string>? adapt = null)
    {
        // A cartridge picture for the page of our own games is not for a new one, so only these two folders count.
        GameFiles files = GameFiles.Read(Path.Combine(engineFolder, Folder), "docs", "src");
        GameCode.ApplyMarks(files, Marks);

        foreach (GameExtra unwanted in GameExtra.All.Except(extras))
        {
            files.RemoveWhere(path => unwanted.Data.Any(part => path.StartsWith(DataFolder + part, StringComparison.Ordinal)));
        }

        RemoveUnusedSchemas(files);
        GameCode.RemoveUnusedLibraries(files, $"src/{Name}.csproj");
        bool hasMusic = extras.Any(extra => extra.Name == GameExtra.Music);

        if (!hasMusic)
        {
            files.Change(SettingsPage, RemoveMusicSetting);
            files.Change(Manual, manual => MusicRow().Replace(manual, ""));
        }

        files.Write(target, text => ReplaceName(text, name), adapt);

        if (hasMusic)
        {
            ComposeSong(Path.Combine(target, Song), name);
        }
    }

    /// <summary>Copies the tests of the game.</summary>
    /// <param name="target">The full path of the folder for the tests.</param>
    /// <param name="name">The name of the new game.</param>
    /// <param name="adapt">The same as for <see cref="CopyGame"/>.</param>
    public void CopyTests(string target, GameName name, Func<string, string, string>? adapt = null)
    {
        GameFiles files = GameFiles.Read(Path.Combine(engineFolder, TestsFolder));
        GameCode.ApplyMarks(files, Marks);
        files.Write(target, text => ReplaceName(text, name), adapt);
    }

    /// <summary>A schema belongs to the record in the code that has its name.</summary>
    private static void RemoveUnusedSchemas(GameFiles files)
    {
        string code = string.Concat(files.FindCode().Select(path => files.Texts[path]));
        files.RemoveWhere(path => path.StartsWith(SchemasFolder, StringComparison.Ordinal)
            && !code.Contains($"\"{Path.GetFileName(path).Split('.')[0]}\"", StringComparison.Ordinal));
    }

    private static string RemoveMusicSetting(string settingsPage)
    {
        return MusicLine().Replace(settingsPage, "");
    }

    /// <summary>Each game gets a song of its own. The same name always gives the same one.</summary>
    private static void ComposeSong(string path, GameName name)
    {
        const string Genre = "Adventure";
        const string Style = "Chiptune";
        ulong seed = name.Id.Aggregate(17UL, (sum, letter) => ((sum * 31) + letter) % 1_000_000);
        ProjectFiles.Save(path, SoundtrackProject.Compose(seed, Genre, Style));
    }

    /// <summary>The places for the title, for the id in game.json and for the name alone, which is everywhere else.</summary>
    [GeneratedRegex("""(?<=# )(?<title>Blank)|(?<="title": "|"heading": ")(?<title>Blank)(?=")|(?<="id": ")(?<id>blank)(?=")|Blank""")]
    private static partial Regex Names();

    [GeneratedRegex("""(?m)^ *\{[^{}]*"setting": "musicVolume"[^{}]*\},?\n""")]
    private static partial Regex MusicLine();

    [GeneratedRegex(@"(?m)^\| Music \|.*\n")]
    private static partial Regex MusicRow();
}
