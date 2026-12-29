// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The three ways to change an effect. All of them change the same text, so nothing is lost between them.</summary>
internal enum EditingWay
{
    Simple,
    Parts,
    Variations,
}

/// <summary>The controls of one effect: a few simple ones, the numbers of its parts, and variations that the program makes.</summary>
internal sealed class EffectControls(EffectLibrary library, Variations variations, GraphicsDevice graphics)
{
    private const float LeastMultiplier = 0.1f;
    private const float UsualMostMultiplier = 3f;

    private static readonly string[] PageNames = ["Simple", "Parts", "Variations"];
    private static readonly string[] PageNamesWithoutParts = ["Simple", "Every number", "Variations"];

    private readonly NumberEditor numberEditor = new();
    private readonly PartsList partsList = new(library);
    private readonly ControlSetup setup = new();
    private readonly PatternPictures patterns = new(graphics);
    private PartDetails? details;
    private bool isSettingUp;

    private int page;
    private string shownText = "";
    private ArtStyleName shownStyle;
    private EffectFile? file;
    private ColorRow[] colors = [];
    private NumberRow[] numbers = [];
    private IReadOnlyList<string> soundFiles = [];
    private string[] soundNames = [];

    public EditingWay Way => (EditingWay)page;

    /// <summary>Whether the list of parts is shown, which takes the place of the versions.</summary>
    public bool ShowsParts => Way == EditingWay.Parts && file?.Parts is not null;

    /// <summary>Whether somebody drags a number. All of it is one change.</summary>
    public bool IsDragging => numberEditor.IsDragging;

    /// <summary>Where the picture of the open curve is on the screen, for tests.</summary>
    public ScreenArea CurvePicture => numberEditor.CurvePicture;

    /// <summary>Gives the part whose numbers are shown, or null when there is none.</summary>
    public string? FindChosenPart(EffectDocument document)
    {
        return partsList.FindChosen(document);
    }

    /// <summary>Draws the small pictures that the controls show. Call it while the program draws.</summary>
    public void Draw()
    {
        patterns.Draw();
    }

    /// <summary>Goes to another page, such as to the parts of a new effect.</summary>
    public void GoTo(EditingWay way)
    {
        page = (int)way;
    }

    /// <summary>Describes the list of parts, in an area of its own.</summary>
    public void ShowPartsList(ToolScreen screen, EffectDocument document)
    {
        partsList.Show(screen, document);
    }

    /// <summary>Describes the controls and changes the text when somebody uses one.</summary>
    /// <param name="screen">The screen.</param>
    /// <param name="input">What the player does.</param>
    /// <param name="document">The effect.</param>
    /// <param name="style">The style in which it is seen. A number that is changed in another style than its own counts only there.</param>
    public void Show(ToolScreen screen, InputState input, EffectDocument document, ArtStyleName style)
    {
        Read(document.ShownText, style);
        screen.Heading(file!.Name);
        screen.Note(file.About);
        screen.Tabs("control pages", file.Parts is null ? PageNamesWithoutParts : PageNames, ref page);
        screen.BeginDisabled(document.ShowsSaved);

        if (Way != EditingWay.Simple && style != file.Style)
        {
            screen.Note("You see another style than the one that the effect was made for. Numbers that you change here count only in this style.");
        }

        switch (Way)
        {
            case EditingWay.Simple:
                ShowSimple(screen, document);
                break;

            case EditingWay.Variations:
                variations.ShowChoices(screen, document, style);
                break;

            default:
                ShowDetails(screen, input, document, style);
                break;
        }

        screen.EndDisabled();
    }

    private void ShowSimple(ToolScreen screen, EffectDocument document)
    {
        if (isSettingUp)
        {
            setup.Show(screen, document);
        }
        else
        {
            ShowMultipliers(screen, document);
            ShowOwnControls(screen, document);
            ShowColors(screen, document);
        }

        if (file!.Parts is { Count: > 0 })
        {
            screen.Separator();
            screen.ToggleButton("Set up this page", ref isSettingUp);
            screen.Hint("Here you decide which simple controls there are, what they change, what the colors are called, and how high the effect is.");
        }
        else
        {
            isSettingUp = false;
        }
    }

    private void ShowDetails(ToolScreen screen, InputState input, EffectDocument document, ArtStyleName style)
    {
        if (!ShowsParts)
        {
            ShowNumbers(screen, input, document, style);
            return;
        }

        details ??= new PartDetails(library, numberEditor, new PatternChooser(patterns));

        if (partsList.FindChosen(document) is string id)
        {
            details.Show(screen, input, document, style, id);
        }
        else
        {
            screen.Note("Add a part on the left. Its numbers are then here.");
        }

        if (numbers.Length > 0)
        {
            screen.Heading(file!.Weather is not null ? "Its weather" : file.Wind is not null ? "Its wind" : "Its sound");
            ShowNumbers(screen, input, document, style);
        }
    }

