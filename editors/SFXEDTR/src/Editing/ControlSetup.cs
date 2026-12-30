// 261229_code
// 261229_documentation
using Shvlchck.Effects;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Lets somebody make the simple controls of an effect, and give its colors names.</summary>
internal sealed class ControlSetup
{
    private const int MostNameCharacters = 40;
    private const int MostSentenceCharacters = 160;
    private const float LeastMost = 1f;
    private const float LargestMost = 10f;
    private const float LeastHeight = 0.1f;
    private const float MostHeight = 1000f;

    /// <summary>In the order of <see cref="EffectSpot"/>.</summary>
    private static readonly string[] SpotNames =
        ["Anywhere in the air", "On the ground", "On something thin", "In front of a house", "On top of a chimney", "On a weapon", "On what flies from a weapon",
            "Where a weapon hits", "On a figure", "From one figure to another", "On what flies to another figure", "Around a figure",
            "Where a ball hits a brick", "Where something is picked up", "At a chest", "On a card", "In a lake", "In a pool", "In puddles",
            "In the sea", "In a river", "Where a river falls", "On things", "On all of the ground", "On open land", "Around the camera",
            "In a pond, from the side", "Under water"];

    /// <summary>In the order of <see cref="EffectWeapon"/>.</summary>
    private static readonly string[] WeaponNames =
        ["Sword", "Heavy axe", "Sword, two cuts", "Claws", "Whip", "Shovel", "Pistol", "Shotgun", "Cannon"];

    private string shownText = "";
    private EffectFile? file;
    private string[] places = [];
    private string[] numberChoices = [];
    private string[][] changeNames = [];
    private string[] colors = [];
    private string? typedColor;
    private string typedName = "";

    /// <summary>Makes a first sentence for a control, which somebody can then write better.</summary>
    /// <param name="place">The number that it changes, such as smoke.size.</param>
    public static string CreateSentence(string place)
    {
        string[] steps = place.Split('.');
        return $"Changes \"{ValueNames.Describe(steps[1])}\" of \"{ValueNames.MakeReadable(steps[0])}\".";
    }

    public void Show(ToolScreen screen, EffectDocument document)
    {
        Read(document.History.Current);
        ShowEffect(screen, document, file!);
        screen.Heading("Simple controls");
        screen.Note("A simple control changes one or more numbers at once. Its middle, 1, is what the parts say.");

        for (int index = 0; index < (file!.Controls?.Count ?? 0); index++)
        {
            screen.BeginNames(index);
            ShowControl(screen, document, index, file.Controls![index]);
            screen.EndNames();
        }

        ShowNewControl(screen, document);
        ShowColors(screen, document);
    }

    private static void ShowEffect(ToolScreen screen, EffectDocument document, EffectFile file)
    {
        string text = document.History.Current;
        string about = file.About;
        int spot = (int)(file.Spot ?? EffectSpot.Air);
        float height = file.Height ?? 0f;
        screen.Heading("The effect");

        if (screen.TextField("What the effect is", ref about, "One sentence", MostSentenceCharacters))
        {
            Change(document, "What the effect is", EffectEdits.SetAbout(text, about));
        }

        if (screen.Choice("A game puts it", SpotNames, ref spot))
        {
            Change(document, "Where a game puts it", EffectEdits.SetSpot(text, (EffectSpot)spot));
        }

        screen.Hint("The view then shows it there too.");

        if (file.Spot is EffectSpot.Weapon or EffectSpot.Shot or EffectSpot.Hit)
        {
            int weapon = (int)(file.Weapon ?? EffectWeapon.Sword);

            if (screen.Choice("Shown with", WeaponNames, ref weapon))
            {
                Change(document, "The weapon", EffectEdits.SetWeapon(text, (EffectWeapon)weapon));
            }

            screen.Hint("The weapon that the figure of the view uses. A game can have others.");
        }

        if (screen.NumberField("How high it is", ref height, 0f, MostHeight, step: 1f))
        {
            Change(document, "How high it is", EffectEdits.SetHeight(text, height == 0f ? null : MathF.Max(LeastHeight, height)));
        }

        screen.Hint("In units, from its lowest point to its highest. A person is about 2 high. The view then shows just as much of the world, so a large effect fits. 0 is for when nobody knows.");
    }

    private static void Change(EffectDocument document, string name, string text)
    {
        document.History.Change(name, text);
    }

