// 261229_code
// 261229_documentation
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.Effects;

/// <summary>When a part begins.</summary>
/// <param name="Awaited">The part that it waits for, or null for the beginning of the effect.</param>
/// <param name="IsAfter">Whether it waits until that part is over, and not only until it begins.</param>
internal readonly record struct PartStart(string? Awaited, bool IsAfter);

/// <summary>How the things of a part come.</summary>
internal enum PartFlow
{
    AllAtOnce,
    OneAfterTheOther,
    StreamForAWhile,
    StreamUntilTheEnd,
}

/// <summary>Adds, removes and connects the parts of an effect in the text of its file.</summary>
/// <remarks>
/// Whatever refers to a part, a value or a color goes along: parts that wait for it, controls, and values for other art styles. So a text
/// without mistakes stays one. Everything else in the file stays as somebody wrote it.
/// </remarks>
internal static class PartEdits
{
    private const string Parts = "parts";
    private const string Controls = "controls";
    private const string Changes = "changes";
    private const string Styles = "styles";
    private const string Colors = "colors";

    /// <summary>Makes a name for the file out of one for people, such as bigSmoke out of "Big smoke".</summary>
    /// <param name="name">What somebody typed.</param>
    /// <param name="taken">The names that are used already.</param>
    /// <param name="usual">The name when no letter fits.</param>
    public static string CreateId(string name, IEnumerable<string> taken, string usual = "part")
    {
        StringBuilder id = new();
        bool isNewWord = false;

        foreach (char letter in name.Normalize(NormalizationForm.FormD))
        {
            if (char.IsAsciiLetterOrDigit(letter))
            {
                // A name begins with a letter.
                if (id.Length > 0 || char.IsAsciiLetter(letter))
                {
                    id.Append(id.Length == 0 ? char.ToLowerInvariant(letter) : isNewWord ? char.ToUpperInvariant(letter) : letter);
                    isNewWord = false;
                }
            }
            else if (char.IsWhiteSpace(letter) || char.IsPunctuation(letter))
            {
                isNewWord = true;
            }
        }

        string wanted = id.Length == 0 ? usual : id.ToString();
        HashSet<string> used = [.. taken, .. EffectText.AllGroups];

        if (!used.Contains(wanted))
        {
            return wanted;
        }

        string stem = wanted.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
        return Enumerable.Range(2, int.MaxValue - 2).Select(number => $"{stem}{number}").First(other => !used.Contains(other));
    }

    /// <summary>Puts parts of another effect behind the others.</summary>
    /// <param name="text">The file.</param>
    /// <param name="parts">The parts, from <see cref="PartSet.Take"/>.</param>
    /// <param name="id">The new id of the first one.</param>
    /// <returns>The new text.</returns>
    public static string Add(string text, PartSet parts, out string id)
    {
        PartSet fitting = parts.FitInto(Parse(text));

        foreach ((string name, JsonNode curve) in fitting.Curves)
        {
            text = EnsureGroup(text, "curves", Styles, Parts);
            text = JsonTextPatch.Set(text, ["curves", name], PartText.WriteValue(curve));
        }

        foreach ((string name, string color) in fitting.Colors)
        {
            text = JsonTextPatch.Set(text, [Colors, name], JsonTextPatch.Quote(color));
        }

        foreach (JsonObject part in fitting.Parts)
        {
            text = AddPart(text, part);
        }

        id = GetId(fitting.Parts[0]);
        return text;
    }

    /// <summary>Puts a copy of a part behind the others. It has the same colors, and the same controls change it.</summary>
    public static string Copy(string text, string id, out string newId)
    {
        JsonObject file = Parse(text);
        IReadOnlyList<EffectPart> parts = Read(text).Parts!;
        JsonObject copy = FindPart(file, id).DeepClone().AsObject();
        newId = CreateId(id, parts.Select(part => part.Id));
        copy["id"] = newId;

        // Only one band can be behind each part.
        if (copy["behind"] is not null)
        {
            copy.Remove("behind");

            if (FindPossibleCarriers(parts, id).FirstOrDefault(carrier => HasNoRibbon(parts, carrier)) is string carrier)
            {
                copy["behind"] = carrier;
            }
        }

        text = AddPart(text, copy);

        for (int index = 0; index < parts.Count; index++)
        {
            if (parts[index] is FlyingPart { BurstInto: { } targets } && targets.Contains(id))
            {
                text = JsonTextPatch.AddToList(text, [Parts, Step(index), "burstInto"], JsonTextPatch.Quote(newId));
            }
        }

        return CopyPlaces(text, file, id, newId);
    }

