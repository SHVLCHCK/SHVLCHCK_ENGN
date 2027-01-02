// 270101_code
// 270101_documentation
namespace Shvlchck.Cli.New;

/// <summary>What somebody typed after the name of a new game.</summary>
/// <param name="GameFolder">The folder for the game, or null for one in the engine's repository.</param>
/// <param name="Extras">What it begins with, with commas between the names, or null for nothing.</param>
internal sealed record NewOptions(string? GameFolder, string? Extras)
{
    /// <summary>Comes before the names of the things that a new game begins with.</summary>
    private const string WithOption = "--with";

    /// <summary>Reads the words after the name, or gives null when they make no sense.</summary>
    public static NewOptions? Read(IReadOnlyList<string> words)
    {
        return words switch
        {
            [] => new NewOptions(null, null),
            [WithOption, string extras] => new NewOptions(null, extras),
            [string folder, WithOption, string extras] => new NewOptions(folder, extras),
            [string folder] when !folder.StartsWith('-') => new NewOptions(folder, null),
            _ => null,
        };
    }
}
