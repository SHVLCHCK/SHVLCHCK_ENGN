// 261229_code
// 261229_documentation
using System.Text;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The numbers and other values of one part: the few that matter most first, and the rest on request.</summary>
internal sealed class PartDetails(EffectLibrary library, NumberEditor numbers, PatternChooser patterns)
{
    private const int MostNameCharacters = 40;
    private const string NewColor = "A new color";

    private static readonly string[] FlowNames = ["All at once", "One after the other", "A stream for a while", "A stream until the end"];

    private (string Text, ArtStyleName Style, string Id) shown;
    private Part? part;
    private bool showsAll;
    private string typedName = "";
    private bool isNaming;

    /// <summary>Describes the values of a part.</summary>
    public void Show(ToolScreen screen, InputState input, EffectDocument document, ArtStyleName style, string id)
    {
        Read(document.ShownText, style, id);
        Part current = part!;
        screen.Heading(current.ShownName);
        screen.Note(current.KindName);
        ShowName(screen, document, current);
        ShowBeginning(screen, input, document, style, current);
        ShowFlow(screen, document, current);

        foreach (PartValue value in current.Main)
        {
            ShowValue(screen, input, document, style, current, value);
        }

        screen.CheckBox("Show everything", ref showsAll);
        screen.Hint("Shows the other values of this part, what can be added, and into which parts it bursts.");

        if (!showsAll)
        {
            return;
        }

        foreach (PartValue value in current.Others)
        {
            ShowValue(screen, input, document, style, current, value);
        }

        ShowMissing(screen, document, current);
        ShowBursts(screen, document, current);
    }

    private void Read(string text, ArtStyleName style, string id)
    {
        if (ReferenceEquals(text, shown.Text) && style == shown.Style && id == shown.Id)
        {
            return;
        }

        if (id != shown.Id)
        {
            numbers.Close();
            patterns.Close();
            isNaming = false;
        }

        shown = (text, style, id);
        part = new Part(text, style, id, library);
    }

    private void ShowName(ToolScreen screen, EffectDocument document, Part current)
    {
        string name = isNaming ? typedName : current.ShownName;

        if (screen.TextField("Name", ref name, "Such as Big smoke", MostNameCharacters))
        {
            typedName = name;
            isNaming = true;
        }

        // Half a name is none yet, so it counts when somebody is done typing.
        if (isNaming && !screen.IsChanging)
        {
            isNaming = false;
            string changed = PartEdits.Rename(document.History.Current, current.Id, typedName, out string newId);
            document.History.Change($"Name of {current.ShownName}", changed);
            document.ChosenPart = newId;
        }
    }

    private void ShowBeginning(ToolScreen screen, InputState input, EffectDocument document, ArtStyleName style, Part current)
    {
        if (current.Carriers.Length > 0)
        {
            int carrier = current.Carrier;

            if (screen.Choice("Behind", current.CarrierNames, ref carrier))
            {
                document.History.Change(
                    $"What {current.ShownName} follows",
                    PartEdits.SetCarrier(document.History.Current, current.Id, carrier == 0 ? null : current.Carriers[carrier - 1]));
            }

            screen.Hint("Each thing of that part gets a band of its own. Behind the effect itself, it is seen when the effect moves.");
        }

        if (current.IsBehindSomething)
        {
            return;
        }

        if (current.BurstNote.Length > 0)
        {
            screen.Note(current.BurstNote);
        }
        else
        {
            int start = current.Start;

            if (screen.Choice("Begins", current.StartNames, ref start))
            {
                document.History.Change(
                    $"Beginning of {current.ShownName}", PartEdits.SetStart(document.History.Current, current.Id, current.Starts[start]));
            }

            screen.Hint("What this part waits for. Only parts are listed for which it can wait.");
        }

        numbers.Show(screen, input, document, style, current.Wait);
    }

    private static void ShowFlow(ToolScreen screen, EffectDocument document, Part current)
    {
        // The pieces of a figure are all there at once.
        if (current.Typed is not FlyingPart flying || flying is PiecesPart { Form: PieceForm.Own })
        {
            return;
        }

        int flow = (int)PartEdits.GetFlow(flying);
        screen.BeginDisabled(current.BurstNote.Length > 0);

        if (screen.Choice("They come", FlowNames, ref flow))
        {
            document.History.Change(
                $"How {current.ShownName} comes", PartEdits.SetFlow(document.History.Current, current.Id, (PartFlow)flow));
        }

        screen.Hint("Whether there is a certain number, or new ones come all the time.");
        screen.EndDisabled();
    }

