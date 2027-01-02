// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Panels;
using Shvlchck.PictureLibrary;
using Shvlchck.PictureLibrary.Adding;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>What somebody says about a new picture: Keep, Redo or Remove. What was removed can be taken back until the editor closes.</summary>
/// <param name="shelf">The library.</param>
/// <param name="canWrite">Whether files outside may change. Nothing does while the editor is only tested.</param>
internal sealed class SortingBox(PictureShelf shelf, bool canWrite)
{
    private const string WishField = "What should be different";

    private readonly Stack<RemovedPicture> removed = new();
    private BackgroundWork<SortedLibrary>? sorting;

    /// <summary>
    /// What the work has removed or put back. It is so as soon as the files are changed, also when the library cannot be read afterwards
    /// because of another picture.
    /// </summary>
    private RemovedPicture? justRemoved;
    private RemovedPicture? justRestored;

    /// <summary>The picture that is asked about, before it is removed.</summary>
    private LibraryPicture? leaving;

    /// <summary>The name of the picture for which words are written, or null.</summary>
    private string? writingFor;
    private string wish = "";
    private bool wantsKeyboard;
    private string note = "";

    /// <summary>The names of what was removed, with the last one first.</summary>
    public IEnumerable<string> Removed => removed.Select(picture => picture.Name);

    public string Note => note;

    public bool IsReading => sorting is not null;

    /// <summary>Takes over what was changed. Call it before the page is described.</summary>
    /// <returns>The library as it is now, or null when nothing was changed.</returns>
    public SortedLibrary? TakeOver()
    {
        if (sorting is not { IsFinished: true })
        {
            return null;
        }

        SortedLibrary? sorted = sorting.Take(out string? problem);
        sorting = null;
        note = AddingPage.WithoutCode(problem) ?? "";

        if (justRemoved is not null)
        {
            removed.Push(justRemoved);
        }

        if (justRestored is not null)
        {
            removed.Pop();
        }

        (justRemoved, justRestored) = (null, null);
        return sorted;
    }

    public void Wait()
    {
        sorting?.Wait();
    }

    /// <summary>Shows the three buttons of a new picture.</summary>
    public void Show(ToolScreen screen, LibraryPicture picture)
    {
        screen.Separator();

        if (shelf.IsPacked)
        {
            screen.Note($"It is new. {shelf.Refuse("say whether it stays")}");
            return;
        }

        screen.BeginDisabled(sorting is not null);
        screen.Heading("It is new. Does it stay?");

        if (picture.Card.Redo is string wished)
        {
            screen.Note($"To be drawn again: {wished}");
        }

        if (screen.Button("Keep"))
        {
            writingFor = null;
            Sort(picture.Name, (data, name) => NewPictureSorting.Keep(data, name));
        }

        screen.Hint("It is not new any more, and stays in the library.");
        screen.SameLine();

        if (screen.Button("Redo"))
        {
            writingFor = picture.Name;
            wish = picture.Card.Redo ?? "";
            wantsKeyboard = true;
        }

        screen.Hint("Write down what should be different. The next AI that draws pictures reads it.");
        screen.SameLine();

        if (screen.Button("Remove"))
        {
            writingFor = null;
            leaving = picture;
        }

        screen.Hint("Takes it out of the library. It asks first, and you can take it back.");

        if (writingFor == picture.Name)
        {
            ShowWish(screen, picture);
        }

        if (note.Length > 0)
        {
            screen.Note(note);
        }

        screen.EndDisabled();
    }

    /// <summary>Shows the button that brings back what was removed last, when something was.</summary>
    public void ShowTakingBack(ToolScreen screen)
    {
        if (!removed.TryPeek(out RemovedPicture? last))
        {
            return;
        }

        screen.BeginDisabled(sorting is not null);
        screen.Note($"{last.Title} is removed.");

        if (screen.Button("Take it back"))
        {
            Restore(last);
        }

        screen.Hint("Puts it back as it was. This works until you close the program.");
        screen.EndDisabled();

        if (note.Length > 0)
        {
            screen.Note(note);
        }

        screen.Separator();
    }

    /// <summary>Asks before something is removed. Call it in every step, after the page.</summary>
    public void ShowQuestion(ToolScreen screen)
    {
        if (leaving is not LibraryPicture picture)
        {
            return;
        }

        string text = $"{picture.Card.Name} leaves the library, with its folder. Games that copied it keep their copy. You can take it back until you close the program.";

        if (screen.Question("remove", "Remove this picture?", text, ["Remove it", "Keep it"]) is not int answer)
        {
            return;
        }

        leaving = null;

        if (answer == 0)
        {
            Remove(picture.Name);
        }
    }

    public void ReportState(GameState state)
    {
        state.Add("isSorting", sorting is not null);
        state.Add("writingFor", writingFor);
        state.Add("removed", string.Join(", ", Removed));
        state.Add("note", note);
    }

    private void ShowWish(ToolScreen screen, LibraryPicture picture)
    {
        if (wantsKeyboard && screen.GiveKeyboardTo(WishField))
        {
            wantsKeyboard = false;
        }

        screen.TextArea(WishField, ref wish, "Such as roof too bright", lines: 2, mostCharacters: NewPictureSorting.LongestWish);

        if (screen.Button("Write it down"))
        {
            writingFor = null;
            string words = wish;
            Sort(picture.Name, (data, name) => NewPictureSorting.AskToRedo(data, name, words));
        }

        screen.Hint("Writes it on the card of the picture. Empty words take an old wish away.");
        screen.SameLine();

        if (screen.Button("Cancel##redo"))
        {
            writingFor = null;
        }
    }

    private bool CanChange(out string folder)
    {
        folder = shelf.Data.Folder ?? throw new InvalidOperationException("A packed library has no buttons that change it.");

        if (!canWrite)
        {
            note = "Nothing changes while the editor is only tested.";
            return false;
        }

        return true;
    }

    private void Sort(string name, Action<GameData, string> change)
    {
        if (!CanChange(out string folder))
        {
            return;
        }

        GameData data = shelf.Data;
        note = "";
        sorting = new BackgroundWork<SortedLibrary>(() =>
        {
            change(data, name);
            return new SortedLibrary(ReadLibrary.Open(folder));
        });
    }

    private void Remove(string name)
    {
        if (!CanChange(out string folder))
        {
            return;
        }

        GameData data = shelf.Data;
        note = "";
        sorting = new BackgroundWork<SortedLibrary>(() =>
        {
            justRemoved = NewPictureSorting.Remove(data, name);
            return new SortedLibrary(ReadLibrary.Open(folder)) { Removed = justRemoved };
        });
    }

    private void Restore(RemovedPicture picture)
    {
        if (!CanChange(out string folder))
        {
            return;
        }

        GameData data = shelf.Data;
        note = "";
        sorting = new BackgroundWork<SortedLibrary>(() =>
        {
            NewPictureSorting.Restore(data, picture);
            justRestored = picture;
            return new SortedLibrary(ReadLibrary.Open(folder)) { Wanted = picture.Name };
        });
    }
}

/// <summary>The library after somebody sorted a picture.</summary>
/// <param name="Library">The library as it is now.</param>
internal sealed record SortedLibrary(ReadLibrary Library)
{
    /// <summary>The picture to choose, or null for the one that is chosen already.</summary>
    public string? Wanted { get; init; }

    /// <summary>The picture that was removed, or null.</summary>
    public RemovedPicture? Removed { get; init; }
}
