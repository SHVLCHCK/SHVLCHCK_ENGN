// 261228_code
// 261228_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>One effect, large and playing, with its versions on the left and its controls on the right.</summary>
internal sealed class EffectPage
{
    private const int MostNameCharacters = 60;
    private const float VersionLineHeight = 26f;
    private const float BackdropChoiceWidth = 190f;
    private const float StyleChoiceWidth = 120f;
    private const float RedrawChoiceWidth = 135f;

    /// <summary>A window that is being resized would need a new picture in every step.</summary>
    private const int StepsUntilNewPicture = 10;

    private static readonly string[] StyleNames = [.. Enum.GetValues<ArtStyleName>().Select(EffectNames.Describe)];

    private readonly EffectLibrary library;
    private readonly EditorFile file;
    private readonly GraphicsDevice graphics;
    private readonly SoundMixer mixer;
    private readonly EffectControls controls = new();
    private readonly LampGrip lampGrip = new();
    private readonly string[] redrawNames;
    private readonly Dictionary<string, EffectDocument> documents = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Sound> sounds = new(StringComparer.Ordinal);
    private readonly Action<Frame> drawStage;
    private ShelfEffect? effect;
    private EffectDocument? document;
    private ShelfEffect[] versions = [];
    private string[] versionNames = [];
    private BackdropKind[] backdrops = [];
    private string[] backdropNames = [];
    private int backdrop;
    private int style;
    private int redraw;
    private bool isPaused;
    private bool isSlow;
    private bool isNaming;
    private string newName = "";
    private string savingNote = "";
    private string historyNote = "";
    private string costNote = "";
    private (string? Undo, bool IsUnsaved, bool ShowsSaved) shownHistory;
    private (int Things, int Painted, int Chance) shownCost;
    private string shownText = "";
    private int unsavedCount;
    private DrawnPicture? view;
    private SpriteSheet? viewSheet;
    private (int Width, int Height) wantedSize;
    private int stepsWithSameSize;

    public EffectPage(EffectLibrary library, EditorFile file, EffectStage stage, GameDevices devices)
    {
        this.library = library;
        this.file = file;
        Stage = stage;
        graphics = devices.Graphics;
        mixer = devices.Mixer;
        Copies = new GameCopies(library);
        drawStage = stage.Draw;
        redrawNames =
        [
            "As the style",
            .. file.PicturesPerSecond.Select(pictures => string.Create(CultureInfo.InvariantCulture, $"{pictures} a second")),
            "Smooth",
        ];
    }

    public EffectStage Stage { get; }

    /// <summary>Where the effect is seen, in pixels.</summary>
    public ScreenArea ViewArea { get; private set; }

    public GameCopies Copies { get; }

    public EffectDocument? Document => document;

    public ArtStyleName Style => (ArtStyleName)style;

    /// <summary>How the effect is drawn: its style, with another number of pictures when somebody chose one. No file has that number.</summary>
    public ArtStyle Look => redraw switch
    {
        0 => ArtStyle.Get(Style),
        _ when redraw == redrawNames.Length - 1 => ArtStyle.Get(Style) with { PicturesPerSecond = null },
        _ => ArtStyle.Get(Style) with { PicturesPerSecond = file.PicturesPerSecond[redraw - 1] },
    };

    /// <summary>Whether something would be lost when the program closes.</summary>
    public bool HasUnsavedChanges => unsavedCount > 0;

    /// <summary>Lists the effects with changes that are not saved.</summary>
    public IEnumerable<string> UnsavedNames => documents.Values
        .Where(opened => opened.History.HasUnsavedChanges)
        .Select(opened => EffectDocument.Read(opened.History.Current).Name);

    /// <summary>Opens an effect. Changes to others are kept until the program closes.</summary>
    public void Open(ShelfEffect opened)
    {
        effect = opened;

        if (!documents.TryGetValue(opened.Name, out document))
        {
            document = new EffectDocument(opened);
            documents.Add(opened.Name, document);
        }

        document.ShowsSaved = false;
        style = (int)opened.File.Style;
        backdrops = [.. EffectStage.FindBackdrops(opened.File)];
        backdropNames = [.. backdrops.Select(Describe)];
        backdrop = 0;
        isPaused = false;
        isNaming = false;
        savingNote = "";
        Stage.PutBack();
        FindVersions();
        ShowOnStage(isNew: true);
    }