    /// <summary>Removes a part. What waited for it begins at the same moment as before, and bands behind it go too.</summary>
    public static string Remove(string text, string id)
    {
        IReadOnlyList<EffectPart> parts = Read(text).Parts!;
        HashSet<string> removed = [id, .. parts.OfType<RibbonPart>().Where(ribbon => ribbon.Behind == id).Select(ribbon => ribbon.Id)];
        text = FreeFrom(text, removed);

        for (int index = parts.Count - 1; index >= 0; index--)
        {
            if (removed.Contains(parts[index].Id))
            {
                text = JsonTextPatch.Remove(text, Parts, Step(index));
            }
        }

        return Tidy(text);
    }

    /// <summary>Gives a part another name, also where something refers to it.</summary>
    public static string Rename(string text, string id, string name, out string newId)
    {
        JsonObject file = Parse(text);
        JsonArray parts = file[Parts]!.AsArray();
        newId = CreateId(name, parts.Select(part => GetId(part!)).Where(other => other != id));

        if (newId == id)
        {
            return text;
        }

        Dictionary<string, string> values = [];

        for (int index = 0; index < parts.Count; index++)
        {
            JsonObject part = parts[index]!.AsObject();

            foreach (string reference in (string[])["id", "startWith", "startAfter", "behind"])
            {
                if (PartValues.GetText(part, reference) == id)
                {
                    values[$"{Parts}/{Step(index)}/{reference}"] = JsonTextPatch.Quote(newId);
                }
            }

            foreach ((string target, int place) in ReadNames(part["burstInto"]).Select((target, place) => (target, place)))
            {
                if (target == id)
                {
                    values[$"{Parts}/{Step(index)}/burstInto/{Step(place)}"] = JsonTextPatch.Quote(newId);
                }
            }
        }

        foreach ((int control, int change, string place) in FindChanges(file))
        {
            if (IsOf(place, id))
            {
                values[$"{Controls}/{Step(control)}/{Changes}/{Step(change)}"] = JsonTextPatch.Quote(MovePlace(place, newId));
            }
        }

        text = JsonTextPatch.SetAll(text, values);

        foreach ((string style, string place, _) in FindStyleValues(file))
        {
            if (IsOf(place, id))
            {
                text = JsonTextPatch.Rename(text, [Styles, style, place], MovePlace(place, newId));
            }
        }

        return text;
    }

    /// <summary>Lets two parts change places in the file. Of those that begin together, the later one is drawn in front.</summary>
    public static string Swap(string text, string id, string otherId)
    {
        return JsonTextPatch.Swap(text, [Parts, FindStep(text, id)], [Parts, FindStep(text, otherId)]);
    }

    /// <summary>Switches a part off or on again.</summary>
    public static string SetOff(string text, string id, bool isOff)
    {
        ReadOnlySpan<string> place = [Parts, FindStep(text, id), "isOff"];
        return isOff ? JsonTextPatch.Set(text, place, "true") : JsonTextPatch.Remove(text, place);
    }

    /// <summary>Gives everything that a part could wait for, with the beginning of the effect first.</summary>
    /// <remarks>It leaves out what would never let the part begin, or never let it end.</remarks>
    public static IReadOnlyList<PartStart> FindPossibleStarts(IReadOnlyList<EffectPart> parts, string id)
    {
        List<PartStart> starts = [new PartStart(null, false)];
        int index = FindIndex(parts, id);

        if (!CanWait(parts, parts[index]))
        {
            return starts;
        }

        foreach (EffectPart other in parts.Where(other => other.Id != id && CanWait(parts, other)))
        {
            if (!MakesCircle(parts, index, parts[index] with { StartWith = other.Id, StartAfter = null }))
            {
                starts.Add(new PartStart(other.Id, IsAfter: false));

                if (float.IsFinite(EffectTimes.GetLength(other)) || float.IsFinite(EffectTimes.GetLength(parts[index])))
                {
                    starts.Add(new PartStart(other.Id, IsAfter: true));
                }
            }
        }

        return starts;
    }