    private void ShowValue(
        ToolScreen screen, InputState input, EffectDocument document, ArtStyleName style, Part current, PartValue value)
    {
        if (current.Numbers.TryGetValue(value.Name, out NumberRow? number))
        {
            numbers.Show(screen, input, document, style, number);
        }
        else if (PartValues.IsColor(value.Name))
        {
            ShowColor(screen, document, current, value);
        }
        else if (value.IsSwitch)
        {
            bool isOn = value.Value!.GetValue<bool>();

            if (screen.CheckBox(ValueNames.Describe(value.Name), ref isOn))
            {
                Set(document, current, value, isOn ? "true" : "false");
            }

            screen.Hint(value.About);
        }
        else if (value.Name is "pattern" or "secondPattern")
        {
            ShowPattern(screen, document, current, value);
        }
        else if (value.Choices is null && value.Name != "file")
        {
            ShowText(screen, document, current, value);
        }
        else
        {
            ShowChoice(screen, document, current, value);
        }
    }

    /// <summary>Shows a field for a word. An empty one cannot be shown by the effect, so it does not count.</summary>
    private static void ShowText(ToolScreen screen, EffectDocument document, Part current, PartValue value)
    {
        string text = value.Text;

        if (screen.TextField(ValueNames.Describe(value.Name), ref text, "Such as Miss", WordPart.MostCharacters) && text.Trim().Length > 0)
        {
            Set(document, current, value, PartText.WriteValue(JsonValue.Create(text)));
        }

        screen.Hint(value.About);
    }

    private void ShowPattern(ToolScreen screen, EffectDocument document, Part current, PartValue value)
    {
        EffectPattern before = Enum.Parse<EffectPattern>(value.Text, ignoreCase: true);
        string place = $"{current.Id}.{value.Name}";

        if (patterns.Show(screen, ValueNames.Describe(value.Name), place, value.About, before) is EffectPattern chosen)
        {
            string name = value.Choices!.First(choice => string.Equals(choice, chosen.ToString(), StringComparison.OrdinalIgnoreCase));
            Set(document, current, value, PartText.WriteValue(JsonValue.Create(name)));
        }
    }

    private void ShowChoice(ToolScreen screen, EffectDocument document, Part current, PartValue value)
    {
        IReadOnlyList<string> names = value.Name == "file" ? library.SoundNames : value.Choices ?? [];
        string[] shownNames = current.FindShownNames(value.Name, names);
        int chosen = names.Count - 1;

        while (chosen >= 0 && names[chosen] != value.Text)
        {
            chosen--;
        }

        if (screen.Choice(ValueNames.Describe(value.Name), shownNames, ref chosen))
        {
            Set(document, current, value, PartText.WriteValue(JsonValue.Create(names[chosen])));
        }

        screen.Hint(value.About);
    }

    private static void ShowColor(ToolScreen screen, EffectDocument document, Part current, PartValue value)
    {
        const float SwatchWidth = 90f;
        string name = value.Text;
        string shownName = ValueNames.Describe(value.Name);
        int chosen = Array.IndexOf(current.Colors, name);
        float width = screen.GetFreeWidth();
        screen.SetNextWidth(MathF.Max(1f, width - SwatchWidth - screen.Style.Sizes.Spacing));

        if (screen.Choice(shownName, current.ColorNames, ref chosen))
        {
            string text = document.History.Current;
            document.History.Change(
                $"{current.ShownName}: {shownName}",
                chosen == current.Colors.Length
                    ? PartEdits.AddColor(text, current.Id, value.Name)
                    : PartEdits.SetColor(text, current.Id, value.Name, current.Colors[chosen]));
        }

        screen.Hint(current.ColorHints[value.Name]);

        // A color that was just chosen is in the next step.
        if (!current.File.Colors.TryGetValue(name, out Color color))
        {
            return;
        }

        screen.SameLine();
        screen.SetNextWidth(SwatchWidth);

        if (screen.ColorField(ValueNames.GetColorField(value.Name), ref color))
        {
            document.History.Change(ValueNames.MakeReadable(name), EffectEdits.SetColor(document.History.Current, name, color));
        }
    }

    private static void Set(EffectDocument document, Part current, PartValue value, string json)
    {
        document.History.Change(
            $"{current.ShownName}: {ValueNames.Describe(value.Name)}",
            PartEdits.SetValue(document.History.Current, current.Id, value.Name, json));
    }

