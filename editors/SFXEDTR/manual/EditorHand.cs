// 261229_code
// 261229_documentation
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;

namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>Uses the editor as a person does, only with the mouse and the keyboard, and writes down what it did as a script.</summary>
internal sealed class EditorHand(HeadlessGame<EffectsEditor> editor)
{
    /// <summary>Lines that begin with one of these take time. The others count from the next step on.</summary>
    private static readonly string[] StepWords = ["wait", "press", "hold", "type", "paste", "turn"];

    private readonly StringBuilder script = new();
    private string waiting = "";

    /// <summary>Everything so far, for the <c>run</c> command.</summary>
    public string Script => script.ToString();

    /// <summary>Called after every step, for example to take a picture.</summary>
    public Action? AfterStep { get; set; }

    /// <summary>How many steps the mouse needs to get to a control. With 0 it is there at once.</summary>
    public int GlideSteps { get; set; }

    /// <summary>Where the mouse is.</summary>
    public Vector2 Mouse { get; private set; }

    /// <summary>Whether the mouse button is down.</summary>
    public bool IsPressing { get; private set; }

    public void Play(string lines)
    {
        script.Append(lines).Append('\n');

        foreach (string line in lines.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            const string Move = "move mouse to ";
            IsPressing = line.StartsWith("hold press", StringComparison.Ordinal);

            if (line.StartsWith(Move, StringComparison.Ordinal))
            {
                float[] place = [.. line[Move.Length..].Split(' ').Select(number => float.Parse(number, CultureInfo.InvariantCulture))];
                Mouse = new Vector2(place[0], place[1]);
            }

            waiting += line + "\n";

            if (Array.Exists(StepWords, word => line.StartsWith(word, StringComparison.Ordinal)))
            {
                string ready = waiting;
                waiting = "";
                editor.Play(ready, AfterStep);
            }
        }
    }

    /// <summary>Moves the mouse, slowly when somebody is to see it.</summary>
    public void MoveTo(Vector2 place)
    {
        Vector2 from = Mouse;

        for (int step = 1; step < GlideSteps; step++)
        {
            Vector2 between = Vector2.Lerp(from, place, Studio.Ease(step / (float)GlideSteps));
            Play(string.Create(CultureInfo.InvariantCulture, $"move mouse to {between.X:0.#} {between.Y:0.#}\nwait 1 step"));
        }

        Play(string.Create(CultureInfo.InvariantCulture, $"move mouse to {place.X:0.#} {place.Y:0.#}"));
    }

    public EffectDocument Document => editor.Game.EffectPage.Document!;

    /// <summary>The effect as it is now, with every change.</summary>
    public EffectFile File => EffectDocument.Read(Document.History.Current);

    /// <summary>Clicks a control. What is further down is looked for with the wheel, on the right side first and then on the left one.</summary>
    /// <param name="name">Its name, with everything after ##.</param>
    /// <param name="index">Which one, when several have the name.</param>
    public void Click(string name, int index = 0)
    {
        ClickAt(Find(name, index));
    }

    public IReadOnlyList<string> SoundNames => editor.Game.Library.SoundNames;

    /// <summary>Gives a color a name on the page for the controls, and goes back to the parts.</summary>
    public void NameColor(string color, string name)
    {
        int index = File.Colors.Keys.ToList().IndexOf(color);
        GoTo(EditingWay.Simple);

        if (!CanFind("What the effect is"))
        {
            Click("Set up this page");
        }

        Type($"Color {index + 1}", name);
        GoTo(EditingWay.Parts);
    }

    public void GoTo(EditingWay way)
    {
        Click("control pages");
        Play("press key left\npress key left\n" + string.Concat(Enumerable.Repeat("press key right\n", (int)way)) + "wait 2 steps");
        Check(editor.Game.EffectPage.Controls.Way == way, $"The page did not change to {way}.");
    }

    public bool CanSee(string name)
    {
        return FindOnScreen(name).Length > 0;
    }

    /// <summary>Says whether a control exists, also further up or down.</summary>
    public bool CanFind(string name)
    {
        return Look(name, index: 0) is not null;
    }

    /// <summary>Makes a new effect on the page of the library.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="beginning">The line in the list of beginnings: 0 for a ready part, 1 for nothing, 2 for a copy.</param>
    /// <param name="ready">The name of the ready part.</param>
    public void MakeEffect(string name, int beginning, string? ready = null)
    {
        Click("New effect");
        Choose("Begin with", beginning);
        Type("Name", name);

        if (ready is not null)
        {
            ReadyMadePart part = editor.Game.Library.ReadyParts.First(part => part.Name == ready);
            Choose("Kind", PartKind.Find(part.Kind).Order);
            Pick("ready parts", FindLine(part));
        }

        Click("Make it");
    }

    /// <summary>Adds a ready part in the parts view.</summary>
    public void AddPart(string ready)
    {
        ReadyMadePart part = editor.Game.Library.ReadyParts.First(part => part.Name == ready);

        if (!CanFind("Kind"))
        {
            Click("Add a part");
        }

        Choose("Kind", PartKind.Find(part.Kind).Order);
        Pick("ready parts", FindLine(part));
        Click("Add it");
    }

    /// <summary>Chooses a line of a list that is always open.</summary>
    public void Pick(string list, int line)
    {
        Click(list);
        Play("press key home\n" + string.Concat(Enumerable.Repeat("press key down\n", line)) + "wait 2 steps");
    }