    /// <summary>Whether a part can wait for others, and others for it. A part into which something bursts can begin many times.</summary>
    public static bool CanWait(IReadOnlyList<EffectPart> parts, EffectPart part)
    {
        return !EffectTimes.IsBurstTarget(parts, part.Id) && part is not RibbonPart { Behind: not null };
    }

    /// <summary>Lets a part wait for another one, or for nothing.</summary>
    public static string SetStart(string text, string id, PartStart start)
    {
        string step = FindStep(text, id);
        text = JsonTextPatch.Remove(text, Parts, step, "startWith");
        text = JsonTextPatch.Remove(text, Parts, step, "startAfter");
        return start.Awaited is string awaited
            ? JsonTextPatch.Set(text, [Parts, step, start.IsAfter ? "startAfter" : "startWith"], JsonTextPatch.Quote(awaited), before: "color")
            : text;
    }

    /// <summary>Gives the parts into which the things of a part could burst.</summary>
    public static IReadOnlyList<string> FindPossibleTargets(IReadOnlyList<EffectPart> parts, string id)
    {
        int index = FindIndex(parts, id);
        return parts[index] is not FlyingPart flying
            ? []
            : [.. parts
                .Where(other => other.Id != id && other is not RibbonPart)
                .Where(other => !MakesCircle(parts, index, flying with { BurstInto = [.. flying.BurstInto ?? [], other.Id] }))
                .Select(other => other.Id)];
    }

    /// <summary>Lets the things of a part burst into another part, or no longer. That part then gets a certain size and an end.</summary>
    public static string SetTarget(string text, string id, string target, bool isTarget)
    {
        string step = FindStep(text, id);
        IReadOnlyList<string> targets = (FindPart(Parse(text), id)["burstInto"] is JsonNode list) ? [.. ReadNames(list)] : [];

        if (isTarget == targets.Contains(target))
        {
            return text;
        }

        if (!isTarget)
        {
            string[] left = [.. targets.Where(other => other != target)];
            return left.Length > 0
                ? JsonTextPatch.Set(text, [Parts, step, "burstInto"], WriteNames(left))
                : RemoveValue(text, id, "burstInto");
        }

        text = LimitForBursts(FreeFrom(text, [target], keepsTargets: true), target);
        return JsonTextPatch.Set(text, [Parts, step, "burstInto"], WriteNames([.. targets, target]));
    }

    /// <summary>Gives the parts that a ribbon could be behind.</summary>
    public static IReadOnlyList<string> FindPossibleCarriers(IReadOnlyList<EffectPart> parts, string ribbonId)
    {
        return [.. parts
            .OfType<FlyingPart>()
            .Where(part => !parts.OfType<RibbonPart>().Any(ribbon => ribbon.Id != ribbonId && ribbon.Behind == part.Id))
            .Select(part => part.Id)];
    }

    /// <summary>Puts a ribbon behind the things of a part, or behind the effect itself.</summary>
    public static string SetCarrier(string text, string ribbonId, string? carrier)
    {
        string step = FindStep(text, ribbonId);

        if (carrier is null)
        {
            return JsonTextPatch.Remove(text, Parts, step, "behind");
        }

        // It begins with each thing, so neither it nor anything else can wait.
        text = FreeFrom(text, [ribbonId]);

        foreach (string name in (string[])["start", "startWith", "startAfter"])
        {
            text = JsonTextPatch.Remove(text, Parts, step, name);
        }

        return JsonTextPatch.Set(text, [Parts, step, "behind"], JsonTextPatch.Quote(carrier), before: "color");
    }

    /// <summary>Gives how the things of a part come.</summary>
    public static PartFlow GetFlow(FlyingPart part)
    {
        return (part.PerSecond, part.Seconds) switch
        {
            (null, null) => PartFlow.AllAtOnce,
            (null, _) => PartFlow.OneAfterTheOther,
            (_, null) => PartFlow.StreamUntilTheEnd,
            _ => PartFlow.StreamForAWhile,
        };
    }