    private void ShowMissing(ToolScreen screen, EffectDocument document, Part current)
    {
        int added = 0;

        if (screen.Choice("Add a value", current.MissingNames, ref added) && added > 0)
        {
            string name = current.Missing[added - 1];
            document.History.Change(
                $"Add {ValueNames.Describe(name)} to {current.ShownName}",
                PartEdits.AddValue(document.History.Current, current.Id, name));
            numbers.Open($"{current.Id}.{name}");
        }

        screen.Hint("Everything else that this kind of part can have. It begins with a number that can be seen at once.");
        int removed = 0;

        if (current.Removable.Length > 0 && screen.Choice("Remove a value", current.RemovableNames, ref removed) && removed > 0)
        {
            string name = current.Removable[removed - 1];
            document.History.Change(
                $"Remove {ValueNames.Describe(name)} from {current.ShownName}",
                PartEdits.RemoveValue(document.History.Current, current.Id, name));
        }
    }

    private static void ShowBursts(ToolScreen screen, EffectDocument document, Part current)
    {
        if (current.Typed is not FlyingPart flying)
        {
            return;
        }

        screen.Heading("Bursts into");

        foreach (string target in flying.BurstInto ?? [])
        {
            if (screen.Button($"Remove##{target}"))
            {
                Change(target, isTarget: false);
            }

            screen.SameLine();
            screen.Text(ValueNames.MakeReadable(target));
        }

        int added = 0;

        if (current.Targets.Length == 0)
        {
            screen.Note("There is no other part into which it could burst.");
        }
        else if (screen.Choice("Another part", current.TargetNames, ref added) && added > 0)
        {
            Change(current.Targets[added - 1], isTarget: true);
        }

        screen.Hint("That part then no longer begins by itself, but wherever one of these is when its time is over.");

        void Change(string target, bool isTarget)
        {
            document.History.Change(
                $"What {current.ShownName} bursts into", PartEdits.SetTarget(document.History.Current, current.Id, target, isTarget));
        }
    }

    /// <summary>A part with every text and choice that is shown. It is made only when the file changes.</summary>
    private sealed class Part
    {
        private const string Choose = "Choose one";
        private readonly Dictionary<string, string[]> shownNames = new(StringComparer.Ordinal);

        public Part(string text, ArtStyleName style, string id, EffectLibrary library)
        {
            Id = id;
            ShownName = ValueNames.MakeReadable(id);
            File = EffectDocument.Read(text);
            IReadOnlyList<EffectPart> parts = File.Parts!;
            Typed = parts.First(other => other.Id == id);
            JsonObject json = EffectText.ParseInStyle(Encoding.UTF8.GetBytes(text), style)["parts"]!.AsArray()
                .First(other => other!["id"]!.GetValue<string>() == id)!.AsObject();
            PartKind kind = PartKind.Find(json[EffectPart.KindName]!.GetValue<string>());
            KindName = kind.ShownName;
            bool isTarget = EffectTimes.IsBurstTarget(parts, id);
            IReadOnlyList<PartValue> all = [.. PartValues.List(json).Select(value => value with { About = ValueNames.Explain(value.About) })];
            Numbers = EffectNumber.List(text, style).Where(number => number.Id == id).ToDictionary(
                number => number.Name, number => new NumberRow(number, File, PartValues.CanRemove(json, number.Name, isTarget)));
            Wait = Numbers.GetValueOrDefault("start") ?? CreateWait(parts, all);
            PartValue[] present = [.. all.Where(value => value.Value is not null && !IsShownElsewhere(value.Name))];
            Main = [.. kind.MainValues.Select(name => present.FirstOrDefault(value => value.Name == name)).OfType<PartValue>()];
            Others = [.. present.Where(value => !kind.MainValues.Contains(value.Name))];
            Missing = [.. all.Select(value => value.Name).Where(name => PartValues.CanAdd(json, name, isTarget))];
            MissingNames = [Choose, .. Missing.Select(ValueNames.Describe)];
            Removable = [.. present.Select(value => value.Name).Where(name => !Numbers.ContainsKey(name) && PartValues.CanRemove(json, name, isTarget))];
            RemovableNames = [Choose, .. Removable.Select(ValueNames.Describe)];
            ColorHints = all.Where(value => PartValues.IsColor(value.Name)).ToDictionary(
                value => value.Name,
                value => $"{value.About} Everything with the same name changes together. \"{NewColor}\" gives this one its own.");
            Colors = [.. File.Colors.Keys];
            ColorNames = [.. Colors.Select(ValueNames.MakeReadable), NewColor];
            FindStarts(parts);
            FindCarriers(parts);
            string[] sources = [.. parts.OfType<FlyingPart>().Where(other => other.BurstInto?.Contains(id) ?? false)
                .Select(other => $"\"{ValueNames.MakeReadable(other.Id)}\"")];
            BurstNote = Typed.OnHit == true ? "It begins wherever the effect is hit."
                : sources.Length == 0 ? "" : $"It begins wherever one of {string.Join(" or ", sources)} bursts.";
            Targets = [.. PartEdits.FindPossibleTargets(parts, id).Where(target => !((Typed as FlyingPart)?.BurstInto?.Contains(target) ?? false))];
            TargetNames = ["Choose a part", .. Targets.Select(ValueNames.MakeReadable)];
            shownNames["file"] = [.. library.SoundNames.Select(name => ValueNames.MakeReadable(Path.GetFileNameWithoutExtension(name)))];
        }