    /// <summary>Takes over all files after they were read again.</summary>
    public void TakeOverFiles()
    {
        sounds.Clear();

        foreach (EffectDocument opened in documents.Values)
        {
            if (library.Find(opened.Name) is ShelfEffect found)
            {
                opened.TakeOver(found);
            }
        }

        if (effect is not null && library.Find(effect.Name) is ShelfEffect current)
        {
            effect = current;
            FindVersions();
        }

        Copies.Refresh();
    }

    public void Show(ToolScreen screen, GameWindow window, InputState input)
    {
        Copies.ReadAnswers(input);

        if (effect is null || document is null)
        {
            screen.BeginArea("nothing", AreaSide.Rest);
            screen.Note("Open an effect in the library first.");
            screen.EndArea();
            return;
        }

        ShowVersions(screen, window);
        ShowControls(screen, input);
        ShowPlaying(screen, input);
        ShowView(screen, input);
        KeepHistory(screen);
    }

    /// <summary>Lets the effect go on.</summary>
    public void Step()
    {
        if (document is null)
        {
            return;
        }

        if (!ReferenceEquals(document.ShownText, shownText))
        {
            ShowOnStage(isNew: false);
        }

        Stage.IsCalm = library.Memory.IsCalm;
        Stage.Step(isPaused ? 0f : isSlow ? file.SlowMotionSpeed : 1f);

        if (!isPaused && library.Memory.HasSound)
        {
            PlaySounds();
        }
    }

    /// <summary>Draws the effect. Call it before the controls are drawn.</summary>
    public void Draw(float blend)
    {
        if (effect is not null)
        {
            view?.Draw(drawStage, isPaused ? 1f : blend);
        }
    }

    public void ReportState(GameState state)
    {
        if (effect is null || document is null)
        {
            return;
        }

        state.Add("file", effect.Name);
        state.Add("style", Style);
        state.Add("redraw", redrawNames[redraw]);
        state.Add("backdrop", backdropNames[backdrop]);
        state.Add("isPaused", isPaused);
        state.Add("isSlow", isSlow);
        state.Add("chance", Stage.Chance);
        state.Add("things", Stage.ThingCount);
        state.Add("showsSaved", document.ShowsSaved);
        state.Add("hasUnsavedChanges", document.History.HasUnsavedChanges);
        state.Add("undo", document.History.UndoName);
        state.Add("saving", savingNote);
        state.Add("copying", Copies.LastNote);
        state.Add("cost", costNote);
    }

    private static string Describe(BackdropKind backdrop)
    {
        return backdrop switch
        {
            BackdropKind.Dark => "Plain dark",
            BackdropKind.Bright => "Plain bright",
            BackdropKind.Place => "Garden in pixel art",
            BackdropKind.Workshop => "Dark workshop",
            BackdropKind.LowSun => "Low sun",
            BackdropKind.ToyWorld => "Toy world",
            BackdropKind.CloseUp => "Close up",
            BackdropKind.Street => "Street at night",
            BackdropKind.Stage => "Small stage",
            BackdropKind.Night => "Night outside",
            _ => "3D floor",
        };
    }

    private void FindVersions()
    {
        versions =
        [
            .. library.Effects.Where(other => other.File.Theme == effect!.File.Theme && other.File.Group == effect.File.Group)
                .OrderBy(other => other.File.Name, StringComparer.CurrentCultureIgnoreCase),
        ];
        NameVersions();
    }

    private void NameVersions()
    {
        versionNames = [.. versions.Select(version => IsUnsaved(version) ? $"{version.File.Name} (changed)" : version.File.Name)];
        unsavedCount = documents.Values.Count(opened => opened.History.HasUnsavedChanges);
    }