    /// <summary>
    /// Lets the things of a part come in another way, about as many as before. A part that begins at the end of the effect gets a stream for a
    /// while instead of one until the end, because nobody ends the effect a second time. The pieces of a figure stay as they are, because they
    /// are all there at once.
    /// </summary>
    public static string SetFlow(string text, string id, PartFlow flow)
    {
        const float UsualSeconds = 1f;
        IReadOnlyList<EffectPart> parts = Read(text).Parts!;
        FlyingPart part = (FlyingPart)parts.First(other => other.Id == id);

        if (part is PiecesPart { Form: PieceForm.Own })
        {
            return text;
        }

        flow = flow == PartFlow.StreamUntilTheEnd && BeginsAtTheEnd(parts, part) ? PartFlow.StreamForAWhile : flow;
        string step = FindStep(text, id);
        float seconds = part.Seconds ?? UsualSeconds;
        bool isStream = flow is PartFlow.StreamForAWhile or PartFlow.StreamUntilTheEnd;

        if (isStream && part.Count is Amount count)
        {
            text = ReplaceValue(text, id, "count", "perSecond", ScaleWhole(count, 1f / seconds));
        }
        else if (!isStream && part.PerSecond is Amount perSecond)
        {
            // A certain number has no curve.
            text = ReplaceValue(text, id, "perSecond", "count", ScaleWhole(perSecond with { Curve = null }, seconds));
        }

        return flow is PartFlow.AllAtOnce or PartFlow.StreamUntilTheEnd
            ? Tidy(RemoveStyleValue(JsonTextPatch.Remove(text, Parts, step, "seconds"), $"{id}.seconds"))
            : JsonTextPatch.Set(text, [Parts, step, "seconds"], EffectEdits.Write(seconds), before: "life");
    }

    /// <summary>Tells whether a part begins when the game ends the effect.</summary>
    private static bool BeginsAtTheEnd(IReadOnlyList<EffectPart> parts, EffectPart part)
    {
        return parts.FirstOrDefault(other => other.Id == part.StartAfter) is EffectPart awaited
            && float.IsInfinity(EffectTimes.GetLength(awaited));
    }

    /// <summary>Adds a value with a useful beginning, and everything that it needs. A color gets a name of its own.</summary>
    public static string AddValue(string text, string id, string name)
    {
        string step = FindStep(text, id);

        // Colors come first, because the others are only right with them.
        foreach (string needed in PartValues.FindNeeded(FindPart(Parse(text), id), name).OrderByDescending(PartValues.IsColor))
        {
            if (PartValues.IsColor(needed))
            {
                text = AddColor(text, id, needed);
            }
            else
            {
                text = JsonTextPatch.Set(text, [Parts, step, needed], PartValues.GetStart(FindPart(Parse(text), id), needed));
            }
        }

        return text;
    }

    /// <summary>Takes a value away with everything that belongs to it, also from controls and other styles.</summary>
    public static string RemoveValue(string text, string id, string name)
    {
        string step = FindStep(text, id);

        foreach (string lost in PartValues.FindLost(FindPart(Parse(text), id), name))
        {
            text = RemoveStyleValue(JsonTextPatch.Remove(text, Parts, step, lost), $"{id}.{lost}");
        }

        return Tidy(text);
    }

    /// <summary>Sets a value that is a text or a switch. Another form loses what only the old one had.</summary>
    public static string SetValue(string text, string id, string name, string json)
    {
        const string SizeOfSmallPieces = "0.15";
        const string SecondsOfLook = "1.5";
        string step = FindStep(text, id);

        if (name == "form")
        {
            JsonObject before = FindPart(Parse(text), id);
            bool brokeFigure = PartValues.BreaksFigure(before);

            // A figure breaks at once, into pieces as large as they were in it.
            text = json == JsonTextPatch.Quote(PartValues.OwnPieces) ? SetFlow(text, id, PartFlow.AllAtOnce) : text;
            text = JsonTextPatch.Set(text, [Parts, step, name], json);
            JsonObject part = FindPart(Parse(text), id);

            if (PartValues.BreaksFigure(part) != brokeFigure)
            {
                text = RemoveStyleValue(JsonTextPatch.Set(text, [Parts, step, "size"], brokeFigure ? SizeOfSmallPieces : "1"), $"{id}.size");
            }

            if (PartValues.NeedsEnd(part) && part["seconds"] is null)
            {
                text = JsonTextPatch.Set(text, [Parts, step, "seconds"], SecondsOfLook);
            }

            foreach (string unfit in PartValues.FindUnfit(part, PartValues.GetText(part, "form")!).ToArray())
            {
                text = RemoveValue(text, id, unfit);
            }

            return text;
        }

        return JsonTextPatch.Set(text, [Parts, step, name], json);
    }

