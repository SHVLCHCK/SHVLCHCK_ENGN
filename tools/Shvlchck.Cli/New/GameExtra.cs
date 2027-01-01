// 270101_code
// 270101_documentation
namespace Shvlchck.Cli.New;

/// <summary>Something that a new game can begin with, when somebody asks for it. It is in games/Blank, so it is tested like everything else there.</summary>
/// <param name="Name">What comes after <c>--with</c>, such as <c>best-times</c>.</param>
/// <param name="Mark">The word in the marks of the code, such as <c>times</c> in <c>// Only with the times.</c></param>
/// <param name="About">What the game has with it.</param>
/// <param name="Data">Its files and folders, from the data folder.</param>
internal sealed record GameExtra(string Name, string Mark, string About, IReadOnlyList<string> Data)
{
    /// <summary>The name of the one with a song, which is composed anew for each game.</summary>
    public const string Music = "music";

    public static IReadOnlyList<GameExtra> All { get; } =
    [
        new(Music, "music", "a song that goes on from the title screen into the game", ["music/"]),
        new("best-times", "times", "a clock, and a page with the best times", ["best-times/"]),
        new("pictures", "pictures", "somebody who walks through a small village from the library of pictures", ["pictures/", "play/village.json", "play/ground.json"]),
    ];

    /// <summary>Finds the extras that somebody asked for.</summary>
    /// <param name="names">Their names with commas between them, or null for none.</param>
    /// <exception cref="NewGameException">One of them does not exist. The message lists all.</exception>
    public static IReadOnlyList<GameExtra> Find(string? names)
    {
        string[] wanted = names?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) ?? [];

        return wanted.FirstOrDefault(name => All.All(extra => extra.Name != name)) is string unknown
            ? throw new NewGameException($"A new game cannot begin with '{unknown}'. It can have: {string.Join(", ", All.Select(extra => extra.Name))}.")
            : [.. All.Where(extra => wanted.Contains(extra.Name))];
    }
}
