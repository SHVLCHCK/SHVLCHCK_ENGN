// 261228_code
// 261228_documentation
using System.Globalization;
using Shvlchck.Effects;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The parts of an effect in the order in which they start, and what somebody can do with the chosen one.</summary>
internal sealed class PartsList(EffectLibrary library)
{
    private const float LineHeight = 26f;
    private const float LeastListHeight = 60f;
    private const float ChoicesHeight = 190f;
    private const string FromLibrary = "From another effect";

    private static readonly string[] KindNames = [.. PartKind.All.Select(kind => kind.ShownName), FromLibrary];

    private string shownText = "";
    private string[] ids = [];
    private string[] lines = [];
    private float[] begins = [];
    private bool[] offs = [];
    private IReadOnlyList<EffectPart> parts = [];
    private bool isAdding;
    private int kind;
    private int ready;
    private int otherEffect;
    private int otherPart;
    private int choicesKind = -1;
    private ReadyMadePart[] choices = [];
    private string[] choiceNames = [];
    private string[] effectNames = [];
    private string[] otherIds = [];
    private string[] otherNames = [];
    private IReadOnlyList<ShelfEffect>? knownEffects;
    private ShelfEffect[] effects = [];
    private ShelfEffect? shownEffect;
    private string otherText = "";
    private ArtStyleName style;
    private (string Text, ArtStyleName Style, string? Id, PartSet Set)? taken;

    /// <summary>Gives the part whose numbers are shown, or null when there is none.</summary>
    public string? FindChosen(EffectDocument document)
    {
        Read(document.ShownText);
        return ids.Contains(document.ChosenPart) ? document.ChosenPart : ids.FirstOrDefault();
    }

    public void Show(ToolScreen screen, EffectDocument document)
    {
        string? chosen = FindChosen(document);
        screen.Heading("Parts");

        if (ids.Length == 0)
        {
            screen.Note("There is nothing yet. Add a part to begin.");
        }
        else
        {
            ShowList(screen, document, chosen!);
        }

        screen.BeginDisabled(document.ShowsSaved);

        if (chosen is not null)
        {
            ShowActions(screen, document, chosen);
        }

        ShowAdding(screen, document);
        screen.EndDisabled();
    }

    private void Read(string text)
    {
        if (ReferenceEquals(text, shownText))
        {
            return;
        }

        shownText = text;
        EffectFile file = EffectDocument.Read(text);
        style = file.Style;
        parts = file.Parts ?? [];
        begins = EffectTimes.FindEarliestBegins(parts);
        int[] order = [.. Enumerable.Range(0, parts.Count).OrderBy(index => begins[index])];
        ids = [.. order.Select(index => parts[index].Id)];
        lines = [.. order.Select(index => Describe(parts[index], begins[index]))];
        begins = [.. order.Select(index => begins[index])];
        offs = [.. order.Select(index => EffectTimes.IsOff(parts[index]))];
    }

    private static string Describe(EffectPart part, float begin)
    {
        string name = ValueNames.MakeReadable(part.Id);
        string moment = float.IsFinite(begin) ? begin.ToString("0.00", CultureInfo.InvariantCulture) : "end";
        return $"{moment}   {name}{(EffectTimes.IsOff(part) ? " (off)" : "")}";
    }

    private void ShowList(ToolScreen screen, EffectDocument document, string chosen)
    {
        int index = Array.IndexOf(ids, chosen);

        if (screen.List("part list", lines, ref index, MathF.Max(LeastListHeight, (lines.Length * LineHeight) + screen.Style.Sizes.Spacing)))
        {
            document.ChosenPart = ids[index];
        }

        screen.Hint("All parts in the order in which they start, with the second of the effect. The page beside it shows the chosen one.");
    }

    private void ShowActions(ToolScreen screen, EffectDocument document, string chosen)
    {
        string text = document.History.Current;
        string name = ValueNames.MakeReadable(chosen);
        screen.BeginDisabled(ids.Length >= EffectChecker.MostParts);

        if (screen.Button("Copy part"))
        {
            document.History.Change($"Copy {name}", PartEdits.Copy(text, chosen, out string copy));
            document.ChosenPart = copy;
        }

        screen.EndDisabled();
        screen.SameLine();

        if (screen.Button("Delete"))
        {
            int index = Array.IndexOf(ids, chosen);
            document.ChosenPart = ids.ElementAtOrDefault(index == ids.Length - 1 ? index - 1 : index + 1);
            document.History.Change($"Delete {name}", PartEdits.Remove(text, chosen));
        }

        screen.Hint("What waits for this part then begins at the same moment without it. Undo brings everything back.");
        ShowOrder(screen, document, chosen, name);
        bool isOff = offs[Array.IndexOf(ids, chosen)];

        if (screen.ToggleButton("Off", ref isOff))
        {
            document.History.Change($"{(isOff ? "Switch off" : "Switch on")} {name}", PartEdits.SetOff(text, chosen, isOff));
        }

        screen.Hint("A part that is off stays in the effect, but nobody sees, hears or feels it, in a game too.");
        screen.SameLine();
        bool isAlone = document.ShownAlone is not null;

        if (screen.ToggleButton("Show alone", ref isAlone))
        {
            document.ShownAlone = isAlone ? chosen : null;
        }

        screen.Hint("Shows only the chosen part, with what it follows or bursts out of. It changes only this view.");

        if (document.ShownAlone is not null)
        {
            document.ShownAlone = FindChosen(document);
        }
    }

