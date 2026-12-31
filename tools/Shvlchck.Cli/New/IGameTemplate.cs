// 261230_code
// 261230_documentation
namespace Shvlchck.Cli.New;

/// <summary>A real game of this repository from which new games are made.</summary>
internal interface IGameTemplate
{
    /// <summary>Gets the folder of the template, from the engine's folder, as if it were beside new games.</summary>
    string FolderBesideNewGames { get; }

    /// <summary>Gets the file with the texts that name keys while the player plays, from the game's folder.</summary>
    string HelpFile { get; }

    /// <summary>Gets what a new game began as, for the message after it was made, or null when there is nothing to say.</summary>
    string? Origin { get; }

    /// <summary>Copies the game itself, with its manual.</summary>
    /// <param name="target">The full path of the new game's folder.</param>
    /// <param name="name">The name of the new game.</param>
    /// <param name="adapt">
    /// Gets the full path and the text of each text file, and returns what to write instead. The path is that in
    /// <see cref="FolderBesideNewGames"/>, and the text still has the name of the template.
    /// </param>
    void CopyGame(string target, GameName name, Func<string, string, string>? adapt = null);

    /// <summary>Copies the tests of the game.</summary>
    /// <param name="target">The full path of the folder for the tests.</param>
    /// <param name="name">The name of the new game.</param>
    /// <param name="adapt">The same as for <see cref="CopyGame"/>.</param>
    void CopyTests(string target, GameName name, Func<string, string, string>? adapt = null);
}
