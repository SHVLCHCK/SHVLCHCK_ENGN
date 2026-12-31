// 261230_code
// 261230_documentation
namespace Shvlchck.Cli.New;

/// <summary>Starter, a small game with a ball, from which a new game is made when nothing else is asked for.</summary>
/// <param name="engineFolder">The engine's repository.</param>
internal sealed class StarterTemplate(string engineFolder) : IGameTemplate
{
    public string FolderBesideNewGames => StarterCopy.StarterFolderBesideNewGames;

    public string HelpFile => "src/data/art/look.json";

    public string? Origin => null;

    public void CopyGame(string target, GameName name, Func<string, string, string>? adapt = null)
    {
        StarterCopy.CopyGame(engineFolder, target, name, adapt);
    }

    public void CopyTests(string target, GameName name, Func<string, string, string>? adapt = null)
    {
        StarterCopy.CopyTests(engineFolder, target, name, adapt);
    }
}
