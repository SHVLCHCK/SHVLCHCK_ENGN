// 270101_code
// 270101_documentation
using System.Globalization;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Panels;
using Shvlchck.PictureLibrary;
using Shvlchck.PictureLibrary.Adding;
using Shvlchck.PictureLibrary.Coloring;
using Shvlchck.PictureLibrary.Drawing;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>A file that somebody dragged onto the window: the picture, large, with what its card will say, and one button that adds it.</summary>
/// <param name="shelf">The library.</param>
/// <param name="graphics">The graphics card.</param>
/// <param name="painter">Draws the picture.</param>
/// <param name="file">The sizes.</param>
/// <param name="engineFolder">The engine's repository, or an empty text when the editor does not run from it.</param>
/// <param name="canWrite">Whether files outside may change. Nothing does while the editor is only tested.</param>
internal sealed class AddingPage(
    PictureShelf shelf, GraphicsDevice graphics, PicturePainter painter, EditorFile file, string engineFolder, bool canWrite)
{
    private const int MostAboutLetters = 300;
    private const int ThemesInALine = 3;

    private static readonly PictureKind[] Kinds = Enum.GetValues<PictureKind>();
    private static readonly PictureStyle[] Styles = Enum.GetValues<PictureStyle>();
    private static readonly PictureView[] Views = Enum.GetValues<PictureView>();
    private static readonly PictureTheme[] Themes = Enum.GetValues<PictureTheme>();
    private static readonly string[] KindNames = [.. Kinds.Select(DescribeOne)];
    private static readonly string[] StyleNames = [.. Styles.Select(PictureWords.Describe)];
    private static readonly string[] ViewNames = [.. Views.Select(PictureWords.Describe)];

    private BackgroundWork<ReadFile>? reading;
    private BackgroundWork<AddedPicture>? saving;
    private IncomingPicture? picture;
    private OwnPictureCard? card;
    private PictureCard? preview;
    private StillPicture? shown;
    private string size = "";
    private string note = "";
    private bool isCancelled;

    /// <summary>The tab in which a picture is added, or null when none is.</summary>
    public EditorPage? Tab { get; private set; }

    /// <summary>Why the last file cannot be a picture, until somebody has read it. Null when nothing is wrong.</summary>
    public string? Problem { get; private set; }

    /// <summary>What the card will say, or null while no picture is there.</summary>
    public OwnPictureCard? Card => card;

    /// <summary>What happened last.</summary>
    public string Note => note;

    public bool IsReading => reading is not null || saving is not null;

    /// <summary>Takes what was dragged onto the window. Only one PNG file begins a page, and everything else gets a sentence.</summary>
    /// <param name="tab">The tab that is open.</param>
    /// <param name="files">The files, which are only read.</param>
    public void Take(IReadOnlyList<DroppedFile> files, EditorPage tab)
    {
        // While one is saved, nothing may change.
        if (saving is not null)
        {
            return;
        }

        if (files.Count != 1)
        {
            Problem = string.Create(CultureInfo.InvariantCulture, $"These are {files.Count} files. Drag one picture at a time.");
            return;
        }

        if (shelf.Data.Folder is not string folder)
        {
            Problem = "The library is packed into this program. Start the editor from the engine to add pictures.";
            return;
        }

        DroppedFile dropped = files[0];
        LibraryPictures pictures = shelf.Pictures;
        reading = new BackgroundWork<ReadFile>(() =>
        {
            IncomingPicture read = IncomingPicture.Read(dropped.Name, dropped.ReadBytes());
            return new ReadFile(tab, read, OwnPicture.Guess(read, pictures, folder));
        });
    }

    /// <summary>Takes over what was read and saved. Call it before the page is described.</summary>
    /// <returns>The picture that was added, or null.</returns>
    public AddedPicture? TakeOver()
    {
        // Not in the step of the press, which still draws the large picture that closing frees.
        if (isCancelled)
        {
            Close();
        }

        if (reading is { IsFinished: true })
        {
            if (reading.Take(out string? problem) is ReadFile read)
            {
                Open(read);
            }

            Problem = WithoutCode(problem);
            reading = null;
        }

        if (saving is not { IsFinished: true })
        {
            return null;
        }

        AddedPicture? saved = saving.Take(out string? mistake);
        saving = null;
        note = WithoutCode(mistake) ?? "";

        if (saved is not null)
        {
            Close();
        }

        return saved;
    }

    public void Wait()
    {
        reading?.Wait();
        saving?.Wait();
    }

    /// <summary>Asks the person to read why a file cannot be a picture. It shows over every page.</summary>
    public void ShowProblem(ToolScreen screen)
    {
        if (Problem is not null && screen.Question("not added", "This cannot be added", Problem, ["OK"]) is not null)
        {
            Problem = null;
        }
    }

    /// <summary>Describes the whole page.</summary>
    public void Show(ToolScreen screen)
    {
        if (picture is null || card is null)
        {
            return;
        }

        screen.BeginDisabled(saving is not null);
        screen.BeginArea("added file", AreaSide.Left, file.LibraryWidth, file.LeastAreaWidth);
        ShowFile(screen);
        screen.EndArea();
        screen.BeginArea("added card", AreaSide.Right, file.ChosenWidth, file.LeastAreaWidth);

        if (card is not null)
        {
            ShowCard(screen);
        }

        screen.EndArea();
        screen.BeginArea("added picture", AreaSide.Rest);
        ShowMiddle(screen);
        screen.EndArea();
        screen.EndDisabled();
    }

    public void ReportState(GameState state)
    {
        state.Add("isOpen", Tab is not null);
        state.Add("isSaving", saving is not null);
        state.Add("name", card?.Title);
        state.Add("about", card?.About);
        state.Add("kind", card?.Kind.ToString());
        state.Add("style", card?.Style.ToString());
        state.Add("view", card?.View.ToString());
        state.Add("themes", string.Join(", ", card?.Themes ?? []));
        state.Add("problem", Problem);
        state.Add("note", note);
    }

    /// <summary>A person needs the sentence, and not the code by which the error is looked up.</summary>
    internal static string? WithoutCode(string? message)
    {
        string code = LibraryPictures.ErrorCode + ": ";
        return message?.StartsWith(code, StringComparison.Ordinal) == true ? message[code.Length..] : message;
    }

    private static string DescribeOne(PictureKind kind)
    {
        return kind switch
        {
            PictureKind.Person => "Person",
            PictureKind.Animal => "Animal or creature",
            PictureKind.House => "House",
            PictureKind.Plant => "Plant",
            PictureKind.Fence => "Fence",
            PictureKind.Thing => "Thing",
            PictureKind.Ground => "Ground or wall",
            _ => "Far away",
        };
    }

    private void Open(ReadFile read)
    {
        Close();
        Tab = read.Tab;
        picture = read.Picture;
        card = read.Guessed;
        size = string.Create(CultureInfo.InvariantCulture, $"{picture.Image.Width} x {picture.Image.Height} pixels");
        Redraw();
    }

    private void Close()
    {
        Tab = null;
        picture = null;
        card = null;
        preview = null;
        shown?.Dispose();
        shown = null;
        note = "";
        isCancelled = false;
    }

    /// <summary>Makes the large picture again, because pixel art keeps its dots and the first place gives the color behind it.</summary>
    private void Redraw()
    {
        bool isPixelArt = card!.Style == PictureStyle.PixelArt;

        if (shown is null || shown.IsPixelArt != isPixelArt)
        {
            shown?.Dispose();
            shown = new StillPicture(graphics, Images.Trim(picture!.Image), isPixelArt, pixelsPerTile: null);
        }

        preview = new PictureCard
        {
            Name = card.Title,
            About = card.About,
            Kind = card.Kind,
            Style = card.Style,
            View = card.View,
            Themes = card.Themes.Count > 0 ? card.Themes : [PictureTheme.Village],
            Size = new PictureSize { Width = picture!.Image.Width, Height = picture.Image.Height },
            Game = OwnPicture.Source,
        };
    }

    private void Change(OwnPictureCard changed)
    {
        card = changed;
        note = "";
        Redraw();
    }

    private void ShowFile(ToolScreen screen)
    {
        screen.Heading("A picture of your own");
        screen.Note($"{picture!.FileName}, {size}.");
        screen.Text("Look at what is filled in on the right, and change what is wrong. Then press Add to the library.");
        screen.Note("Your file is only read, and stays where it is. The library gets a copy of it.");
        screen.Note("It is one finished picture, so its colors cannot be changed here.");
        screen.Note("To take another file instead, drag it onto the window.");
    }

    private void ShowCard(ToolScreen screen)
    {
        screen.Heading("What its card says");
        string title = card!.Title;
        string about = card.About;

        if (screen.TextField("Name", ref title, "Such as House by the sea", NewPicture.LongestTitle))
        {
            Change(card with { Title = title });
        }

        if (screen.TextArea("It shows", ref about, lines: 2, mostCharacters: MostAboutLetters, isNameBeside: true))
        {
            Change(card with { About = about });
        }

        screen.Hint("What can be seen in the picture.");
        screen.Note("A sentence about what can be seen. You may leave it empty.");
        int kind = (int)card.Kind;
        int style = (int)card.Style;
        int view = (int)card.View;

        if (screen.Choice("What it is", KindNames, ref kind))
        {
            Change(card with { Kind = Kinds[kind] });
        }

        if (screen.Choice("Style", StyleNames, ref style))
        {
            Change(card with { Style = Styles[style] });
        }

        screen.Hint("Pixel art has large square dots, and a cartoon has smooth lines.");

        if (screen.Choice("Seen", ViewNames, ref view))
        {
            Change(card with { View = Views[view] });
        }

        screen.Hint("From where it is seen: from above for maps.");
        screen.Heading("Fits into");
        ShowThemes(screen);
    }

    private void ShowThemes(ToolScreen screen)
    {
        for (int index = 0; index < Themes.Length; index++)
        {
            PictureTheme theme = Themes[index];
            bool isChosen = card!.Themes.Contains(theme);

            if (index % ThemesInALine != 0)
            {
                screen.SameLine();
            }

            if (screen.CheckBox(theme.ToString(), ref isChosen))
            {
                // The one that somebody chose first says most, so it gives the color behind the picture.
                IReadOnlyList<PictureTheme> themes = isChosen ? [.. card.Themes, theme] : [.. card.Themes.Where(other => other != theme)];
                Change(card with { Themes = themes });
            }
        }
    }

    private void ShowMiddle(ToolScreen screen)
    {
        float width = screen.GetFreeWidth();

        if (width > 0f)
        {
            float most = MathF.Max(file.LeastAreaWidth, screen.GetFreeHeight() - file.SavingHeight);
            float height = MathF.Min(most, width * file.ChosenPictureShape);
            OwnControl place = screen.AddOwnControl("large picture", height / file.ChosenPictureShape, height);
            painter.PaintLarge(screen, preview!, shown, person: null, place.Area);
        }

        bool isAdded = screen.Button("Add to the library");
        screen.Hint("Puts it into the library, marked as new.");
        screen.SameLine();
        bool isCancelPressed = screen.Button("Cancel");
        screen.Hint("Forgets it. Your file stays as it is.");

        if (note.Length > 0)
        {
            screen.Note(note);
        }

        if (isCancelPressed)
        {
            isCancelled = true;
        }
        else if (isAdded)
        {
            Save();
        }
    }

    private void Save()
    {
        string folder = shelf.Data.Folder!;

        if (OwnPicture.FindMistake(card!, shelf.Pictures, folder) is string mistake)
        {
            note = mistake;
            return;
        }

        if (!canWrite)
        {
            string place = Path.Combine(folder, LibraryPictures.Folder, OwnPicture.FindName(card!.Title.Trim(), card.Style));
            note = $"Nothing is saved while the editor is only tested. It would go to {CopyTarget.Describe(place, engineFolder)}.";
            return;
        }

        (OwnPictureCard wanted, IncomingPicture source) = (card!, picture!);
        note = "Adding it.";
        saving = new BackgroundWork<AddedPicture>(() =>
        {
            string name = OwnPicture.Save(folder, wanted, source);
            return new AddedPicture(name, ReadLibrary.Open(folder));
        });
    }

    /// <summary>What was read beside the program.</summary>
    private sealed record ReadFile(EditorPage Tab, IncomingPicture Picture, OwnPictureCard Guessed);
}
