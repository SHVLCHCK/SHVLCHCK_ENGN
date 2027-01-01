// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Panels;
using Shvlchck.PictureLibrary;
using Shvlchck.PictureLibrary.Coloring;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>Changes the colors of a picture, shows it beside a person, and saves it as a new picture of the library.</summary>
/// <param name="shelf">The library.</param>
/// <param name="shown">The large picture of this page.</param>
/// <param name="painter">Draws it.</param>
/// <param name="file">The sizes.</param>
/// <param name="engineFolder">The engine's repository, or an empty text when the editor does not run from it.</param>
/// <param name="canWrite">Whether files outside may change. Nothing does while the editor is only tested.</param>
internal sealed class ColoringPage(
    PictureShelf shelf, ChosenPicture shown, PicturePainter painter, EditorFile file, string engineFolder, bool canWrite)
{
    private const int MostParts = 14;
    private const int MostAboutLetters = 300;

    private readonly Dictionary<string, ColorDraft> drafts = new(StringComparer.Ordinal);
    private readonly ColorPreview preview = new(shown);
    private readonly PartsList parts = new(shown);
    private BackgroundWork<ColorDraft>? reading;
    private BackgroundWork<AddedPicture>? saving;
    private LibraryPicture? picture;
    private string note = "";

    /// <summary>The tab in which a picture gets new colors, or null when none does.</summary>
    public EditorPage? Tab { get; private set; }

    /// <summary>The colors of the picture, or null while they are read.</summary>
    public ColorDraft? Draft => picture is null ? null : drafts.GetValueOrDefault(picture.Name);

    public ChosenPicture Shown => shown;

    /// <summary>What happened last.</summary>
    public string Note => note;

    /// <summary>Whether the picture that shows was drawn from its recipe, and does not only come close to that.</summary>
    public bool IsExact => preview.IsExact;

    public bool IsReading => reading is not null || saving is not null || preview.IsDrawing || shown.IsReading;

    /// <summary>Begins to change the colors of a picture, or goes on with them.</summary>
    /// <param name="tab">The tab that the picture is in.</param>
    /// <param name="chosen">The picture.</param>
    /// <param name="part">The movement or the piece to begin with.</param>
    public void Open(EditorPage tab, LibraryPicture chosen, string? part)
    {
        Tab = tab;
        picture = chosen;
        note = "";
        preview.Restart();
        shown.Show(chosen, part);

        if (Draft is null)
        {
            GameData data = shelf.Data;
            reading = new BackgroundWork<ColorDraft>(() => ColorDraft.Read(data, chosen));
        }
    }

    /// <summary>Takes over what was read, drawn and saved. Call it before the page is described.</summary>
    /// <returns>The picture that was saved, or null.</returns>
    public AddedPicture? TakeOver()
    {
        shown.TakeOver();
        preview.TakeOver();

        if (reading is { IsFinished: true })
        {
            if (reading.Take(out string? problem) is ColorDraft draft)
            {
                drafts[draft.Picture.Name] = draft;
            }

            note = problem ?? "";
            reading = null;
        }

        if (saving is not { IsFinished: true })
        {
            return null;
        }

        AddedPicture? saved = saving.Take(out string? mistake);
        saving = null;
        note = mistake ?? "";

        if (saved is not null)
        {
            drafts.Remove(picture!.Name);
            Close();
        }

        return saved;
    }

    /// <summary>Describes the whole page.</summary>
    public void Show(ToolScreen screen)
    {
        // While it is saved, nothing may change that is being saved.
        screen.BeginDisabled(saving is not null);
        screen.BeginArea("recolored picture", AreaSide.Left, file.LibraryWidth, file.LeastAreaWidth);
        ShowLeft(screen);
        screen.EndArea();
        screen.BeginArea("colors", AreaSide.Right, file.ChosenWidth, file.LeastAreaWidth);
        ShowColors(screen);
        screen.EndArea();
        screen.BeginArea("large picture area", AreaSide.Rest);
        ShowMiddle(screen);
        screen.EndArea();
        screen.EndDisabled();

        if (Draft is ColorDraft draft)
        {
            if (!screen.IsChanging)
            {
                draft.History.Settle();
            }

            preview.Step(draft, screen.IsChanging);
        }
    }

    /// <summary>Lets the picture move on by one step.</summary>
    public void Step()
    {
        shown.Step();
    }

    public void Draw(float blend)
    {
        shown.Draw(blend);
    }

    /// <summary>Waits for everything that is read, drawn or saved now.</summary>
    public void Wait()
    {
        reading?.Wait();
        saving?.Wait();
        preview.Wait();
        shown.Wait();
    }

    public void ReportState(GameState state)
    {
        state.Add("picture", picture?.Name);
        state.Add("part", shown.Part);
        state.Add("isExact", IsExact);
        state.Add("isChangingColors", shown.IsChangingImage);
        state.Add("isDrawing", preview.IsDrawing);
        state.Add("isSaving", saving is not null);
        state.Add("isChanged", Draft?.Colors.IsChanged ?? false);
        state.Add("colors", string.Join(", ", Draft?.Colors.Groups.Select(group => $"{group.Name} {WriteColor(group.Color)}") ?? []));
        state.Add("name", Draft?.Title);
        state.Add("hasPerson", shown.Person is not null);
        state.Add("note", note);
    }

    private static string WriteColor(Color color)
    {
        return Core.DataColorConverter.Write(color);
    }

    private void Close()
    {
        Tab = null;
        picture = null;
        reading = null;
        preview.Restart();
        shown.Show(null);
    }

    private void ShowLeft(ToolScreen screen)
    {
        if (screen.Button("Back to the library"))
        {
            Close();
            return;
        }

        screen.Hint("Your colors stay here until you close the program, also when they are not saved.");
        screen.Heading(picture!.Card.Name);
        screen.Note(picture.Card.About);
        parts.Show(screen, MostParts);
    }

    private void ShowColors(ToolScreen screen)
    {
        screen.Heading("Colors");

        if (Draft is ColorDraft draft)
        {
            screen.Note("Click a color to change it. The largest ones come first.");
            ColorFields.Show(screen, draft);
        }
    }

    private void ShowMiddle(ToolScreen screen)
    {
        if (picture is null)
        {
            return;
        }

        float width = screen.GetFreeWidth();

        if (width > 0f)
        {
            // A wide window has room for more, but the fields below have to stay in sight.
            float most = MathF.Max(file.LeastAreaWidth, screen.GetFreeHeight() - file.SavingHeight);
            float height = MathF.Min(most, width * file.ChosenPictureShape);
            OwnControl place = screen.AddOwnControl("large picture", height / file.ChosenPictureShape, height);
            painter.PaintLarge(screen, picture.Card, shown.Shown, shown.Person, place.Area);
        }

        if (Draft is ColorDraft draft)
        {
            ShowHistory(screen, draft);
            screen.Note(DescribeState(draft));
            screen.Separator();
            ShowSaving(screen, draft);
        }
        else
        {
            screen.Note(note);
        }
    }

    private void ShowHistory(ToolScreen screen, ColorDraft draft)
    {
        ChangeHistory<RecipeColors> history = draft.History;
        screen.BeginDisabled(!history.CanUndo);
        bool isUndo = screen.Button("Undo");
        screen.Hint(history.UndoName is string undone ? $"Takes the last change back: {undone}." : "Nothing was changed yet.");
        screen.EndDisabled();
        screen.SameLine();
        screen.BeginDisabled(!history.CanRedo);
        bool isRedo = screen.Button("Redo");
        screen.Hint(history.RedoName is string redone ? $"Does this again: {redone}." : "Nothing was taken back.");
        screen.EndDisabled();
        screen.SameLine();
        screen.BeginDisabled(!draft.Colors.IsChanged);

        if (screen.Button("Back to the first colors"))
        {
            history.Change("Back to the first colors", draft.First);
            history.Settle();
        }

        screen.Hint("All colors as the library has them. Undo brings yours back.");
        screen.EndDisabled();

        if (isUndo || (saving is null && screen.WasShortcutPressed('z')))
        {
            history.Undo();
        }

        if (isRedo || (saving is null && (screen.WasShortcutPressed('y') || screen.WasShortcutPressed('z', hasShift: true))))
        {
            history.Redo();
        }
    }

    private string DescribeState(ColorDraft draft)
    {
        if ((preview.Problem ?? shown.Problem) is string problem)
        {
            return problem;
        }

        return preview.IsExact
            ? "The picture of the library stays as it is."
            : "These colors are close. The exact ones are drawn now.";
    }

    private void ShowSaving(ToolScreen screen, ColorDraft draft)
    {
        string title = draft.Title;
        string about = draft.About;

        if (screen.TextField("New name", ref title, "Such as House by the sea", NewPicture.LongestTitle))
        {
            draft.Title = title;
            note = "";
        }

        screen.Hint("The name of the new picture, which is also that of its folder.");

        if (screen.TextArea("It shows", ref about, lines: 2, mostCharacters: MostAboutLetters, isNameBeside: true))
        {
            draft.About = about;
        }

        screen.Hint("What can be seen in the new picture, in a sentence or two. The card and the page with all pictures have it.");
        screen.BeginDisabled(!draft.Colors.IsChanged);

        if (screen.Button("Save as a new picture"))
        {
            Save(draft);
        }

        screen.Hint(draft.Colors.IsChanged ? "Adds it to the library, with a card and a recipe of its own." : "Change a color first.");
        screen.EndDisabled();

        if (note.Length > 0)
        {
            screen.Note(note);
        }
        else if (draft.Colors.IsChanged && draft.About == draft.Picture.Card.About)
        {
            screen.Note("Correct the colors in the sentence too.");
        }
    }

    private void Save(ColorDraft draft)
    {
        if (shelf.Data.Folder is not string folder)
        {
            note = "The library is packed into this program. Start the editor from the engine to save pictures.";
            return;
        }

        NewPicture saver = new(shelf.Data, draft.Picture);

        if (saver.FindMistake(draft.Title, shelf.Pictures) is string mistake)
        {
            note = mistake;
            return;
        }

        if (!canWrite)
        {
            string place = Path.Combine(folder, LibraryPictures.Folder, saver.FindName(draft.Title));
            note = $"Nothing is saved while the editor is only tested. It would go to {CopyTarget.Describe(place, engineFolder)}.";
            return;
        }

        (RecipeColors colors, string title, string about) = (draft.Colors, draft.Title, draft.About);
        note = "Saving it. A large figure takes some seconds.";
        saving = new BackgroundWork<AddedPicture>(() =>
        {
            string name = saver.Save(draft.Recolor, colors, title, about);
            return new AddedPicture(name, ReadLibrary.Open(folder));
        });
    }
}

/// <summary>A picture that was just added to the library.</summary>
/// <param name="Name">The name of its folder.</param>
/// <param name="Library">The library with it.</param>
internal sealed record AddedPicture(string Name, ReadLibrary Library);