    private bool IsUnsaved(ShelfEffect version)
    {
        return documents.TryGetValue(version.Name, out EffectDocument? opened) && opened.History.HasUnsavedChanges;
    }

    private void ShowVersions(ToolScreen screen, GameWindow window)
    {
        screen.BeginArea("versions", AreaSide.Left, file.LibraryWidth, file.LeastAreaWidth);
        screen.Heading(effect!.File.Group);
        int chosen = Array.FindIndex(versions, version => version.Name == effect.Name);

        if (screen.List("version list", versionNames, ref chosen, (versions.Length * VersionLineHeight) + screen.Style.Sizes.Spacing))
        {
            Open(versions[chosen]);
        }

        bool isFavorite = library.Memory.Favorites.Contains(effect.Name);

        if (screen.CheckBox("Favorite", ref isFavorite))
        {
            library.ToggleFavorite(effect.Name);
        }

        Copies.Show(screen, window, effect, isSaved: !document!.History.HasUnsavedChanges);
        screen.EndArea();
    }

    private void ShowControls(ToolScreen screen, InputState input)
    {
        screen.BeginArea("controls", AreaSide.Right, file.ControlsWidth, file.LeastAreaWidth, AreaOptions.NoPadding);
        screen.BeginArea("saving", AreaSide.Bottom, file.SavingHeight, 60f);
        ShowSaving(screen, input);
        screen.EndArea();
        screen.BeginArea("values", AreaSide.Rest);
        screen.Heading(effect!.File.Name);
        screen.Note(effect.File.About);
        controls.Show(screen, document!, Style);
        screen.EndArea();
        screen.EndArea();
    }

    private void ShowSaving(ToolScreen screen, InputState input)
    {
        ChangeHistory<string> history = document!.History;
        screen.BeginDisabled(!history.CanUndo || document.ShowsSaved);
        bool isUndo = screen.Button("Undo");
        screen.EndDisabled();
        screen.SameLine();
        screen.BeginDisabled(!history.CanRedo || document.ShowsSaved);
        bool isRedo = screen.Button("Redo");
        screen.EndDisabled();
        screen.SameLine();
        screen.BeginDisabled(!history.HasUnsavedChanges);
        bool showsSaved = document.ShowsSaved;
        screen.ToggleButton("See saved (F2)", ref showsSaved);
        screen.Hint("Jumps between the saved version and yours. Nothing is lost.");
        screen.EndDisabled();

        if (input.WasPressed("compare") && history.HasUnsavedChanges)
        {
            showsSaved = !document.ShowsSaved;
        }

        document.ShowsSaved = showsSaved && history.HasUnsavedChanges;

        if (!document.ShowsSaved)
        {
            UseUndoKeys(screen, history, isUndo, isRedo);
        }

        screen.Note(historyNote);
        screen.BeginDisabled(!history.HasUnsavedChanges || document.ShowsSaved);

        if (screen.Button("Save") | (screen.WasShortcutPressed('s') && history.HasUnsavedChanges && !document.ShowsSaved))
        {
            Save();
        }

        screen.EndDisabled();
        screen.SameLine();
        screen.ToggleButton("Save as a new one", ref isNaming);

        if (isNaming)
        {
            ShowNaming(screen);
        }

        screen.Note(savingNote);
    }

    private static void UseUndoKeys(ToolScreen screen, ChangeHistory<string> history, bool isUndo, bool isRedo)
    {
        if (isUndo || screen.WasShortcutPressed('z'))
        {
            history.Undo();
        }

        if (isRedo || screen.WasShortcutPressed('y') || screen.WasShortcutPressed('z', hasShift: true))
        {
            history.Redo();
        }
    }

    private void ShowNaming(ToolScreen screen)
    {
        screen.TextField("New name", ref newName, "Such as Blue torch", MostNameCharacters);
        screen.BeginDisabled(string.IsNullOrWhiteSpace(newName));

        if (screen.Button("Save the new one"))
        {
            SaveAsNew();
        }

        screen.EndDisabled();
    }