    /// <summary>
    /// The list follows the time, so a part changes places only with one that begins at the same moment. Other moments are set beside the
    /// list.
    /// </summary>
    private void ShowOrder(ToolScreen screen, EffectDocument document, string chosen, string name)
    {
        int index = Array.IndexOf(ids, chosen);
        ShowMove("Up", index - 1, "Draws it behind the part above it. The list follows the time, so only parts that start at the same moment change places.");
        screen.SameLine();
        ShowMove("Down", index + 1, "Draws it in front of the part below it. The list follows the time, so only parts that start at the same moment change places.");

        void ShowMove(string button, int other, string about)
        {
            screen.BeginDisabled(other < 0 || other >= ids.Length || begins[other] != begins[index]);

            if (screen.Button(button))
            {
                document.History.Change($"Move {name}", PartEdits.Swap(document.History.Current, chosen, ids[other]));
            }

            screen.Hint(about);
            screen.EndDisabled();
        }
    }

    private void ShowAdding(ToolScreen screen, EffectDocument document)
    {
        bool isOpen = isAdding || ids.Length == 0;
        screen.Separator();

        if (screen.ToggleButton("Add a part", ref isOpen))
        {
            isAdding = isOpen;
        }

        if (!isOpen)
        {
            return;
        }

        if (screen.Choice("Kind", KindNames, ref kind))
        {
            ready = 0;
        }

        PartSet? parts = kind < PartKind.All.Count ? ChooseReady(screen) : ChooseFromLibrary(screen);

        if (parts is null)
        {
            return;
        }

        if (ids.Length + parts.Parts.Count > EffectChecker.MostParts)
        {
            screen.Note($"An effect can have {EffectChecker.MostParts} parts, and there is no room for more.");
            return;
        }

        if (screen.Button("Add it"))
        {
            document.History.Change("Add a part", PartEdits.Add(document.History.Current, parts, out string id));
            document.ChosenPart = id;
        }
    }

    private PartSet? ChooseReady(ToolScreen screen)
    {
        if (choicesKind != kind)
        {
            choicesKind = kind;
            choices = [.. library.ReadyParts.Where(part => part.Kind == PartKind.All[kind].Name)];
            choiceNames = [.. choices.Select(part => part.Name)];
        }

        screen.List("ready parts", choiceNames, ref ready, (choiceNames.Length * LineHeight) + screen.Style.Sizes.Spacing);
        ready = Math.Clamp(ready, 0, choices.Length - 1);
        screen.Note(choices[ready].About);
        return TakeCached(choices[ready].Text, id: null);
    }

    private PartSet? ChooseFromLibrary(ToolScreen screen)
    {
        if (!ReferenceEquals(knownEffects, library.Effects))
        {
            knownEffects = library.Effects;
            effects = [.. knownEffects.Where(effect => effect.File.Parts is not null)];
            effectNames = [.. effects.Select(effect => effect.File.Name)];
        }

        screen.List("other effects", effectNames, ref otherEffect, ChoicesHeight);
        otherEffect = Math.Clamp(otherEffect, 0, effects.Length - 1);
        ShelfEffect effect = effects[otherEffect];

        if (effect != shownEffect)
        {
            shownEffect = effect;
            otherText = EffectEdits.ToText(effect.Contents);
            otherPart = 0;
            otherIds = [.. effect.File.Parts!.Select(part => part.Id)];
            otherNames = ["All of its parts", .. otherIds.Select(ValueNames.MakeReadable)];
        }

        screen.Choice("Part", otherNames, ref otherPart);
        screen.Hint("A part brings its colors along, and what follows it or bursts out of it.");
        return TakeCached(otherText, otherPart == 0 ? null : otherIds[otherPart - 1]);
    }

    /// <summary>Takes the parts out of the other file once, and not in every step.</summary>
    private PartSet TakeCached(string text, string? id)
    {
        if (taken is not { } known || known.Text != text || known.Style != style || known.Id != id)
        {
            known = (text, style, id, PartSet.Take(text, style, id));
            taken = known;
        }

        return known.Set;
    }
}