    /// <summary>Gives a value a color of its own. It begins like the one before, or like what the value usually is.</summary>
    public static string AddColor(string text, string id, string name)
    {
        JsonObject file = Parse(text);
        JsonObject part = FindPart(file, id);
        string? before = PartValues.GetText(part, name);
        string color = before is null ? FindFirstColor(file, part, name) : file[Colors]![before]!.GetValue<string>();
        string wanted = before ?? (name == "color" ? id : name[..^"Color".Length]);
        string colorName = CreateId(wanted, FindColorNames(file), "color");
        text = JsonTextPatch.Set(text, [Colors, colorName], JsonTextPatch.Quote(color));
        return SetColor(text, id, name, colorName);
    }

    /// <summary>Lets a value use a color that has a name already. A color that nothing uses any more is removed.</summary>
    public static string SetColor(string text, string id, string name, string color)
    {
        return Tidy(JsonTextPatch.Set(text, [Parts, FindStep(text, id), name], JsonTextPatch.Quote(color)));
    }

    /// <summary>Gives a color another name, also where it is used.</summary>
    public static string RenameColor(string text, string color, string name)
    {
        EffectFile file = Read(text);
        string newName = CreateId(name, file.Colors.Keys.Where(other => other != color), "color");

        if (newName == color)
        {
            return text;
        }

        Dictionary<string, string> values = file.FindColorNames()
            .Where(use => use.Color == color)
            .ToDictionary(use => use.Path.Replace("[", "/[", StringComparison.Ordinal).Replace('.', '/'), _ => JsonTextPatch.Quote(newName));
        return JsonTextPatch.Rename(JsonTextPatch.SetAll(text, values), [Colors, color], newName);
    }

    /// <summary>Adds a simple control for one number.</summary>
    /// <param name="text">The file.</param>
    /// <param name="name">What people read.</param>
    /// <param name="about">What it does, in one sentence.</param>
    /// <param name="place">The number, such as smoke.count.</param>
    public static string AddControl(string text, string name, string about, string place)
    {
        const string ControlGap = "\n    ";
        string control = $"{{ \"name\": {JsonTextPatch.Quote(name)}, \"about\": {JsonTextPatch.Quote(about)}, "
            + $"\"{Changes}\": {WriteNames([place])} }}";
        text = JsonTextPatch.Find(text, Controls) is null
            ? JsonTextPatch.Set(text, [Controls], "[]", FindFirst(text, ["curves", Styles, Parts, .. EffectText.AllGroups]))
            : text;
        return JsonTextPatch.AddToList(text, [Controls], control, ControlGap);
    }

    public static string RemoveControl(string text, int control)
    {
        return Tidy(JsonTextPatch.Remove(text, Controls, Step(control)));
    }

    /// <summary>Sets the name of a control, or the sentence about it.</summary>
    public static string SetControlText(string text, int control, string name, string value)
    {
        return JsonTextPatch.Set(text, [Controls, Step(control), name], JsonTextPatch.Quote(value));
    }

    /// <summary>Sets how far a control goes. It can go to twice the usual without this value.</summary>
    public static string SetControlMost(string text, int control, float most)
    {
        string step = Step(control);
        EffectControl before = Read(text).Controls![control];
        text = JsonTextPatch.Set(text, [Controls, step, "most"], EffectEdits.Write(most), before: Changes);
        return before.Value > most ? EffectEdits.SetControl(text, control, most) : text;
    }

    /// <summary>Lets a control change a number, or no longer. A control without any number is removed.</summary>
    public static string SetChange(string text, int control, string place, bool isChanged)
    {
        string[] places = [.. Read(text).Controls![control].Changes];

        if (isChanged == places.Contains(place))
        {
            return text;
        }

        string[] wanted = isChanged ? [.. places, place] : [.. places.Where(other => other != place)];
        return Tidy(JsonTextPatch.Set(text, [Controls, Step(control), Changes], WriteNames(wanted)));
    }

