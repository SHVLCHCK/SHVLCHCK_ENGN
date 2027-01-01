// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Panels;

/// <summary>The controls with which somebody chooses a game: a list of them, and a button for one in another folder.</summary>
/// <typeparam name="TGame">What the editor knows about a game.</typeparam>
/// <param name="games">The games.</param>
internal sealed class GameChoice<TGame>(GameList<TGame> games)
    where TGame : class
{
    private const string QuestionName = "gameFolder";
    private const string Nothing = "Choose a game";

    private static readonly FileQuestion FolderQuestion = new(QuestionName, FileQuestionKind.ChooseFolder);

    private string[] names = [Nothing];
    private string chosenFolder = "";
    private int index;

    /// <summary>Gets the chosen game, or null when there is none.</summary>
    public TGame? Chosen => index > 0 && index <= games.Games.Count ? games.Games[index - 1] : null;

    /// <summary>Takes over the games of the list, and keeps the chosen one.</summary>
    public void Update()
    {
        string[] titles = [.. games.Games.Select(games.FindTitle)];
        names = [Nothing, .. games.Games.Select((game, place) => Describe(game, titles, titles[place]))];
        index = games.Games.Select(games.FindDataFolder).ToList().IndexOf(chosenFolder) + 1;
    }

    /// <summary>Shows the list.</summary>
    /// <returns>True in the step in which somebody chose another game.</returns>
    public bool Show(ToolScreen screen)
    {
        if (!screen.Choice("Game", names, ref index))
        {
            return false;
        }

        chosenFolder = Chosen is TGame game ? games.FindDataFolder(game) : "";
        return true;
    }

    /// <summary>Shows the button for a game that is not in the list.</summary>
    /// <param name="screen">The screen.</param>
    /// <param name="ask">Opens the window of the system that asks for the folder.</param>
    public void ShowAnotherFolder(ToolScreen screen, Action<FileQuestion> ask)
    {
        if (screen.Button("Another folder"))
        {
            ask(FolderQuestion);
        }

        screen.Hint("Chooses a game that is not in the engine's folder.");
    }

    /// <summary>Takes the folder that somebody chose in the window of the system.</summary>
    /// <returns>
    /// Null when nobody answered. Otherwise the game, which is chosen now, or null with what is wrong. The words are empty when somebody only
    /// closed the window.
    /// </returns>
    public (TGame? Game, string Problem)? ReadAnswers(IReadOnlyList<FileAnswer> answers)
    {
        (TGame? Game, string Problem)? result = null;

        foreach (FileAnswer answer in answers.Where(answer => answer.Question == QuestionName))
        {
            result = (null, answer.Problem ?? "");

            if (answer.Path is not string path)
            {
                continue;
            }

            try
            {
                TGame added = games.Add(path);
                chosenFolder = games.FindDataFolder(added);
                Update();
                result = (added, "");
            }
            catch (ShvlchckException exception)
            {
                result = (null, exception.Message);
            }
        }

        return result;
    }

    /// <summary>Two games with the same title get their folder behind it.</summary>
    private string Describe(TGame game, string[] titles, string title)
    {
        if (titles.Count(other => other == title) < 2)
        {
            return title;
        }

        DirectoryInfo? folder = Directory.GetParent(games.FindDataFolder(game));
        folder = folder?.Name == "src" ? folder.Parent : folder;
        return $"{title} ({folder?.Name})";
    }
}
