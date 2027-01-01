// 270101_code
// 270101_documentation
namespace Shvlchck.Cli.New;

/// <summary>What somebody typed after the name of a new game.</summary>
/// <param name="GameFolder">The folder for the game, or null for one in the engine's repository.</param>
/// <param name="Corner">The corner of the old Common Ground from which the game starts, or null.</param>
/// <param name="Extras">What it begins with, with commas between the names, or null for nothing.</param>
internal sealed record NewOptions(string? GameFolder, string? Corner, string? Extras)
{
    /// <summary>Comes before the corner of Common Ground from which a new game starts.</summary>
    private const string LikeOption = "--like";

    /// <summary>Comes before the names of the things that a new game begins with.</summary>
    private const string WithOption = "--with";

    /// <summary>Reads the words after the name, or gives null when they make no sense.</summary>
    public static NewOptions? Read(IReadOnlyList<string> words)
    {
        return words switch
        {
            [] => new NewOptions(null, null, null),
            [LikeOption, string corner] => new NewOptions(null, corner, null),
            [WithOption, string extras] => new NewOptions(null, null, extras),
            [string folder, LikeOption, string corner] => new NewOptions(folder, corner, null),
            [string folder, WithOption, string extras] => new NewOptions(folder, null, extras),
            [string folder] when !folder.StartsWith('-') => new NewOptions(folder, null, null),
            _ => null,
        };
    }
}
