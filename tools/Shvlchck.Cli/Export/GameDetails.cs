// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Cli.Export;

/// <summary>What players see of an exported game from the outside. It all comes from the game's <c>game.json</c>.</summary>
/// <param name="Id">The game's short name, which is only for files that players do not see.</param>
/// <param name="Title">The name of the game.</param>
/// <param name="FileName">The title without the characters that a file name cannot have, and without an ending.</param>
/// <param name="Publisher">Who made the game.</param>
/// <param name="Version">The game's version, such as 1.0.0.</param>
/// <param name="Icon">The picture of the game, or null when it has none.</param>
internal sealed record GameDetails(string Id, string Title, string FileName, string Publisher, string Version, Image? Icon)
{
    /// <summary>Whether the download has the manual as a web page. It has one unless <c>game.json</c> says otherwise.</summary>
    public bool BringsManual { get; init; } = true;

    /// <summary>Whether the game can keep the player's files beside itself.</summary>
    public bool CanBePortable { get; init; }

    /// <summary>Which intro of the engine the game shows when it starts, or null for none.</summary>
    public EngineIntroLength? EngineIntro { get; init; }

    /// <summary>The words of the line that makes the game portable, or null when its page for settings has no such line.</summary>
    public string? PortableLine { get; init; }

    /// <summary>.NET keeps each part of a version in 16 bits, and does not allow the highest number.</summary>
    private const int HighestVersionPart = 65534;

    /// <summary>What Windows does not allow. macOS allows all of these except the slash and the colon.</summary>
    private const string ForbiddenCharacters = "<>:\"/\\|?*";

    /// <summary>Windows keeps these names for devices, also when they have an ending.</summary>
    private static readonly string[] ReservedNames =
    [
        "CON", "PRN", "AUX", "NUL",
        .. Enumerable.Range(1, 9).SelectMany(number => new[] { $"COM{number}", $"LPT{number}" }),
    ];

    /// <summary>Reads the details from the pack that becomes part of the game, so they always belong together.</summary>
    /// <param name="packPath">The path of a pack whose data was checked.</param>
    public static GameDetails Read(string packPath)
    {
        using GameData data = GameData.OpenPack(packPath);
        GameFile game = data.ReadGameFile();
        ThrowIfVersionIsTooHigh(game.Version);

        return new GameDetails(
            game.Id,
            game.Title,
            ToFileName(game.Title),
            game.Publisher,
            game.Version,
            game.Icon is null ? null : Image.Load(data, game.Icon))
        {
            BringsManual = game.BringsManual ?? true,
            CanBePortable = game.CanBePortable ?? false,
            EngineIntro = game.EngineIntro,
            PortableLine = FindPortableLine(data),
        };
    }

    private static string? FindPortableLine(GameData data)
    {
        return data.FileNames.Contains(SettingsScreen.FileName)
            ? data.Read(SettingsScreen.FileName, SettingsScreen.Format).Parts
                .SelectMany(part => part.Lines)
                .FirstOrDefault(line => line.Setting == SettingsLineKind.Portable)?.Text
            : null;
    }

    internal static string ToFileName(string title)
    {
        IEnumerable<char> allowed = title.Where(
            character => !char.IsControl(character) && !ForbiddenCharacters.Contains(character));
        string name = string.Concat(allowed).Trim(' ', '.');

        return name.Length > 0 && !ReservedNames.Contains(name.Split('.')[0], StringComparer.OrdinalIgnoreCase)
            ? name
            : throw new ExportException(
                $"The game would be named after its title, but a file cannot be called '{title}'. Change 'title' in game.json.");
    }

    private static void ThrowIfVersionIsTooHigh(string version)
    {
        if (version.Split('.').Any(part => !int.TryParse(part, out int number) || number > HighestVersionPart))
        {
            throw new ExportException(
                $"'version' in game.json is {version}. Each of its numbers can be at most {HighestVersionPart} in an exported game.");
        }
    }
}