    private void Read(string text, ArtStyleName style)
    {
        if (ReferenceEquals(text, shownText) && style == shownStyle)
        {
            return;
        }

        shownText = text;
        shownStyle = style;
        file = EffectDocument.Read(text);
        colors = [.. file.Colors.Select(color => new ColorRow(color.Key, ValueNames.MakeReadable(color.Key), color.Value))];

        // Parts show their numbers themselves, but the wind in which they fly and the weather do not belong to one of them.
        numbers = [.. EffectNumber.List(text, style)
            .Where(number => number.Group[0] != "parts")
            .Select(number => new NumberRow(number, file, canRemove: false))];
    }

    private void ShowMultipliers(ToolScreen screen, EffectDocument document)
    {
        screen.Heading("The whole effect");

        if (file!.Parts is null && (file.Wind is not null || file.Grass is not null || file.Weather is not null))
        {
            screen.Note("Only its own controls, its colors and its numbers change it.");
            return;
        }

        if (file.Material is MaterialValues material)
        {
            ShowMultipliersOfMaterial(screen, document, material);
            return;
        }

        if (file.Slime is not null || file.Jelly is not null)
        {
            ShowMultipliersOfSlime(screen, document);
            return;
        }

        if (file.IsOnlyHeard)
        {
            if (file.Sound is SoundValues sound)
            {
                ShowMultipliersOfSound(screen, document, sound);
            }
            else
            {
                screen.Note("It makes no sound itself. It is how others are heard, and only its own controls and its numbers change it.");
            }

            return;
        }

        bool isWater = file.Water is not null;

        if (file.Parts is not null || isWater)
        {
            ShowMultiplier(
                screen, document, "Size", "size", file.Size ?? 1f, LeastMultiplier, isWater ? "How long the ripples and how wide the gusts are. Large waves have numbers of their own." : "How large all of it is.");
            ShowMultiplier(
                screen, document, "Speed", "speed", file.Speed ?? 1f, LeastMultiplier, isWater ? "How fast the ripples, the rings and a river run." : "How fast all of it runs.");
        }

        if (file.Sky is { Moves: true })
        {
            ShowMultiplier(
                screen, document, "Speed", "speed", file.Speed ?? 1f, LeastMultiplier, "How fast the time, the clouds and the fog go.");
        }

        if (file.Sky is null || file.Sky.HasAir)
        {
            ShowMultiplier(
                screen, document, "Strength", "strength", file.Strength ?? 1f, 0f, isWater ? "How steep the ripples are. 0 is water like glass."
                    : file.Sky is not null ? "How much haze, fog and beams of light there are. 0 is none." : "How much of everything there is. 0 is none.");
        }
    }

    /// <summary>Slime can be larger, and jelly stronger. Both can be faster.</summary>
    private void ShowMultipliersOfSlime(ToolScreen screen, EffectDocument document)
    {
        if (file!.Slime is not null)
        {
            ShowMultiplier(screen, document, "Size", "size", file.Size ?? 1f, LeastMultiplier, "How large the drops and the whole puddle are.");
        }

        ShowMultiplier(screen, document, "Speed", "speed", file.Speed ?? 1f, LeastMultiplier, "How fast it moves.");

        if (file.Jelly is not null)
        {
            ShowMultiplier(screen, document, "Strength", "strength", file.Strength ?? 1f, 0f, "How far it wobbles. 0 is not at all.");
        }
    }

    private void ShowMultipliersOfSound(ToolScreen screen, EffectDocument document, SoundValues sound)
    {
        ShowMultiplier(screen, document, "Size", "size", file!.Size ?? 1f, LeastMultiplier, "How large that is what one hears. Larger things sound deeper.");

        if (SoundRules.Get(sound.Kind).Uses("seconds"))
        {
            ShowMultiplier(screen, document, "Speed", "speed", file.Speed ?? 1f, LeastMultiplier, "How fast all of it runs.");
        }

        ShowMultiplier(screen, document, "Strength", "strength", file.Strength ?? 1f, 0f, "How much of it there is. It changes how it sounds, not only how loud it is.");
    }

    private void ShowMultipliersOfMaterial(ToolScreen screen, EffectDocument document, MaterialValues material)
    {
        if (material.HasPatternSize)
        {
            ShowMultiplier(screen, document, "Size", "size", file!.Size ?? 1f, LeastMultiplier, "How large the pattern or the bumps are.");
            ShowMultiplier(screen, document, "Strength", "strength", file.Strength ?? 1f, 0f, "How deep the bumps are, and how strongly the colors of the pattern differ.");
        }

        if (material.Pattern == SurfacePattern.Lava)
        {
            ShowMultiplier(screen, document, "Speed", "speed", file!.Speed ?? 1f, 0f, "How fast it moves.");
        }

        if (!material.HasPatternSize)
        {
            screen.Note("It has one color and no pattern, so only its own controls change it.");
        }
    }

