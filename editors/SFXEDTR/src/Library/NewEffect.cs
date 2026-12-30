// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>An effect that nobody saved yet.</summary>
/// <param name="Effect">The effect before its first change. A new one has no parts then.</param>
/// <param name="Text">What it begins with.</param>
internal sealed record NewEffect(ShelfEffect Effect, string Text);

/// <summary>Asks what a new effect is called and what it begins with.</summary>
/// <param name="library">All effects.</param>
/// <param name="isForSounds">Whether it makes effects that are only heard. They have no parts, so each begins with a copy of another one.</param>
internal sealed class NewEffectForm(EffectLibrary library, bool isForSounds)
{
    private const int MostNameCharacters = 60;
    private const int MostSentenceCharacters = 160;
    private const float ListHeight = 190f;
    private const string UsualSentence = "Made with SFXEDTR.";

    /// <summary>The way from a file of the library to the schema of effects.</summary>
    private const string SchemaWay = "../../../../../../schemas/effect.schema.json";

    private static readonly string[] BeginningNames = ["A part that is ready", "Nothing", "A copy of an effect"];
    private static readonly string[] KindNames = [.. PartKind.All.Select(kind => kind.ShownName)];
    private static readonly string[] StyleNames = [.. Enum.GetValues<ArtStyleName>().Select(EffectNames.Describe)];
    private static readonly string[] ThemeNames = [.. Enum.GetValues<EffectTheme>().Select(EffectNames.Describe)];
    private static readonly string[] WorldNames = ["2D and 3D", "2D", "3D"];

    private string name = "";
    private string about = "";
    private int beginning;
    private int kind;
    private int ready;
    private int copied;
    private int style;
    private int theme;
    private int world;
    private int group;
    private string newGroup = "";
    private string problem = "";
    private int choicesKind = -1;
    private ReadyMadePart[] choices = [];
    private string[] choiceNames = [];
    private IReadOnlyList<ShelfEffect>? knownEffects;

    /// <summary>What can be copied: only what is on the same page.</summary>
    private ShelfEffect[] originals = [];
    private string[] effectNames = [];
    private string[] groups = [];
    private string[] groupNames = [];
    private int groupsTheme = -1;

    private enum Beginning
    {
        ReadyMadePart,
        Nothing,
        Copy,
    }

    private Beginning ChosenBeginning => isForSounds ? Beginning.Copy : (Beginning)beginning;

    /// <summary>Describes the form.</summary>
    /// <param name="screen">The screen.</param>
    /// <param name="isTaken">Whether an effect that is open and not saved has a file name already.</param>
    /// <param name="wasCancelled">Whether somebody wants to go back to the cards.</param>
    /// <returns>The new effect when somebody made it in this step, or null.</returns>
    public NewEffect? Show(ToolScreen screen, Func<string, bool> isTaken, out bool wasCancelled)
    {
        bool isFirstTime = knownEffects is null;
        FindEffects();

        if (isForSounds && isFirstTime)
        {
            TakeOverChosen();
        }

        screen.Heading(isForSounds ? "A new sound" : "A new effect");
        screen.TextField("Name", ref name, isForSounds ? "Such as Rain on my hut" : "Such as Blue torch", MostNameCharacters);

        if (isForSounds)
        {
            screen.Note("It begins as a copy of this one:");
        }
        else if (screen.Choice("Begin with", BeginningNames, ref beginning) && ChosenBeginning == Beginning.Copy)
        {
            TakeOverChosen();
        }

        ShowBeginning(screen);
        ShowPlace(screen);

        if (problem.Length > 0)
        {
            screen.Note(problem);
        }

        screen.BeginDisabled(string.IsNullOrWhiteSpace(name));
        NewEffect? made = screen.Button("Make it") ? Make(isTaken) : null;
        screen.EndDisabled();
        screen.SameLine();
        wasCancelled = screen.Button(isForSounds ? "Back to the sounds" : "Back to the library");
        screen.Note("Nothing is written into a file until you save it.");
        return made;
    }

    /// <summary>Makes the effect before it had any part, which is what undoing everything leads to.</summary>
    public static ShelfEffect CreateEmpty(string fileName, EffectFile file)
    {
        string text = EffectHeader.Of(file).CreateEmpty(file.Style, SchemaWay);
        return new ShelfEffect(fileName, EffectEdits.ToContents(text), EffectDocument.Read(text));
    }

    private void FindEffects()
    {
        if (!ReferenceEquals(knownEffects, library.Effects))
        {
            knownEffects = library.Effects;
            originals = [.. knownEffects.Where(effect => effect.File.IsOnlyHeard == isForSounds)];
            effectNames = [.. originals.Select(effect => $"{effect.File.Name} ({effect.File.Group})")];
            copied = Math.Clamp(copied, 0, Math.Max(0, effectNames.Length - 1));
            groupsTheme = -1;
        }

        if (groupsTheme != theme)
        {
            groupsTheme = theme;
            groups = [.. knownEffects!.Where(effect => effect.File.Theme == (EffectTheme)theme).Select(effect => effect.File.Group).Distinct().Order()];
            groupNames = ["A new card", .. groups];
            group = Math.Clamp(group, 0, groups.Length);
        }
    }