    private void Save()
    {
        try
        {
            string place = library.Save(document!.Name, document.History.Current);
            document.MarkSaved();
            savingNote = library.CanWrite ? $"Saved in {place}." : "Saved until the editor closes.";
            WasSaved = true;
        }
        catch (ShvlchckException exception)
        {
            savingNote = $"Not saved. {exception.Message}";
        }
    }

    private void SaveAsNew()
    {
        try
        {
            string name = library.SaveAsNew(effect!, document!.History.Current, newName);

            // The changes are in the new file now. The old one is as it was saved.
            document.History.Restart(document.SavedText);
            Open(library.Find(name)!);
            newName = "";
            savingNote = $"Saved as a new effect in {name}.";
            WasSaved = true;
        }
        catch (ShvlchckException exception)
        {
            savingNote = $"Not saved. {exception.Message}";
        }
    }

    /// <summary>Whether files changed, so that the library must look again. The editor sets it back.</summary>
    public bool WasSaved { get; set; }

    private void ShowPlaying(ToolScreen screen, InputState input)
    {
        screen.BeginArea("playing", AreaSide.Bottom, file.PlayingHeight, options: AreaOptions.FixedSize);
        screen.BeginDisabled(!Stage.CanPlay);

        if (screen.Button("Play (F3)") | input.WasPressed("playAgain"))
        {
            Stage.Restart();
            isPaused = false;
        }

        screen.Hint("Plays it again from the beginning, with the same number for chance.");
        screen.SameLine();

        if (screen.Button("New chance"))
        {
            Stage.RestartWithNewChance();
            isPaused = false;
        }

        screen.Hint("Plays it with another number for chance, as a game does each time.");
        screen.SameLine();
        screen.ToggleButton("Pause", ref isPaused);
        screen.SameLine();
        screen.ToggleButton("Slow motion", ref isSlow);
        screen.SameLine();
        bool isRepeated = Stage.IsRepeated;
        screen.ToggleButton("Repeat", ref isRepeated);
        Stage.IsRepeated = isRepeated;
        screen.SameLine();
        bool changesChance = Stage.ChangesChance;
        screen.CheckBox("Each time new", ref changesChance);
        screen.Hint("Each repeat takes another number for chance.");
        Stage.ChangesChance = changesChance;
        screen.EndDisabled();
        ShowLook(screen);
        screen.EndArea();
    }

    private void ShowLook(ToolScreen screen)
    {
        screen.SetNextWidth(BackdropChoiceWidth);

        if (screen.Choice("Backdrop", backdropNames, ref backdrop))
        {
            ShowOnStage(isNew: true);
        }

        screen.SameLine();
        screen.SetNextWidth(StyleChoiceWidth);

        if (screen.Choice("Style", StyleNames, ref style))
        {
            ShowOnStage(isNew: true);
        }

        screen.Hint("How a game with this art style draws the effect.");
        screen.SameLine();
        screen.SetNextWidth(RedrawChoiceWidth);

        if (screen.Choice("Redraw", redrawNames, ref redraw))
        {
            ShowOnStage(isNew: true);
        }

        screen.Hint("How often the effect is drawn anew in one second, as if somebody had painted each picture. It changes only this view. A game says the same in an art style of its own.");
        screen.SameLine();
        EditorMemory memory = library.Memory;
        bool isCalm = memory.IsCalm;
        bool hasSound = memory.HasSound;

        if (screen.CheckBox("Calm", ref isCalm))
        {
            library.Remember(memory with { IsCalm = isCalm });
        }

        screen.Hint("Shows effects as players see them who turned on calm effects: less shaking and flashing, and no flicker.");
        screen.SameLine();

        if (screen.CheckBox("Sound", ref hasSound))
        {
            library.Remember(library.Memory with { HasSound = hasSound });
        }
    }