    private void Read(string text)
    {
        if (ReferenceEquals(text, shownText))
        {
            return;
        }

        shownText = text;
        file = EffectDocument.Read(text);

        // A control multiplies, so it could not change a 0.
        places = [.. EffectNumber.List(text, file.Style).Where(number => number.Amount is not { From: 0f, To: 0f }).Select(number => number.Place)];
        numberChoices = ["Choose a number", .. places.Select(ValueNames.DescribePlace)];
        changeNames = [.. (file.Controls ?? []).Select(control => control.Changes.Select(ValueNames.DescribePlace).ToArray())];
        colors = [.. file.Colors.Keys];
    }

    private void ShowControl(ToolScreen screen, EffectDocument document, int index, EffectControl control)
    {
        const float UsualMost = 2f;
        string text = document.History.Current;
        string name = control.Name;
        string about = control.About;
        float most = control.Most ?? UsualMost;
        screen.Separator();

        if (screen.TextField("Name", ref name, "Such as Force", MostNameCharacters))
        {
            Change(document, "Name of a control", PartEdits.SetControlText(text, index, "name", name));
        }

        if (screen.TextField("What it does", ref about, "One sentence", MostSentenceCharacters))
        {
            Change(document, "Sentence of a control", PartEdits.SetControlText(text, index, "about", about));
        }

        screen.Hint("People read this sentence when the mouse rests on the control.");

        if (screen.Slider("Goes up to", ref most, LeastMost, LargestMost, step: 0.5f))
        {
            Change(document, "End of a control", PartEdits.SetControlMost(text, index, most));
        }

        screen.Hint("At this end of the slider, the numbers are so many times as large.");
        ShowChanges(screen, document, index, control);
    }

    private void ShowChanges(ToolScreen screen, EffectDocument document, int index, EffectControl control)
    {
        const float RemoveWidth = 84f;
        string text = document.History.Current;

        for (int change = 0; change < control.Changes.Count; change++)
        {
            // The last number goes with the whole control.
            if (control.Changes.Count > 1)
            {
                screen.SetNextWidth(RemoveWidth);

                if (screen.Button($"Remove##{change}"))
                {
                    Change(document, "Remove a number from a control", PartEdits.SetChange(text, index, control.Changes[change], isChanged: false));
                }

                screen.SameLine();
            }

            screen.Text(changeNames[index][change]);
        }

        int chosen = 0;

        if (screen.Choice("Also changes", numberChoices, ref chosen) && chosen > 0)
        {
            Change(document, "Add a number to a control", PartEdits.SetChange(text, index, places[chosen - 1], isChanged: true));
        }

        if (screen.Button("Remove this control"))
        {
            Change(document, $"Remove {control.Name}", PartEdits.RemoveControl(text, index));
        }
    }

    private void ShowNewControl(ToolScreen screen, EffectDocument document)
    {
        screen.Separator();

        if (file!.Controls?.Count >= EffectChecker.MostControls)
        {
            screen.Note("There are four controls, and more would no longer be simple.");
            return;
        }

        int chosen = 0;

        if (screen.Choice("New control for", numberChoices, ref chosen) && chosen > 0)
        {
            string place = places[chosen - 1];
            Change(
                document,
                "New control",
                PartEdits.AddControl(document.History.Current, ValueNames.Describe(place.Split('.')[1]), CreateSentence(place), place));
        }

        screen.Hint("It then gets a name, a sentence and more numbers here.");
    }

    private void ShowColors(ToolScreen screen, EffectDocument document)
    {
        if (colors.Length == 0)
        {
            return;
        }

        screen.Heading("Names of the colors");
        screen.Note("A part gets another color on the page \"Parts\". Parts with the same color change together.");

        for (int index = 0; index < colors.Length; index++)
        {
            string color = colors[index];
            string name = typedColor == color ? typedName : ValueNames.MakeReadable(color);

            if (screen.TextField($"Color {index + 1}", ref name, "Such as Smoke", MostNameCharacters))
            {
                typedColor = color;
                typedName = name;
            }
        }

        // Half a name is none yet, so it counts when somebody is done typing.
        if (typedColor is string renamed && !screen.IsChanging)
        {
            typedColor = null;
            Change(document, "Name of a color", PartEdits.RenameColor(document.History.Current, renamed, typedName));
        }
    }
}
