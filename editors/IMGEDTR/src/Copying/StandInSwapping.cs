// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Panels;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>The part of the right side that puts the chosen picture in the place of a stand-in. It does what the swap command does.</summary>
/// <param name="shelf">The library of pictures.</param>
/// <param name="engineFolder">The engine's repository, or an empty text when the editor does not run from it.</param>
/// <param name="canWrite">Whether files outside may change. Nothing does while the editor is only tested.</param>
internal sealed class StandInSwapping(PictureShelf shelf, string engineFolder, bool canWrite)
{
    private const float ListHeight = 88f;

    private static readonly string[] ReplaceAnswers = ["Replace them", "Cancel"];

    private string? listedFolder;
    private IReadOnlyList<StandIn> standIns = [];
    private string[] standInNames = [];
    private string[] drawingLines = [];
    private int chosen;
    private int chosenLine = -1;
    private LibraryPicture? shown;
    private List<string> notes = [];
    private string? question;

    /// <summary>Gets what happened last.</summary>
    public IReadOnlyList<string> Notes => notes;

    /// <summary>Gets the names of the stand-ins of the chosen game that are pictures.</summary>
    public IReadOnlyList<string> StandInNames => standInNames;

    /// <summary>Gets the lines of the chosen game that draw blocks.</summary>
    public IReadOnlyList<string> DrawingLines => drawingLines;

    public bool IsAsking => question is not null;

    /// <summary>Forgets what was read, so that the game is read again.</summary>
    public void Refresh()
    {
        listedFolder = null;
    }

    public void Show(ToolScreen screen, GameFolder? game, LibraryPicture picture)
    {
        if (picture != shown)
        {
            shown = picture;
            notes = [];
            question = null;
        }

        if (game is null)
        {
            listedFolder = null;
            standIns = [];
            standInNames = [];
            drawingLines = [];
            notes = [];
            return;
        }

        if (game.DataFolder != listedFolder)
        {
            if (listedFolder is not null)
            {
                notes = [];
            }

            Read(game);
        }

        screen.Heading("Put it in the place of a stand-in");

        if (standInNames.Length == 0)
        {
            screen.Note($"{game.Title} has no picture that stands in for a real one.");
        }
        else
        {
            ShowSwap(screen, game, picture);
        }

        foreach (string note in notes)
        {
            screen.Note(note);
        }

        if (drawingLines.Length > 0)
        {
            screen.Note("Blocks are drawn by code and have no file. These lines draw them:");
            screen.List("drawing lines", drawingLines, ref chosenLine, Math.Min(drawingLines.Length, 4) * 26f + 8f);
            screen.Note($"\"{StandInFinder.GuideSection}\" in docs/man/AI-Guide.md shows how a picture takes their place.");
        }

        AskBeforeReplacing(screen, game, picture);
    }

    public void ReportState(GameState state)
    {
        state.Add("standIns", string.Join('\n', standInNames));
        state.Add("drawingLines", drawingLines.Length);
        state.Add("notes", string.Join('\n', notes));
        state.Add("isAsking", IsAsking);
    }

    private void ShowSwap(ToolScreen screen, GameFolder game, LibraryPicture picture)
    {
        screen.List("stand-ins", standInNames, ref chosen, (Math.Min(standInNames.Length, 4) * 26f) + 8f);

        if (picture.IsReserved)
        {
            screen.Note("A swap takes no main character, as the command swap does not. Copy it into the game instead.");
        }

        screen.BeginDisabled(picture.IsReserved || chosen < 0);

        if (screen.Button("Swap it in"))
        {
            notes = [];
            Swap(game, picture, canReplace: false);
        }

        screen.Hint("Puts the picture above where the chosen stand-in is. The files of the game that name it are changed too.");
        screen.EndDisabled();
    }

    private void Read(GameFolder game)
    {
        listedFolder = game.DataFolder;
        chosenLine = -1;

        try
        {
            StandInFinder finder = new(FindEngine(game), Path.GetDirectoryName(game.DataFolder)!);
            standIns = [.. finder.FindFiles().Where(standIn => standIn.Files.Any(file => file.EndsWith(".png", StringComparison.Ordinal)))];
            drawingLines = [.. finder.FindDrawing().Select(found => $"{found}  {found.Text}")];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            standIns = [];
            drawingLines = [];
            notes = [exception.Message];
        }

        standInNames = [.. standIns.Select(Describe)];
        chosen = standIns.Count == 0 ? -1 : Math.Clamp(chosen, 0, standIns.Count - 1);
    }

    /// <summary>The download knows no engine of its own, so the game says with which one it is built.</summary>
    private string FindEngine(GameFolder game)
    {
        return engineFolder.Length > 0 ? engineFolder : GameSources.FindEngineFolder(game.DataFolder) ?? string.Empty;
    }

    private static string Describe(StandIn standIn)
    {
        string folder = Path.GetDirectoryName(standIn.Files[0])!.Replace('\\', '/');
        return folder.Length == 0 ? standIn.Name : $"{standIn.Name} ({folder})";
    }

    private void Swap(GameFolder game, LibraryPicture picture, bool canReplace)
    {
        StandIn old = standIns[chosen];

        if (!canWrite)
        {
            notes = [$"Nothing is swapped while the editor is only tested. It would change {game.Title}."];
            return;
        }

        try
        {
            GameSources sources = GameSources.Open(game.DataFolder, FindEngine(game));
            SwapResult result = new StandInSwap(sources, shelf.Data).Swap(old, picture.Name, canReplace);

            if (result.InTheWay.Count > 0)
            {
                question = $"{game.Title} has other files with these names:\n{string.Join('\n', result.InTheWay)}\nReplacing them cannot be undone here.";
                return;
            }

            notes =
            [
                $"Swapped {old.Name} for {string.Join(" and ", result.NewFiles)}. Look at the game now, because a new picture can have another size.",
            ];

            if (result.MissingMovements.Count > 0)
            {
                notes.Add(
                    $"The new picture does not have these movements, which the old one had: {string.Join(", ", result.MissingMovements)}. "
                        + "Change the code that asks for them.");
            }

            listedFolder = null;
        }
        catch (Exception exception) when (exception is StandInException or ShvlchckException or IOException or UnauthorizedAccessException)
        {
            notes = [exception.Message];
        }
    }

    private void AskBeforeReplacing(ToolScreen screen, GameFolder game, LibraryPicture picture)
    {
        if (question is null)
        {
            return;
        }

        int? answer = screen.Question("replaceForSwap", "Replace the game's files?", question, ReplaceAnswers);

        if (answer is null)
        {
            return;
        }

        question = null;

        if (answer == 0)
        {
            Swap(game, picture, canReplace: true);
        }
    }
}