    private void ShowView(ToolScreen screen, InputState input)
    {
        ScreenArea area = screen.BeginArea("view", AreaSide.Rest, options: AreaOptions.SeeThrough | AreaOptions.NoPadding);
        ViewArea = area;
        KeepView((int)area.Width, (int)area.Height);

        if (viewSheet is not null && !area.IsEmpty)
        {
            screen.PaintSprite(new Sprite(viewSheet) { Position = new Vector3(area.Center, 0f), Size = new Vector2(area.Width, area.Height) });
        }

        lampGrip.Show(screen, input, Stage, area);

        if (Stage.CanPlay)
        {
            NoteCost();
            float distance = screen.Style.Sizes.Spacing * screen.Scale;
            Vector2 size = screen.MeasureText(costNote);
            Vector2 place = new(area.Left + distance, area.Bottom - size.Y - distance);
            Color shade = screen.Style.Colors.Shade;
            screen.PaintBox(new ScreenArea(place.X - (distance / 2f), place.Y - (distance / 4f), size.X + distance, size.Y + (distance / 2f)), shade, hasRoundCorners: true);
            screen.PaintText(costNote, place);
        }

        screen.EndArea();
    }

    /// <summary>Keeps the picture as large as its area, once that stopped changing.</summary>
    private void KeepView(int width, int height)
    {
        (int Width, int Height) size = (Math.Clamp(width, 1, Image.MaximumSize), Math.Clamp(height, 1, Image.MaximumSize));
        stepsWithSameSize = size == wantedSize ? stepsWithSameSize + 1 : 0;
        wantedSize = size;
        bool isRight = view is not null && (view.Texture.Width, view.Texture.Height) == size;

        if (isRight || (view is not null && stepsWithSameSize < StepsUntilNewPicture))
        {
            return;
        }

        view?.Dispose();
        view = new DrawnPicture(graphics, size.Width, size.Height);
        viewSheet = new SpriteSheet(view.Texture, pixelsPerUnit: 1f);
    }

    /// <summary>The graphics library cannot tell how long the card needs. What it has to paint is the next best thing.</summary>
    private void NoteCost()
    {
        (int Things, int Painted, int Chance) cost =
            (Stage.MostThingsSoFar, (int)MathF.Round(Stage.MostPaintedSoFar * 100f), Stage.Chance);

        if (cost != shownCost || costNote.Length == 0)
        {
            shownCost = cost;
            costNote = string.Create(
                CultureInfo.InvariantCulture,
                $"At most {cost.Things} particles at once, which paint {cost.Painted} % of the view. Chance {cost.Chance}");
        }
    }

    private void ShowOnStage(bool isNew)
    {
        shownText = document!.ShownText;
        EffectFile adjusted = EffectDocument.Adjust(shownText, Style);
        ArtStyle look = Look;

        if (isNew)
        {
            Stage.Show(adjusted, look, backdrops[backdrop]);
        }
        else
        {
            Stage.ShowChange(adjusted, look, backdrops[backdrop]);
        }
    }

    private void PlaySounds()
    {
        foreach (ref readonly EffectWish wish in Stage.Wishes)
        {
            if (wish is { Kind: EffectWishKind.Sound, File: string name })
            {
                if (!sounds.TryGetValue(name, out Sound? sound))
                {
                    sound = library.LoadSound(name);
                    sounds.Add(name, sound);
                }

                mixer.PlayEffect(sound, wish.Volume, pan: 0f, wish.Pitch);
            }
        }
    }

    /// <summary>Everything that belongs to one drag or one word counts as one change.</summary>
    private void KeepHistory(ToolScreen screen)
    {
        if (!screen.IsChanging)
        {
            document!.History.Settle();
        }

        (string? Undo, bool IsUnsaved, bool ShowsSaved) state =
            (document!.History.UndoName, document.History.HasUnsavedChanges, document.ShowsSaved);

        // The texts are made only when they are new ones.
        if (state == shownHistory && historyNote.Length > 0)
        {
            return;
        }

        shownHistory = state;
        historyNote = state switch
        {
            { ShowsSaved: true } => "You see the saved version. F2 brings back yours.",
            { IsUnsaved: false } => "Everything is saved.",
            { Undo: string undo } => $"Last change: {undo}. Not saved yet.",
            _ => "Not saved yet.",
        };
        NameVersions();
    }
}