    /// <summary>Sets one of the lists of names at the beginning of the file, such as the tags.</summary>
    public static string SetNames(string text, string name, IEnumerable<string> names)
    {
        return JsonTextPatch.Set(text, [name], WriteNames([.. names]));
    }

    /// <summary>Removes what nothing uses any more: colors, changes of controls that lead nowhere, and values of styles without a part.</summary>
    private static string Tidy(string text)
    {
        JsonObject file = Parse(text);

        foreach ((int control, int change, string place) in FindChanges(file).Reverse())
        {
            if (EffectText.FindPlace(file, place) is not EffectPlace found || found.Group[found.Name] is null)
            {
                text = JsonTextPatch.Remove(text, Controls, Step(control), Changes, Step(change));
            }
        }

        foreach ((string style, string place, _) in FindStyleValues(file))
        {
            if (EffectText.FindPlace(file, place) is null)
            {
                text = JsonTextPatch.Remove(text, Styles, style, place);
            }
        }

        return TidyColors(TidyGroups(text));
    }

    private static string TidyGroups(string text)
    {
        JsonObject file = Parse(text);
        JsonArray controls = file[Controls] as JsonArray ?? [];

        for (int index = controls.Count - 1; index >= 0; index--)
        {
            if (controls[index]![Changes]!.AsArray().Count == 0)
            {
                text = JsonTextPatch.Remove(text, Controls, Step(index));
            }
        }

        foreach ((string style, JsonNode? values) in file[Styles] as JsonObject ?? [])
        {
            if (values!.AsObject().Count == 0)
            {
                text = JsonTextPatch.Remove(text, Styles, style);
            }
        }

        file = Parse(text);
        text = file[Controls] is JsonArray { Count: 0 } ? JsonTextPatch.Remove(text, Controls) : text;
        return file[Styles] is JsonObject { Count: 0 } ? JsonTextPatch.Remove(text, Styles) : text;
    }

    private static string TidyColors(string text)
    {
        EffectFile file = Read(text);
        HashSet<string> used = [.. file.FindColorNames().Select(use => use.Color)];

        foreach (string color in file.Colors.Keys.Where(color => !used.Contains(color)))
        {
            text = JsonTextPatch.Remove(text, Colors, color);
        }

        return text;
    }

    /// <summary>Lets nothing refer to some parts any more. What waited for them begins when it did before.</summary>
    /// <param name="text">The file.</param>
    /// <param name="ids">The ids of the parts.</param>
    /// <param name="keepsTargets">Whether things still burst into them.</param>
    private static string FreeFrom(string text, IReadOnlyCollection<string> ids, bool keepsTargets = false)
    {
        IReadOnlyList<EffectPart> parts = Read(text).Parts!;
        float[] begins = EffectTimes.FindEarliestBegins(parts);

        for (int index = 0; index < parts.Count; index++)
        {
            EffectPart part = parts[index];
            string step = Step(index);

            if (ids.Contains(part.StartWith ?? part.StartAfter ?? ""))
            {
                text = JsonTextPatch.Remove(text, Parts, step, part.StartWith is null ? "startAfter" : "startWith");
                text = BeginAt(text, step, part, begins[index]);
            }

            if (keepsTargets || part is not FlyingPart { BurstInto: { } targets } || !targets.Any(ids.Contains))
            {
                continue;
            }

            string[] left = [.. targets.Where(target => !ids.Contains(target))];
            text = left.Length > 0 ? JsonTextPatch.Set(text, [Parts, step, "burstInto"], WriteNames(left)) : RemoveValue(text, part.Id, "burstInto");
        }

        return FreeTargets(text, parts, begins, ids);
    }

    /// <summary>What burst out of a removed part now begins by itself, when it would have at the earliest.</summary>
    private static string FreeTargets(string text, IReadOnlyList<EffectPart> parts, float[] begins, IReadOnlyCollection<string> ids)
    {
        IReadOnlyList<EffectPart> left = [.. parts.Where(part => !ids.Contains(part.Id))];

        for (int index = 0; index < parts.Count; index++)
        {
            string id = parts[index].Id;

            if (!ids.Contains(id) && EffectTimes.IsBurstTarget(parts, id) && !EffectTimes.IsBurstTarget(left, id))
            {
                text = BeginAt(text, Step(index), parts[index], begins[index]);
            }
        }

        return text;
    }

