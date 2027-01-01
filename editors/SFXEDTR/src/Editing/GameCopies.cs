// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The part of the page of an effect that copies it into games and shows which ones have it.</summary>
internal sealed class GameCopies(EffectLibrary library)
{
    private static readonly string[] Answers = ["Replace it", "Cancel"];

    private ShelfEffect? effect;
    private readonly GameChoice<GameEffects> choice = new(library.GameList);
    private string[] copyNotes = [];
    private GameEffects? replaced;
    private string question = "";

    /// <summary>What happened last.</summary>
    public string LastNote { get; private set; } = "";

    public bool IsAsking => replaced is not null;

    /// <summary>Compares again after files changed.</summary>
    public void Refresh()
    {
        effect = null;
    }

    public void Show(ToolScreen screen, GameWindow window, ShelfEffect shown, bool isSaved)
    {
        if (effect != shown)
        {
            LastNote = effect?.Name == shown.Name || effect is null ? LastNote : "";
            effect = shown;
            Compare();
        }

        screen.Heading("Copy into a game");
        choice.Show(screen);
        screen.BeginDisabled(choice.Chosen is null || !isSaved);

        if (screen.Button("Copy") && choice.Chosen is GameEffects chosen)
        {
            Copy(chosen, canReplace: false);
        }

        screen.Hint("Puts a copy into the folder data/effects of the game. The game keeps it, also when you change the effect here later.");
        screen.EndDisabled();
        screen.SameLine();

        choice.ShowAnotherFolder(screen, window.AskForFile);
        screen.Note(isSaved ? LastNote : "Save your changes first. A game gets the saved version.");

        foreach (string note in copyNotes)
        {
            screen.Note(note);
        }

        AskBeforeReplacing(screen);
    }

    /// <summary>Takes the folder that somebody chose in the window of the system.</summary>
    public void ReadAnswers(InputState input)
    {
        if (choice.ReadAnswers(input.FileAnswers) is not (var added, var problem))
        {
            return;
        }

        if (added is null)
        {
            LastNote = problem;
            return;
        }

        Compare();
        LastNote = $"Press Copy to put the effect into {added.Title}.";
    }

    private void Copy(GameEffects target, bool canReplace)
    {
        if (!library.CanWrite)
        {
            LastNote = $"Nothing is copied while the editor is only tested. It would go to {target.GetPath(effect!)}.";
            return;
        }

        try
        {
            IReadOnlyList<string> inTheWay = target.Copy(effect!, library.Read, canReplace);

            if (inTheWay.Count > 0)
            {
                replaced = target;
                question = $"{target.Title} has other files with these names:\n{string.Join('\n', inTheWay)}\nReplacing them cannot be undone here.";
                return;
            }

            LastNote = $"Copied to {target.GetPath(effect!)}."
                + (target.HasLibrary ? "" : " The game's project does not use Shvlchck.Effects yet. The guide says how to add it.");
            Compare();
        }
        catch (Exception exception) when (exception is ShvlchckException or IOException or UnauthorizedAccessException)
        {
            LastNote = exception.Message;
        }
    }

    private void AskBeforeReplacing(ToolScreen screen)
    {
        if (replaced is null)
        {
            return;
        }

        int? answer = screen.Question("replace", "Replace the game's version?", question, Answers);

        if (answer is null)
        {
            return;
        }

        GameEffects target = replaced;
        replaced = null;

        if (answer == 0)
        {
            Copy(target, canReplace: true);
        }
    }

    private void Compare()
    {
        choice.Update();
        copyNotes =
        [
            .. library.Games.Select(found => (found.Title, Copy: found.Compare(effect!, library.Read)))
                .Where(found => found.Copy != EffectCopy.None)
                .Select(found => found.Copy == EffectCopy.Same
                    ? $"{found.Title} has this version."
                    : $"{found.Title} has a version that differs from this one."),
        ];
    }
}
