// 270101_code
// 270101_documentation
namespace Shvlchck.Panels;

/// <summary>
/// The games into which an editor can copy what it makes: those in the engine's folder, and those elsewhere that somebody chose before.
/// </summary>
/// <typeparam name="TGame">What the editor knows about a game.</typeparam>
/// <param name="dataFolder">The folder with the data of the editor, or null when it is packed into the program.</param>
/// <param name="remembered">Gives the data folders of the games that were chosen before.</param>
/// <param name="remember">Keeps the data folder of a game that was chosen.</param>
/// <param name="tryOpen">Opens a game, or gives null when the folder is none that the editor can use.</param>
/// <param name="open">Opens a game, or throws with a message that says why not.</param>
/// <param name="findDataFolder">Gives the data folder of a game.</param>
/// <param name="findTitle">Gives the name of a game that players read.</param>
internal sealed class GameList<TGame>(
    string? dataFolder,
    Func<IReadOnlyList<string>> remembered,
    Action<string> remember,
    Func<string, TGame?> tryOpen,
    Func<string, TGame> open,
    Func<TGame, string> findDataFolder,
    Func<TGame, string> findTitle)
    where TGame : class
{
    private readonly string? gamesFolder = dataFolder is null ? null : FindGamesFolder(dataFolder);

    /// <summary>Gets the games in the order of their titles. It is empty until <see cref="Reload"/> was called.</summary>
    public IReadOnlyList<TGame> Games { get; private set; } = [];

    /// <summary>Gets the engine's repository, or null when the editor does not run from it.</summary>
    public string? EngineFolder => gamesFolder is null ? null : Path.GetDirectoryName(gamesFolder);

    /// <summary>Finds the games next to the editors, when the editor runs from the repository.</summary>
    /// <param name="dataFolder">The folder with the data of the editor.</param>
    public static string? FindGamesFolder(string dataFolder)
    {
        for (DirectoryInfo? parent = Directory.GetParent(dataFolder); parent is not null; parent = parent.Parent)
        {
            string games = Path.Combine(parent.FullName, "games");

            if (Directory.Exists(games) && Directory.Exists(Path.Combine(parent.FullName, "editors")))
            {
                return games;
            }
        }

        return null;
    }

    public string FindDataFolder(TGame game)
    {
        return findDataFolder(game);
    }

    public string FindTitle(TGame game)
    {
        return findTitle(game);
    }

    /// <summary>Looks for the games again.</summary>
    public void Reload()
    {
        Games =
        [
            .. FindFolders().Concat(remembered())
                .Select(tryOpen)
                .OfType<TGame>()
                .DistinctBy(findDataFolder)
                .OrderBy(findTitle, StringComparer.CurrentCultureIgnoreCase),
        ];
    }

    /// <summary>Takes a game that somebody chose, and remembers it when it is not known yet.</summary>
    /// <param name="folder">The folder of the game.</param>
    public TGame Add(string folder)
    {
        TGame game = open(folder);
        string data = findDataFolder(game);

        if (Games.FirstOrDefault(known => findDataFolder(known) == data) is TGame found)
        {
            return found;
        }

        remember(data);
        Reload();
        return Games.First(known => findDataFolder(known) == data);
    }

    /// <summary>Gets the folders that can be games: those in games, and those in games/prototypes, where our own are.</summary>
    private IEnumerable<string> FindFolders()
    {
        if (gamesFolder is null)
        {
            return [];
        }

        string prototypes = Path.Combine(gamesFolder, "prototypes");
        IEnumerable<string> folders = Directory.EnumerateDirectories(gamesFolder);
        return Directory.Exists(prototypes) ? folders.Concat(Directory.EnumerateDirectories(prototypes)) : folders;
    }
}