    /// <summary>Lets a part begin at a moment of the effect. One that only the game can bring keeps its own wait.</summary>
    private static string BeginAt(string text, string step, EffectPart part, float moment)
    {
        const float NoTime = 0.001f;
        Amount start = part.Start ?? default;

        if (float.IsInfinity(moment))
        {
            return text;
        }

        Amount wanted = new(moment, moment + start.To - start.From);
        return wanted.To < NoTime
            ? JsonTextPatch.Remove(text, Parts, step, "start")
            : JsonTextPatch.Set(text, [Parts, step, "start"], EffectEdits.Write(wanted), before: "color");
    }

    /// <summary>A part into which others burst has a certain number of things, ends by itself and waits for nothing.</summary>
    private static string LimitForBursts(string text, string id)
    {
        const string ShortTime = "0.5";
        string step = FindStep(text, id);
        EffectPart part = Read(text).Parts!.First(other => other.Id == id);
        text = JsonTextPatch.Remove(text, Parts, step, "startWith");
        text = JsonTextPatch.Remove(text, Parts, step, "startAfter");

        // The wait was counted from the beginning of the effect. Now it would come after the burst.
        text = JsonTextPatch.Remove(text, Parts, step, "start");
        text = RemoveStyleValue(text, $"{id}.start");
        text = part switch
        {
            FlyingPart => SetFlow(text, id, PartFlow.AllAtOnce),
            SoundPart { RepeatAfter: not null } => RemoveValue(text, id, "repeatAfter"),
            _ when float.IsInfinity(EffectTimes.GetLength(part)) => JsonTextPatch.Set(text, [Parts, step, "seconds"], ShortTime),
            _ => text,
        };
        return Tidy(text);
    }

    private static string AddPart(string text, JsonObject part)
    {
        return JsonTextPatch.AddToList(text, [Parts], PartText.Write(part), PartText.Gap);
    }

    /// <summary>Lets controls and styles change a copy as they change the original.</summary>
    private static string CopyPlaces(string text, JsonObject file, string id, string newId)
    {
        foreach ((int control, _, string place) in FindChanges(file).Where(change => IsOf(change.Place, id)))
        {
            text = JsonTextPatch.AddToList(text, [Controls, Step(control), Changes], JsonTextPatch.Quote(MovePlace(place, newId)));
        }

        foreach ((string style, string place, JsonNode value) in FindStyleValues(file).Where(value => IsOf(value.Place, id)))
        {
            text = JsonTextPatch.Set(text, [Styles, style, MovePlace(place, newId)], PartText.WriteValue(value));
        }

        return text;
    }

    /// <summary>Gives a value of a part another name and another number, also where controls change it.</summary>
    private static string ReplaceValue(string text, string id, string name, string newName, Amount amount)
    {
        JsonObject file = Parse(text);
        string step = FindStep(text, id);
        text = JsonTextPatch.Rename(text, [Parts, step, name], newName);
        text = JsonTextPatch.Set(text, [Parts, step, newName], EffectEdits.Write(amount));

        foreach ((int control, int change, string place) in FindChanges(file).Where(change => change.Place == $"{id}.{name}"))
        {
            text = JsonTextPatch.Set(text, [Controls, Step(control), Changes, Step(change)], JsonTextPatch.Quote($"{id}.{newName}"));
        }

        return RemoveStyleValue(text, $"{id}.{name}");
    }

    private static Amount ScaleWhole(Amount amount, float factor)
    {
        const float Most = 1000f;
        return new Amount(Scale(amount.From), Scale(amount.To), amount.Curve);

        float Scale(float number)
        {
            return Math.Clamp(MathF.Round(number * factor), 1f, Most);
        }
    }

    private static string RemoveStyleValue(string text, string place)
    {
        foreach ((string style, string found, _) in FindStyleValues(Parse(text)))
        {
            text = found == place ? JsonTextPatch.Remove(text, Styles, style, place) : text;
        }

        return text;
    }

