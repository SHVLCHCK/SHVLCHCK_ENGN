// 270101_code
// 261229_documentation
using System.Globalization;
using System.Numerics;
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
    private const float BackdropChoiceWidth = 170f;
    private const float StyleChoiceWidth = 120f;
    private const float RedrawChoiceWidth = 120f;
    private const float PathChoiceWidth = 135f;

    /// <summary>A window that is being resized would need a new picture in every step.</summary>
    private const int StepsUntilNewPicture = 10;

    private static readonly string[] PathNames = ["Stands still", "There and back", "In an arc", "Around"];
    private static readonly string[] StyleNames = [.. Enum.GetValues<ArtStyleName>().Select(EffectNames.Describe)];

    private readonly EffectLibrary library;
    private readonly string[] materialNames;
    private readonly EditorFile file;
    private readonly GraphicsDevice graphics;
    private readonly HeardSounds sounds;
    private readonly GamepadVibration vibration;
    private readonly EffectControls controls;
    private readonly Variations variations;
    private readonly PlaceGrip placeGrip = new();
    private readonly ViewGrip viewGrip = new();
    private readonly Timeline timeline = new();
    private readonly string[] redrawNames;
    private readonly Dictionary<string, EffectDocument> documents = new(StringComparer.Ordinal);
    private ShelfEffect? effect;
    private EffectDocument? document;
    private ShelfEffect[] versions = [];
    private string[] versionNames = [];
    private BackdropKind[] backdrops = [];
    private string[] backdropNames = [];
    private string[] beforeNames = [];
    private int backdrop;
    private int style;
    private int redraw;
    private bool isPaused;
    private bool isSlow;
    private bool isNaming;
    private string newName = "";
    private string savingNote = "";
    private string historyNote = "";
    private string mistakeNote = "";
    private string checkedText = "";
    private string? shownAlone;
    private string costNote = "";
    private (string? Undo, bool IsUnsaved, bool ShowsSaved) shownHistory;
    private (int Things, int Painted, int Chance) shownCost;
    private string shownText = "";
    private int unsavedCount;
    private string notedText = "";
    private DrawnPicture? view;
    private SpriteSheet? viewSheet;
    private (int Width, int Height) wantedSize;
    private int stepsWithSameSize;

    private readonly TrainingGround training;
    private readonly NoiseChoice noises;

    public EffectPage(EffectLibrary library, EditorFile file, Backdrops backdrops, GameDevices devices)
    {
        this.library = library;
        this.file = file;
        graphics = devices.Graphics;
        sounds = new HeardSounds(devices.Mixer, library);
        vibration = devices.Vibration;
        training = backdrops.Training;
        noises = new NoiseChoice(library, backdrops.File.Rooms);
        Stage = new EffectStage(backdrops, graphics);
        variations = new Variations(library, backdrops, graphics);
        controls = new EffectControls(library, variations, graphics);
        Copies = new GameCopies(library);
        materialNames = [.. backdrops.Training.Entry.Materials.Select(material => material.Name)];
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

    public EffectControls Controls => controls;

    public Timeline Timeline => timeline;

    public Variations Variations => variations;

    /// <summary>What is heard on this page.</summary>
    public HeardSounds Sounds => sounds;

    /// <summary>The page of the manual about what is open here. The first one explains the whole page, with links to all others.</summary>
    public string ManualPage => controls.Way switch
    {
        EditingWay.Parts => "Parts.md",
        EditingWay.Variations => "Variations.md",
        _ => "Effect-Page.md",
    };

    /// <summary>Whether somebody is in the middle of a change that is one step for undo.</summary>
    private bool IsDragging => controls.IsDragging || timeline.IsDragging;

    private bool ShowsVariations => controls.Way == EditingWay.Variations && variations.Texts.Count > 0;

    private float Speed => isPaused ? 0f : isSlow ? file.SlowMotionSpeed : 1f;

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

    /// <summary>The effects with changes that are not saved, to find the way back to them.</summary>
    public IReadOnlyList<ShelfEffect> Unsaved { get; private set; } = [];

    /// <summary>Whether a text changed since the last step. The editor sets it back.</summary>
    public bool WasChanged { get; set; }

    /// <summary>Lists the effects with changes that are not saved.</summary>
    public IEnumerable<string> UnsavedNames => documents.Values
        .Where(opened => opened.History.HasUnsavedChanges)
        .Select(opened => EffectDocument.Read(opened.History.Current).Name);

    /// <summary>Opens an effect that no file has yet.</summary>
    public void OpenNew(NewEffect made)
    {
        documents[made.Effect.Name] = new EffectDocument(made.Effect, isNew: true);
        Open(made.Effect);

        if (made.Text != document!.History.Current)
        {
            document.History.Change("Begin with a part", made.Text);
            document.History.Settle();
        }

        controls.GoTo(EditingWay.Parts);
        ShowOnStage(isNew: true);
        NameVersions();
    }

    /// <summary>Whether an effect is open that has a file name but no file yet.</summary>
    public bool IsBegun(string name)
    {
        return documents.TryGetValue(name, out EffectDocument? opened) && opened.IsNew;
    }

    /// <summary>Gives the texts of everything that is not saved.</summary>
    public IReadOnlyList<UnsavedEffect> CopyUnsaved()
    {
        return
        [
            .. documents.Values.Where(opened => opened.History.HasUnsavedChanges || opened.IsNew)
                .Select(opened => new UnsavedEffect { Name = opened.Name, Text = opened.History.Current }),
        ];
    }

    /// <summary>Opens effects with the changes that a copy has. Undoing leads to what is in the file.</summary>
    public void BringBack(IReadOnlyList<UnsavedEffect> copies)
    {
        foreach (UnsavedEffect copy in copies)
        {
            try
            {
                EffectFile read = EffectDocument.Read(copy.Text);
                ShelfEffect? saved = library.Find(copy.Name);
                ShelfEffect found = saved ?? NewEffectForm.CreateEmpty(copy.Name, read);
                documents[copy.Name] = new EffectDocument(found, isNew: saved is null);
                documents[copy.Name].History.Change("What was not saved", copy.Text);
                documents[copy.Name].History.Settle();
                Open(found);
            }
            catch (ShvlchckException exception)
            {
                Console.Error.WriteLine($"Warning: {exception.Message}");
            }
        }

        NameVersions();
    }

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
        backdrops = [];
        FindBackdrops(EffectDocument.Read(document.History.Current));
        isPaused = false;

        // The same step again and again says nothing about how different the steps of a game are.
        Stage.ChangesChance = opened.File.IsOnlyHeard;
        isNaming = false;
        savingNote = "";
        noises.Begin(opened.File);
        Stage.PutBack();
        FindVersions();
        ShowOnStage(isNew: true);
    }

    /// <summary>Takes over all files after they were read again.</summary>
    public void TakeOverFiles()
    {
        sounds.Forget();
        noises.Forget();
        training.ForgetEffects();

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

        if (controls.ShowsParts)
        {
            screen.BeginArea("parts", AreaSide.Left, file.LibraryWidth, file.LeastAreaWidth);
            controls.ShowPartsList(screen, document);
            screen.EndArea();
        }
        else
        {
            ShowVersions(screen, window);
        }

        ShowControls(screen, input);
        ShowPlaying(screen, input);

        if (controls.ShowsParts)
        {
            ShowTimeline(screen, input);
        }

        ShowView(screen, input);
        KeepHistory(screen);
        FindMistake(screen);
    }

    /// <summary>Lets the effect go on.</summary>
    public void Step()
    {
        if (document is null)
        {
            return;
        }

        if (ShowsVariations)
        {
            variations.Step(Speed, library.Memory.IsCalm, Stage.IsRepeated);
            PlaySounds(variations.Hovered);
            return;
        }

        if (!ReferenceEquals(document.ShownText, shownText) || document.ShownAlone != shownAlone)
        {
            ShowOnStage(isNew: false);
        }

        Stage.IsCalm = library.Memory.IsCalm;
        Stage.Vibration = library.Memory.Vibrates ? vibration : null;

        if (isPaused)
        {
            vibration.Stop();
        }

        Stage.Step(Speed);
        PlaySounds(Stage);
    }

    /// <summary>Draws the effect. Call it before the controls are drawn.</summary>
    public void Draw(float blend)
    {
        if (effect is null)
        {
            return;
        }

        controls.Draw();

        if (ShowsVariations)
        {
            variations.Draw(isPaused ? 1f : blend);
        }
        else if (view is not null)
        {
            Stage.DrawInto(view, isPaused ? 1f : blend);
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
        state.Add("moves", Stage.Path);
        state.Add("changeShare", Stage.ChangeShare);
        state.Add("seconds", Stage.OwnSeconds ?? -1f);
        state.Add("things", Stage.ThingCount);
        state.Add("rings", Stage.HasRings);
        state.Add("balls", Stage.FloatingThings?.BallCount ?? 0);
        state.Add("way", controls.Way);
        state.Add("part", document.ChosenPart);
        state.Add("showsSaved", document.ShowsSaved);
        state.Add("hasUnsavedChanges", document.History.HasUnsavedChanges);
        state.Add("undo", document.History.UndoName);
        state.Add("saving", savingNote);
        state.Add("mistake", mistakeNote);
        state.Add("copying", Copies.LastNote);
        state.Add("cost", costNote);
        state.Add("isHeard", sounds.Ongoing is not null);

        if (Stage.Rooms is RoomsScene rooms)
        {
            state.Add("noise", noises.ChosenName);
            state.Add("noiseAt", rooms.NoisePlace);
            state.Add("listenerAt", rooms.ListenerPlace);
        }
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
            BackdropKind.Yard => "Training yard",
            BackdropKind.Ruins => "Ring of stones",
            BackdropKind.Bricks => "Row of bricks",
            BackdropKind.Shop => "Small shop",
            BackdropKind.ShopRoom => "Shop with depth",
            BackdropKind.Lake => "Lake",
            BackdropKind.Pool => "Swimming pool",
            BackdropKind.Puddles => "Yard with puddles",
            BackdropKind.Sea => "Open sea",
            BackdropKind.River => "River",
            BackdropKind.Workbench => "Workbench in the sun",
            BackdropKind.WorkbenchLamp => "Workbench under a lamp",
            BackdropKind.WorkbenchNight => "Workbench at night",
            BackdropKind.Ground => "Open ground",
            BackdropKind.Clearing => "Clearing in a wood",
            BackdropKind.DustyRoom => "Old room",
            BackdropKind.Meadow => "Meadow",
            BackdropKind.DryPlain => "Dry plain",
            BackdropKind.SnowField => "Snowy field",
            BackdropKind.Pond => "Pond in pixel art",
            BackdropKind.Tones => "Picture of the tones",
            BackdropKind.Rooms => "Rooms and a yard",
            _ => "3D floor",
        };
    }

    private void FindVersions()
    {
        versions =
        [
            .. library.Effects.Where(other => other.File.Theme == effect!.File.Theme && other.File.Group == effect.File.Group)
                .Concat(documents.Values.Where(opened => opened.IsNew).Select(opened => opened.Effect)
                    .Where(other => other.File.Theme == effect!.File.Theme && other.File.Group == effect.File.Group))
                .OrderBy(other => other.File.Name, StringComparer.CurrentCultureIgnoreCase),
        ];
        NameVersions();
    }

    private void NameVersions()
    {
        versionNames = [.. versions.Select(version => IsUnsaved(version) ? $"{version.File.Name} (changed)" : version.File.Name)];
        unsavedCount = documents.Values.Count(opened => opened.History.HasUnsavedChanges);
        Unsaved = [.. documents.Values.Where(opened => opened.IsNew || opened.History.HasUnsavedChanges).Select(opened => opened.Effect)];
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

        Copies.Show(screen, window, effect, isSaved: !document!.History.HasUnsavedChanges && !document.IsNew);
        screen.EndArea();
    }

    private void ShowControls(ToolScreen screen, InputState input)
    {
        screen.BeginArea("controls", AreaSide.Right, file.ControlsWidth, file.LeastAreaWidth, AreaOptions.NoPadding);
        screen.BeginArea("saving", AreaSide.Bottom, file.SavingHeight, 60f);
        ShowSaving(screen, input);
        screen.EndArea();
        screen.BeginArea("values", AreaSide.Rest);
        controls.Show(screen, input, document!, Style);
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
        screen.BeginDisabled(!history.HasUnsavedChanges || document.IsNew);
        bool showsSaved = document.ShowsSaved;
        screen.ToggleButton("See saved (F2)", ref showsSaved);
        screen.Hint("Jumps between the saved version and yours. Nothing is lost.");
        screen.EndDisabled();

        if (input.WasPressed("compare") && history.HasUnsavedChanges && !document.IsNew)
        {
            showsSaved = !document.ShowsSaved;
        }

        document.ShowsSaved = showsSaved && history.HasUnsavedChanges;

        if (!document.ShowsSaved)
        {
            UseUndoKeys(screen, history, isUndo, isRedo);
        }

        screen.Note(mistakeNote.Length > 0 ? mistakeNote : historyNote);

        // A copy that nobody changed yet is worth a file too.
        bool canSave = (history.HasUnsavedChanges || document.IsNew) && !document.ShowsSaved;
        screen.BeginDisabled(!canSave);

        if (screen.Button("Save") | (screen.WasShortcutPressed('s') && canSave))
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
            bool isNew = document!.IsNew;

            // Somebody else could have written a file with this name since the effect was begun.
            string place = isNew && library.Find(document.Name) is not null
                ? throw new ShvlchckException(EffectLibrary.NameNotAllowed, "Another effect has this name now. Save it as a new one.")
                : library.Save(document.Name, document.History.Current, isNew);

            if (isNew)
            {
                library.RememberOwn(document.Name);
            }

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

            if (document.IsNew)
            {
                documents.Remove(document.Name);
            }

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

    private void ShowTimeline(ToolScreen screen, InputState input)
    {
        ScreenArea area = screen.BeginArea("timeline", AreaSide.Bottom, file.TimelineHeight, file.LeastTimelineHeight, AreaOptions.NoPadding);

        // Whoever looks for a moment wants to see it stand still.
        isPaused = timeline.Show(screen, input, document!, Style, Stage, area, controls.FindChosenPart(document!)) ?? isPaused;
        screen.EndArea();
    }

    private void ShowPlaying(ToolScreen screen, InputState input)
    {
        screen.BeginArea("playing", AreaSide.Bottom, file.PlayingHeight, options: AreaOptions.FixedSize);
        screen.BeginDisabled(!Stage.CanPlay);

        if (screen.Button("Play (F3)") | input.WasPressed("playAgain"))
        {
            Stage.Restart();
            variations.Restart();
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
        ShowSwitches(screen);
        screen.EndDisabled();
        ShowLook(screen);
        screen.EndArea();
    }

    // They have a line of their own, so that all of them fit into the window as it opens first.
    private void ShowSwitches(ToolScreen screen)
    {
        if (Stage.IsChange)
        {
            ShowHalfway(screen);
        }
        else
        {
            ShowPlayingSwitches(screen);
        }

        screen.SameLine();
        ShowCalmAndSound(screen);
    }

    private void ShowPlayingSwitches(ToolScreen screen)
    {
        bool changesChance = Stage.ChangesChance;
        screen.CheckBox("Each time new", ref changesChance);
        screen.Hint("Each repeat takes another number for chance.");
        Stage.ChangesChance = changesChance;
        screen.SameLine();
        bool hasFeel = Stage.HasFeel;
        screen.CheckBox("Freeze, shake", ref hasFeel);
        screen.Hint("Without it, the view does not do what the effect asks a game for: it neither stands still nor shakes, zooms, flashes or vibrates. It changes only this view.");
        Stage.HasFeel = hasFeel;
    }

    /// <summary>Lets somebody stop a change anywhere between the two pictures.</summary>
    private void ShowHalfway(ToolScreen screen)
    {
        const float HalfwayWidth = 320f;
        float share = Stage.ChangeShare;
        screen.SetNextWidth(HalfwayWidth);

        if (screen.Slider("How far", ref share, 0f, 1f))
        {
            Stage.ChangeShare = share;
            isPaused = true;
        }

        screen.Hint("How far the change has come. Drag it to stop the change anywhere, and take off \"Pause\" to let it go on.");
    }

    private void ShowCalmAndSound(ToolScreen screen)
    {
        EditorMemory memory = library.Memory;
        bool isCalm = memory.IsCalm;
        bool hasSound = memory.HasSound;
        bool hasVibration = memory.Vibrates;

        if (screen.CheckBox("Calm", ref isCalm))
        {
            library.Remember(memory with { IsCalm = isCalm });
        }

        screen.Hint("Shows effects as players see them who turned on calm effects: less shaking and flashing, no flicker, no zoom, and nothing in black and white.");
        screen.SameLine();

        if (screen.CheckBox("Sound", ref hasSound))
        {
            library.Remember(library.Memory with { HasSound = hasSound });
        }

        screen.SameLine();

        if (screen.CheckBox("Vibration", ref hasVibration))
        {
            library.Remember(library.Memory with { HasVibration = hasVibration });
        }

        screen.Hint("Lets a gamepad vibrate, when one is connected.");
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

        if (Stage.Rooms is RoomsScene rooms)
        {
            screen.SetNextWidth(PathChoiceWidth);
            noises.Show(screen, rooms);
        }
        else if (Stage.IsTraining)
        {
            ShowMaterial(screen);
        }
        else if (Stage.IsChange)
        {
            ShowChangesFrom(screen);
        }
        else
        {
            ShowPath(screen);
        }
    }

    private void ShowChangesFrom(ToolScreen screen)
    {
        BackdropKind? before = Stage.ChangesFrom;
        int chosen = before is BackdropKind kind ? Array.IndexOf(backdrops, kind) + 1 : 0;
        screen.SetNextWidth(PathChoiceWidth);

        if (screen.Choice("From", beforeNames, ref chosen) && chosen != backdrop + 1)
        {
            Stage.ChangesFrom = chosen == 0 ? null : backdrops[chosen - 1];
            Stage.Restart();
        }

        screen.Hint("What is seen before the change: a menu or another backdrop. The change goes from there to the backdrop, and then back. It changes only this view.");
    }

    private void ShowMaterial(ToolScreen screen)
    {
        int material = Stage.PostMaterial;
        screen.BeginDisabled(!Stage.CanChooseMaterial);
        screen.SetNextWidth(PathChoiceWidth);

        if (screen.Choice("Post of", materialNames, ref material))
        {
            Stage.PostMaterial = material;
        }

        screen.Hint("What the post is made of, which decides what flies off it. An effect that was made for one material always shows that one. It changes only this view.");
        screen.EndDisabled();
    }

    private void ShowPath(ToolScreen screen)
    {
        int path = (int)Stage.Path;
        screen.BeginDisabled(!Stage.CanMoveEffect);
        screen.SetNextWidth(PathChoiceWidth);

        if (screen.Choice("Moves", PathNames, ref path))
        {
            Stage.Path = (EffectPathKind)path;
        }

        screen.Hint("Moves the effect as a game does with something that flies. Drag the second point in the view to say how far. It changes only this view.");
        screen.EndDisabled();
    }

    private void ShowView(ToolScreen screen, InputState input)
    {
        if (ShowsVariations)
        {
            ShowVariations(screen);
            return;
        }

        ScreenArea area = screen.BeginArea("view", AreaSide.Rest, options: AreaOptions.SeeThrough | AreaOptions.NoPadding);
        ViewArea = area;
        KeepView((int)area.Width, (int)area.Height);

        if (viewSheet is not null && !area.IsEmpty)
        {
            screen.PaintSprite(new Sprite(viewSheet) { Position = new Vector3(area.Center, 0f), Size = new Vector2(area.Width, area.Height) });
        }

        placeGrip.Show(screen, input, Stage, area);
        HitWithClick(screen, input, area);
        viewGrip.Show(screen, input, Stage, area);

        if (Stage.HasParts)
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

    /// <summary>Lets somebody click on a shield to hit it. The Enter key hits its middle.</summary>
    private void HitWithClick(ToolScreen screen, InputState input, ScreenArea area)
    {
        if (!Stage.CanBeHit || area.IsEmpty)
        {
            return;
        }

        OwnControl control = screen.AddOwnControl("shield", 0f, 0f);
        screen.Hint("Click on the shield to hit it there.");

        if (!control.WasClicked)
        {
            return;
        }

        if (control.IsHovered && input.MousePosition is Vector2 mouse)
        {
            Stage.HitAt(mouse - new Vector2(area.Left, area.Top), new ScreenSize((int)area.Width, (int)area.Height));
        }
        else
        {
            Stage.HitMiddle();
        }
    }

    private void ShowVariations(ToolScreen screen)
    {
        screen.BeginArea("variations", AreaSide.Rest);

        if (variations.ShowGrid(screen, Stage, Look, document!.History.Current) is string chosen)
        {
            document.History.Settle();
            document.History.Change("A variation", chosen);
        }

        screen.EndArea();
    }

    /// <summary>Keeps the picture as large as its area, once that stopped changing.</summary>
    private void KeepView(int width, int height)
    {
        (int Width, int Height) size = (Math.Clamp(width, 1, Image.LargestSize), Math.Clamp(height, 1, Image.LargestSize));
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

    /// <summary>
    /// Finds the backdrops on which the effect can be seen. A new part can change them: nobody sees a plain wall bend. The one that is
    /// chosen stays as long as it fits.
    /// </summary>
    /// <returns>Whether another one is chosen now.</returns>
    private bool FindBackdrops(EffectFile shown)
    {
        IReadOnlyList<BackdropKind> found = EffectStage.FindBackdrops(shown);

        if (backdrops.SequenceEqual(found))
        {
            return false;
        }

        BackdropKind? before = backdrops.Length > 0 ? backdrops[backdrop] : null;
        backdrops = [.. found];
        backdropNames = [.. backdrops.Select(Describe)];
        beforeNames = ["A menu", .. backdropNames];
        int same = before is BackdropKind kind ? Array.IndexOf(backdrops, kind) : -1;
        backdrop = Math.Max(0, same);
        return same < 0;
    }

    private void ShowOnStage(bool isNew)
    {
        shownText = document!.ShownText;
        shownAlone = document.ShownAlone;
        EffectFile adjusted = EffectDocument.Adjust(shownText, Style);
        isNew |= FindBackdrops(adjusted);
        adjusted = shownAlone is null ? adjusted : EffectDocument.ShowOnly(adjusted, shownAlone);
        ArtStyle look = Look;

        if (isNew)
        {
            Stage.Show(adjusted, look, backdrops[backdrop]);
            noises.GiveTo(Stage.Rooms);
        }
        else
        {
            Stage.ShowChange(adjusted, look, backdrops[backdrop]);
        }
    }

    /// <summary>Lets everything be silent, because somebody looks at something else.</summary>
    public void Silence()
    {
        sounds.Silence();
    }

    private void PlaySounds(EffectStage? heard)
    {
        sounds.Step(isPaused || !library.Memory.HasSound ? null : heard);
    }

    /// <summary>Says at once what would keep the effect from being saved, and not only when somebody wants to save it.</summary>
    private void FindMistake(ToolScreen screen)
    {
        string text = document!.History.Current;

        if (screen.IsChanging || IsDragging || ReferenceEquals(text, checkedText))
        {
            return;
        }

        checkedText = text;
        mistakeNote = library.FindMistake(document.Name, text) is string mistake ? $"It cannot be saved like this. {mistake}" : "";
    }

    /// <summary>Everything that belongs to one drag or one word counts as one change.</summary>
    private void KeepHistory(ToolScreen screen)
    {
        if (!screen.IsChanging && !IsDragging)
        {
            document!.History.Settle();
        }

        if (!ReferenceEquals(document!.History.Current, notedText))
        {
            notedText = document.History.Current;
            WasChanged = true;
        }

        (string? Undo, bool IsUnsaved, bool ShowsSaved) state =
            (document.History.UndoName, document.History.HasUnsavedChanges, document.ShowsSaved);

        // The texts are made only when they are new ones.
        if (state == shownHistory && historyNote.Length > 0)
        {
            return;
        }

        shownHistory = state;
        historyNote = state switch
        {
            { ShowsSaved: true } => "You see the saved version. F2 brings back yours.",
            { IsUnsaved: false } => document.IsNew ? "It has no file yet." : "Everything is saved.",
            { Undo: string undo } => $"Last change: {undo}. Not saved yet.",
            _ => "Not saved yet.",
        };
        NameVersions();
    }
}