    private static void ShowMultiplier(
        ToolScreen screen, EffectDocument document, string shownName, string name, float value, float least, string about)
    {
        if (screen.Slider(shownName, ref value, least, MathF.Max(UsualMostMultiplier, value)))
        {
            document.History.Change(shownName, EffectEdits.SetMultiplier(document.History.Current, name, value));
        }

        screen.Hint(about);
    }

    private void ShowOwnControls(ToolScreen screen, EffectDocument document)
    {
        if (file!.Controls is not { Count: > 0 } controls)
        {
            return;
        }

        const float UsualMost = 2f;
        screen.Heading("This effect");

        for (int index = 0; index < controls.Count; index++)
        {
            EffectControl control = controls[index];
            float value = control.Value ?? 1f;
            screen.BeginNames(index);

            if (screen.Slider(control.Name, ref value, 0f, control.Most ?? UsualMost))
            {
                document.History.Change(control.Name, EffectEdits.SetControl(document.History.Current, index, value));
            }

            screen.Hint(control.About);
            screen.EndNames();
        }
    }

    private void ShowColors(ToolScreen screen, EffectDocument document)
    {
        if (colors.Length == 0)
        {
            return;
        }

        screen.Heading("Colors");

        for (int index = 0; index < colors.Length; index++)
        {
            ColorRow row = colors[index];
            Color color = row.Color;

            // A control and a color can have the same name, such as Smoke, so their numbers must differ.
            screen.BeginNames(-1 - index);

            if (screen.ColorField(row.ShownName, ref color))
            {
                document.History.Change(row.ShownName, EffectEdits.SetColor(document.History.Current, row.Name, color));
            }

            screen.EndNames();
        }
    }

    /// <summary>Shows every number of an effect without parts, such as a mood.</summary>
    private void ShowNumbers(ToolScreen screen, InputState input, EffectDocument document, ArtStyleName style)
    {
        foreach (NumberRow row in numbers)
        {
            numberEditor.Show(screen, input, document, style, row);
        }

        if (file!.Screen is ScreenValues shown)
        {
            ShowCoversTexts(screen, document, shown);
        }
        else if (file.Change is ChangeValues change)
        {
            ShowSoundOfChange(screen, document, change);
        }

        if (file.Sound is SoundValues sound)
        {
            ShowGroundOfSound(screen, document, sound);
        }
    }

    private static void ShowCoversTexts(ToolScreen screen, EffectDocument document, ScreenValues shown)
    {
        bool coversTexts = shown.CoversTexts ?? false;

        if (screen.CheckBox("Texts change too", ref coversTexts))
        {
            document.History.Change("Texts change too", EffectEdits.SetCoversTexts(document.History.Current, coversTexts));
        }

        screen.Hint("Whether texts and menus on the screen look like the rest. Without it, they stay as they are and can always be read.");
    }

    private static void ShowGroundOfSound(ToolScreen screen, EffectDocument document, SoundValues sound)
    {
        SoundRules rules = SoundRules.Get(sound.Kind);

        if (rules.Grounds.Count == 0)
        {
            return;
        }

        string[] names = [.. rules.NeedsGround ? (string[])[] : ["The usual"], .. rules.Grounds.Select(ground => ground.ToString())];
        int offset = names.Length - rules.Grounds.Count;
        int chosen = sound.Ground is SoundGround before ? offset + rules.Grounds.ToList().IndexOf(before) : 0;

        if (screen.Choice("On", names, ref chosen))
        {
            SoundGround? ground = chosen < offset ? null : rules.Grounds[chosen - offset];
            document.History.Change("What the sound is made on", EffectEdits.SetGroundOfSound(document.History.Current, ground));
        }

        screen.Hint("What rain falls on, a foot steps on, something hits, or wind blows through.");
    }

    private void ShowSoundOfChange(ToolScreen screen, EffectDocument document, ChangeValues change)
    {
        if (!ReferenceEquals(soundFiles, library.SoundNames))
        {
            soundFiles = library.SoundNames;
            soundNames = ["None", .. soundFiles.Select(library.DescribeSound)];
        }

        int chosen = 1 + soundFiles.ToList().IndexOf(change.Sound ?? "");

        if (screen.Choice("Sound", soundNames, ref chosen))
        {
            document.History.Change(
                "Sound of the change", EffectEdits.SetSoundOfChange(document.History.Current, chosen == 0 ? null : soundFiles[chosen - 1]));
        }

        screen.Hint("What a game plays when the change begins.");
    }

    /// <summary>A color with the texts that are shown, which are made only when the file changes.</summary>
    private sealed record ColorRow(string Name, string ShownName, Color Color);
}