    /// <summary>Sets a number of the chosen part in its field, or in its two fields.</summary>
    public void SetNumber(string value, float from, float? to = null)
    {
        // As on the page, the first part is chosen when nobody chose one that is still there.
        string[] parts = [.. File.Parts!.Select(part => part.Id)];
        string chosen = Array.Find(parts, part => part == Document.ChosenPart) ?? parts[0];
        string name = $"##{chosen}.{value} from";

        // The larger one comes first when it grows, because the field below would otherwise move along.
        Type(name, Write(from));

        if (to is float largest)
        {
            Type($"##{chosen}.{value} to", Write(largest));
        }
    }

    public static string Write(float value)
    {
        return value.ToString("0.#####", CultureInfo.InvariantCulture);
    }

    /// <summary>Stops when something is not as a person would find it, because all that follows would go wrong.</summary>
    private static void Check(bool isRight, string problem)
    {
        if (!isRight)
        {
            throw new InvalidOperationException(problem);
        }
    }

    /// <summary>Finds the line of a ready part in the list of its kind.</summary>
    public int FindReadyPart(string name)
    {
        return FindLine(editor.Game.Library.ReadyParts.First(part => part.Name == name));
    }

    private int FindLine(ReadyMadePart part)
    {
        return editor.Game.Library.ReadyParts.Where(other => other.Kind == part.Kind).ToList().IndexOf(part);
    }

    public void ClickAt(Vector2 place)
    {
        MoveTo(place);
        Play("wait 1 step\nhold press for 2 steps\nwait 2 steps");
    }

    /// <summary>Types something into a field instead of what is there.</summary>
    public void Type(string name, string text)
    {
        Click(name);
        WriteInto(text);
    }

    /// <summary>Types something into the lowest of several fields with the same name on the right side.</summary>
    public void TypeLast(string name, string text)
    {
        ClickAt(FindLast(name));
        WriteInto(text);
    }

    private void WriteInto(string text)
    {
        Play($"press key a with control\ntype \"{text}\"\npress key enter\nwait 2 steps");
    }

    /// <summary>Opens a list and chooses the line with a certain place in it, counted from 0.</summary>
    public void Choose(string name, int line)
    {
        Click(name);
        ChooseLine(line);
    }

    public void ChooseLast(string name, int line)
    {
        ClickAt(FindLast(name));
        ChooseLine(line);
    }

    private Vector2 FindLast(string name)
    {
        const int MostTurns = 30;
        Play("move mouse to 1230 400\nwait 1 step\nturn wheel down 100\nwait 12 steps");

        for (int turn = 0; turn < MostTurns && !CanSee(name); turn++)
        {
            Play("turn wheel up 3\nwait 12 steps");
        }

        return FindOnScreen(name)[^1];
    }

    private void ChooseLine(int line)
    {
        Play("press key home\n" + string.Concat(Enumerable.Repeat("press key down\n", line)) + "press key enter\nwait 2 steps");
    }

    /// <summary>Types a color into the box of a color field.</summary>
    public void SetColor(string field, string color)
    {
        Click(field);
        Type("Value", color);

        // The first press can be for the field.
        while (editor.Game.Screen.HasPopup)
        {
            Play("press key escape\nwait 2 steps");
        }
    }

    /// <summary>Finds the middle of a control that can be seen.</summary>
    public Vector2 Find(string name, int index = 0)
    {
        Vector2? place = Look(name, index);

        if (place is null)
        {
            throw new InvalidOperationException($"There is no '{name}'. There are: {string.Join(", ", FindUsable().Select(control => control["name"]!))}");
        }

        // After something was opened or taken away, the page can still slide for a moment.
        while (true)
        {
            Play("wait 3 steps");
            Vector2 later = FindOnScreen(name)[index];

            if (later == place)
            {
                return later;
            }

            place = later;
        }
    }

    private Vector2? Look(string name, int index)
    {
        const int MostTurns = 30;
        Vector2[] sides = [new(1230f, 400f), new(125f, 400f)];

        if (FindOnScreen(name) is { } seen && seen.Length > index)
        {
            return seen[index];
        }

        foreach (Vector2 side in sides)
        {
            Play(string.Create(CultureInfo.InvariantCulture, $"move mouse to {side.X} {side.Y}\nwait 1 step\nturn wheel up 100\nwait 1 step"));

            for (int turn = 0; turn < MostTurns; turn++)
            {
                if (FindOnScreen(name) is { } found && found.Length > index)
                {
                    // What is only half visible gets out of the edge, and then everything comes to rest.
                    Play("turn wheel down 1\nwait 12 steps");
                    return FindOnScreen(name)[index];
                }

                Play("turn wheel down 3\nwait 1 step");
            }
        }

        return null;
    }

    private IEnumerable<JsonNode> FindUsable()
    {
        return JsonNode.Parse(editor.GetState().ToJson())!["controls"]!["usable"]!.AsArray().OfType<JsonNode>();
    }

    private Vector2[] FindOnScreen(string name)
    {
        return
        [
            .. FindUsable().Where(control => control["name"]!.GetValue<string>() == name)
                .Select(control => new Vector2(control["place"]!["x"]!.GetValue<float>(), control["place"]!["y"]!.GetValue<float>())),
        ];
    }
}