    private void ShowBeginning(ToolScreen screen)
    {
        switch (ChosenBeginning)
        {
            case Beginning.ReadyMadePart:
                if (screen.Choice("Kind", KindNames, ref kind))
                {
                    ready = 0;
                }

                FindChoices();
                screen.List("ready parts", choiceNames, ref ready, (choiceNames.Length * screen.Style.Sizes.ControlHeight) + screen.Style.Sizes.Spacing);
                ready = Math.Clamp(ready, 0, choices.Length - 1);
                screen.Note(choices[ready].About);
                break;

            case Beginning.Copy when effectNames.Length > 0:
                if (screen.List("copied effect", effectNames, ref copied, ListHeight))
                {
                    TakeOverChosen();
                }

                screen.Note(originals[copied].File.About);
                break;

            default:
                break;
        }
    }

    private void FindChoices()
    {
        if (choicesKind != kind)
        {
            choicesKind = kind;
            choices = [.. library.ReadyParts.Where(part => part.Kind == PartKind.All[kind].Name)];
            choiceNames = [.. choices.Select(part => part.Name)];
        }
    }

    /// <summary>A copy belongs beside its original, unless somebody says something else.</summary>
    private void TakeOverChosen()
    {
        if (copied >= originals.Length)
        {
            return;
        }

        EffectFile file = originals[copied].File;
        theme = (int)file.Theme;
        style = (int)file.Style;
        world = file.Views.Count > 1 ? 0 : 1 + (int)file.Views[0];
        groupsTheme = -1;
        FindEffects();
        group = 1 + Array.IndexOf(groups, file.Group);
    }

    private void ShowPlace(ToolScreen screen)
    {
        screen.Heading("Where it belongs");

        if (!isForSounds)
        {
            ShowLook(screen);
        }

        screen.Choice("Theme", ThemeNames, ref theme);
        FindEffects();
        screen.Choice("Card", groupNames, ref group);
        screen.Hint("Effects on the same card are versions of each other.");

        if (group == 0)
        {
            screen.TextField("Name of the card", ref newGroup, "The same as the effect", MostNameCharacters);
        }

        screen.TextField("What it is", ref about, "One sentence", MostSentenceCharacters);
        screen.Hint("The search of the library finds these words too. You can write it later.");
    }

    /// <summary>Describes what a sound does not have.</summary>
    private void ShowLook(ToolScreen screen)
    {
        screen.BeginDisabled(ChosenBeginning == Beginning.Copy);
        screen.Choice("Style", StyleNames, ref style);
        screen.Hint("The art style that you make it for. The other two can draw it as well.");
        screen.EndDisabled();
        screen.Choice("For", WorldNames, ref world);
        screen.Hint("Where it works: in flat games, or in games with depth.");
    }

    private NewEffect? Make(Func<string, bool> isTaken)
    {
        string trimmed = name.Trim();

        try
        {
            string fileName = library.CreateName((EffectTheme)theme, trimmed);

            if (isTaken(fileName))
            {
                problem = "You already began an effect with this name. Choose another name.";
                return null;
            }

            NewEffect made = Create(fileName, trimmed);
            (name, about, newGroup, problem) = ("", "", "", "");
            return made;
        }
        catch (ShvlchckException exception)
        {
            problem = exception.Message;
            return null;
        }
    }

    private NewEffect Create(string fileName, string trimmed)
    {
        string card = group > 0 ? groups[group - 1] : string.IsNullOrWhiteSpace(newGroup) ? trimmed : newGroup.Trim();
        EffectHeader header = new(
            trimmed,
            string.IsNullOrWhiteSpace(about) ? UsualSentence : about.Trim(),
            (EffectTheme)theme,
            card,
            [],
            world == 0 ? [EffectWorld.Flat, EffectWorld.Space] : [(EffectWorld)(world - 1)]);

        if (ChosenBeginning == Beginning.Copy)
        {
            ShelfEffect original = originals[copied];
            string text = (header with { Tags = original.File.Tags }).PutInto(EffectEdits.ToText(original.Contents));

            // Without the copied parts there would be no family, so undoing leads back to the copy.
            return new NewEffect(new ShelfEffect(fileName, EffectEdits.ToContents(text), EffectDocument.Read(text)), text);
        }

        string empty = header.CreateEmpty((ArtStyleName)style, SchemaWay);
        ShelfEffect effect = new(fileName, EffectEdits.ToContents(empty), EffectDocument.Read(empty));
        return new NewEffect(effect, ChosenBeginning == Beginning.Nothing
            ? empty
            : PartEdits.Add(empty, PartSet.Take(choices[ready].Text, (ArtStyleName)style), out _));
    }
}