    /// <summary>Gives with which color a value begins that had none.</summary>
    private static string FindFirstColor(JsonObject file, JsonObject part, string name)
    {
        const string Fire = "#ff5210";
        const string HotFire = "#ffd070";
        const string White = "#ffffff";

        return name switch
        {
            "glowColor" => Fire,
            "hotColor" when PartValues.GetText(part, EffectPart.KindName) == "puffs" => HotFire,
            "hotColor" => White,
            _ when PartValues.GetText(part, "color") is string color => Shade(file[Colors]![color]!, name == "endColor" ? 0.4f : 0.7f),
            _ => White,
        };
    }

    private static string Shade(JsonNode color, float share)
    {
        Color bright = color.Deserialize(EffectsJson.Default.Color);
        Color dark = new(bright.Red * share, bright.Green * share, bright.Blue * share, bright.Alpha);
        return JsonSerializer.SerializeToNode(dark, EffectsJson.Default.Color)!.GetValue<string>();
    }

    /// <summary>Adds an empty group in front of the first of some others when the file does not have it yet.</summary>
    internal static string EnsureGroup(string text, string name, params string[] next)
    {
        return JsonTextPatch.Find(text, name) is null ? JsonTextPatch.Set(text, [name], "{}", FindFirst(text, next)) : text;
    }

    private static string? FindFirst(string text, IEnumerable<string> names)
    {
        return names.FirstOrDefault(name => JsonTextPatch.Find(text, name) is not null);
    }

    private static bool HasNoRibbon(IReadOnlyList<EffectPart> parts, string id)
    {
        return !parts.OfType<RibbonPart>().Any(ribbon => ribbon.Behind == id);
    }

    private static bool MakesCircle(IReadOnlyList<EffectPart> parts, int index, EffectPart changed)
    {
        EffectPart[] tried = [.. parts];
        tried[index] = changed;
        return EffectTimes.Sort(tried).Count < tried.Length;
    }

    private static IReadOnlyList<(int Control, int Change, string Place)> FindChanges(JsonObject file)
    {
        return [.. (file[Controls] as JsonArray ?? [])
            .SelectMany((control, index) => ReadNames(control![Changes]).Select((place, change) => (index, change, place)))];
    }

    private static IReadOnlyList<(string Style, string Place, JsonNode Value)> FindStyleValues(JsonObject file)
    {
        return [.. (file[Styles] as JsonObject ?? []).SelectMany(style => style.Value!.AsObject().Select(value => (style.Key, value.Key, value.Value!)))];
    }

    private static bool IsOf(string place, string id)
    {
        return place.StartsWith($"{id}.", StringComparison.Ordinal);
    }

    private static string MovePlace(string place, string id)
    {
        return id + place[place.IndexOf('.')..];
    }

    private static IEnumerable<string> FindColorNames(JsonObject file)
    {
        return file[Colors]!.AsObject().Select(color => color.Key);
    }

    private static IEnumerable<string> ReadNames(JsonNode? list)
    {
        return (list as JsonArray ?? []).Select(name => name!.GetValue<string>());
    }

    private static string WriteNames(IReadOnlyList<string> names)
    {
        return $"[{string.Join(", ", names.Select(JsonTextPatch.Quote))}]";
    }

    private static string GetId(JsonNode part)
    {
        return part["id"]!.GetValue<string>();
    }

    private static JsonObject FindPart(JsonObject file, string id)
    {
        return file[Parts]!.AsArray().First(part => GetId(part!) == id)!.AsObject();
    }

    private static int FindIndex(IReadOnlyList<EffectPart> parts, string id)
    {
        return Enumerable.Range(0, parts.Count).First(index => parts[index].Id == id);
    }

    private static string FindStep(string text, string id)
    {
        return Step(FindIndex(Read(text).Parts!, id));
    }

    private static string Step(int index)
    {
        return $"[{index}]";
    }

    private static JsonObject Parse(string text)
    {
        return EffectText.Parse(Encoding.UTF8.GetBytes(text));
    }

    private static EffectFile Read(string text)
    {
        return EffectText.ReadAsWritten(Encoding.UTF8.GetBytes(text));
    }
}