        public string Id { get; }

        public string ShownName { get; }

        public string KindName { get; }

        public EffectFile File { get; }

        /// <summary>The part as it is written, without the values for another style.</summary>
        public EffectPart Typed { get; }

        public PartValue[] Main { get; }

        public PartValue[] Others { get; }

        public IReadOnlyDictionary<string, NumberRow> Numbers { get; }

        /// <summary>How long it waits. It is shown also when the file says nothing, because nearly every part needs it.</summary>
        public NumberRow Wait { get; }

        public string[] Missing { get; }

        public string[] MissingNames { get; }

        public string[] Removable { get; }

        public string[] RemovableNames { get; }

        public IReadOnlyDictionary<string, string> ColorHints { get; }

        public string[] Colors { get; }

        public string[] ColorNames { get; }

        public IReadOnlyList<PartStart> Starts { get; private set; } = [];

        public string[] StartNames { get; private set; } = [];

        public int Start { get; private set; }

        public string[] Carriers { get; private set; } = [];

        public string[] CarrierNames { get; private set; } = [];

        /// <summary>What a band is behind, counted from 1, or 0 for the effect itself.</summary>
        public int Carrier { get; private set; }

        public bool IsBehindSomething => Typed is RibbonPart { Behind: not null };

        /// <summary>What to say when it begins with a burst, or an empty text.</summary>
        public string BurstNote { get; }

        public string[] Targets { get; }

        public string[] TargetNames { get; }

        public string[] FindShownNames(string value, IReadOnlyList<string> names)
        {
            if (!shownNames.TryGetValue(value, out string[]? found))
            {
                found = [.. names.Select(ValueNames.MakeReadable)];
                shownNames.Add(value, found);
            }

            return found;
        }

        private static bool IsShownElsewhere(string name)
        {
            return name is "id" or "kind" or "start" or "startWith" or "startAfter" or "behind" or "burstInto" or "isOff";
        }

        private NumberRow CreateWait(IReadOnlyList<EffectPart> parts, IReadOnlyList<PartValue> all)
        {
            PartValue start = all.First(value => value.Name == "start");
            int index = parts.ToList().FindIndex(part => part.Id == Id);
            return new NumberRow(new EffectNumber(["parts", $"[{index}]"], Id, start.Name, start.About, default, start.Shape), File, canRemove: false);
        }

        private void FindStarts(IReadOnlyList<EffectPart> parts)
        {
            PartStart now = new(Typed.StartWith ?? Typed.StartAfter, Typed.StartAfter is not null);
            Starts = PartEdits.FindPossibleStarts(parts, Id);
            StartNames = [.. Starts.Select(Describe)];
            Start = Starts.ToList().IndexOf(now);

            static string Describe(PartStart start)
            {
                return start.Awaited is not string awaited
                    ? "With the effect"
                    : start.IsAfter ? $"After {ValueNames.MakeReadable(awaited)}" : $"With {ValueNames.MakeReadable(awaited)}";
            }
        }

        private void FindCarriers(IReadOnlyList<EffectPart> parts)
        {
            if (Typed is not RibbonPart ribbon)
            {
                return;
            }

            Carriers = [.. PartEdits.FindPossibleCarriers(parts, Id)];
            CarrierNames = ["The effect itself", .. Carriers.Select(ValueNames.MakeReadable)];
            Carrier = 1 + Array.IndexOf(Carriers, ribbon.Behind);
        }
    }
}
