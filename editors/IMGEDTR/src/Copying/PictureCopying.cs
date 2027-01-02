// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Engine;
using Shvlchck.Panels;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>The part of the right side that copies the chosen picture into a game. It does what the pictures command does.</summary>
/// <param name="shelf">The library of pictures.</param>
/// <param name="games">The games.</param>
/// <param name="canWrite">Whether files outside may change. Nothing does while the editor is only tested.</param>
internal sealed class PictureCopying(PictureShelf shelf, GameList<GameFolder> games, bool canWrite)
{
    private static readonly string[] ReplaceAnswers = ["Replace them", "Cancel"];
    private static readonly string[] ReservedAnswers = ["Copy it", "Cancel"];

    private readonly GameChoice<GameFolder> choice = new(games);

    private LibraryPicture? shown;
    private bool isChoiceCurrent;
    private List<string> notes = [];
    private string? line;
    private (GameFolder Game, string Question)? replacing;
    private bool isAskingAboutReserved;

    /// <summary>Gets the chosen game, or null when there is none.</summary>
    public GameFolder? Game => choice.Chosen;

    /// <summary>Gets what happened last.</summary>
    public IReadOnlyList<string> Notes => notes;

    /// <summary>Gets the line that shows the copied picture in the game, or null.</summary>
    public string? Line => line;

    /// <summary>The line, in the step in which somebody wants to copy it, and otherwise null.</summary>
    public string? CopiedText { get; private set; }

    public bool IsAsking => replacing is not null || isAskingAboutReserved;

    /// <summary>Shows the choice of a game, and the button that copies.</summary>
    public void Show(ToolScreen screen, GameWindow window, LibraryPicture picture)
    {
        CopiedText = null;

        if (!isChoiceCurrent)
        {
            isChoiceCurrent = true;
            choice.Update();
        }

        if (picture != shown)
        {
            shown = picture;
            Forget();
        }

        screen.Heading("Copy into a game");

        if (choice.Show(screen))
        {
            Forget();
        }

        screen.BeginDisabled(Game is null);

        if (screen.Button("Copy") && Game is GameFolder game)
        {
            Start(game, picture);
        }

        screen.Hint("Puts a copy into the folder data/pictures of the game. Nothing of the game's is replaced without asking.");
        screen.EndDisabled();
        screen.SameLine();
        choice.ShowAnotherFolder(screen, window.AskForFile);

        if (games.Games.Count == 0)
        {
            screen.Note("Press Another folder, and choose the folder of your game.");
        }

        foreach (string note in notes)
        {
            screen.Note(note);
        }

        if (line is not null)
        {
            screen.Text(line);

            if (screen.Button("Copy the line"))
            {
                CopiedText = line;
            }

            screen.Hint("Copies the line above, to paste it into a file of the game.");
        }

        AskAboutReserved(screen, picture);
        AskBeforeReplacing(screen, picture);
    }

    /// <summary>Takes the folder that somebody chose in the window of the system.</summary>
    public void ReadAnswers(InputState input)
    {
        if (choice.ReadAnswers(input.FileAnswers) is not (var added, var problem))
        {
            return;
        }

        Forget();

        if (added is null)
        {
            notes = problem.Length == 0 ? [] : [problem];
            return;
        }

        notes = [$"Press Copy to put the picture into {added.Title}."];
    }

    public void ReportState(GameState state)
    {
        state.Add("game", Game?.Title);
        state.Add("notes", string.Join('\n', notes));
        state.Add("line", line);
        state.Add("isAsking", IsAsking);
        state.Add("question", replacing?.Question);
    }

    private void Forget()
    {
        notes = [];
        line = null;
        replacing = null;
        isAskingAboutReserved = false;
    }

    private void Start(GameFolder game, LibraryPicture picture)
    {
        Forget();

        if (picture.IsReserved)
        {
            isAskingAboutReserved = true;
            return;
        }

        Copy(game, picture, canReplace: false);
    }

    private void Copy(GameFolder game, LibraryPicture picture, bool canReplace)
    {
        if (!canWrite)
        {
            notes = [$"Nothing is copied while the editor is only tested. It would go to {CopyTarget.Describe(new PictureCopies(shelf.Data, game).GetFolder(picture), games.EngineFolder ?? string.Empty)}."];
            return;
        }

        try
        {
            PictureCopies copies = new(shelf.Data, game);

            if (picture.FileNames.All(name => game.Has(new CopiedFile(name, shelf.Data.ReadBytes(name)))))
            {
                notes = [$"{game.Title} has this picture already. Nothing changed."];
                Advise(game, picture);
                return;
            }

            IReadOnlyList<string> inTheWay = copies.Copy(picture, canReplace);

            if (inTheWay.Count > 0)
            {
                string names = string.Join('\n', inTheWay.Select(path => Path.GetRelativePath(game.DataFolder, path).Replace('\\', '/')));
                replacing = (game, $"{game.Title} has other files with these names:\n{names}\nReplacing them cannot be undone here.");
                return;
            }

            notes = [$"Copied to {CopyTarget.Describe(copies.GetFolder(picture), games.EngineFolder ?? string.Empty)}."];
            Advise(game, picture);
        }
        catch (Exception exception) when (exception is ShvlchckException or IOException or UnauthorizedAccessException)
        {
            notes = [exception.Message];
        }
    }

    /// <summary>Says how the game shows the picture. The line with the code or the data is shown alone, so that it can be copied.</summary>
    private void Advise(GameFolder game, LibraryPicture picture)
    {
        PictureAdvice advice = PictureAdvice.Create(picture, new PictureFiles(shelf.Data));
        string? code = advice.Lines.FirstOrDefault(text => text.StartsWith("  ", StringComparison.Ordinal));
        line = (code ?? advice.Lines[0]).Trim();

        if (code is not null)
        {
            notes.Add(advice.Lines[0]);
        }

        if (advice.Library is string needed && !game.Uses(needed))
        {
            notes.Add($"The game does not use {needed} yet. Add it to its project file.");
        }
    }

    private void AskAboutReserved(ToolScreen screen, LibraryPicture picture)
    {
        if (!isAskingAboutReserved)
        {
            return;
        }

        int? answer = screen.Question(
            "reserved",
            "A main character",
            $"{picture.Card.Name} is one of our main characters, and those belong to our own stories. Copy it only into a game that is one of them.",
            ReservedAnswers);

        if (answer is null)
        {
            return;
        }

        isAskingAboutReserved = false;

        if (answer == 0 && Game is GameFolder game)
        {
            Copy(game, picture, canReplace: false);
        }
    }

    private void AskBeforeReplacing(ToolScreen screen, LibraryPicture picture)
    {
        if (replacing is not (GameFolder game, string question))
        {
            return;
        }

        int? answer = screen.Question("replace", "Replace the game's files?", question, ReplaceAnswers);

        if (answer is null)
        {
            return;
        }

        replacing = null;

        if (answer == 0)
        {
            Copy(game, picture, canReplace: true);
        }
    }
}
