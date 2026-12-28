// 261228_code
// 261228_documentation
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Shvlchck.Effects;

/// <summary>Parts of one effect that belong together, with the colors and curves that they need, on their way into another effect.</summary>
/// <param name="Parts">The parts. The first one is the one that somebody chose.</param>
/// <param name="Colors">The colors by name, as they are written.</param>
/// <param name="Curves">The curves that only this effect has.</param>
internal sealed record PartSet(IReadOnlyList<JsonObject> Parts, IReadOnlyDictionary<string, string> Colors, IReadOnlyDictionary<string, JsonNode> Curves)
{
    /// <summary>Takes a part with the bands behind it and everything that bursts out of it, as it is seen in a style.</summary>
    /// <param name="text">The file of the other effect.</param>
    /// <param name="style">The style of the effect that gets them.</param>
    /// <param name="id">The part, or null for all of them.</param>
    public static PartSet Take(string text, ArtStyleName style, string? id = null)
    {
        JsonObject file = EffectText.AdjustJson(Encoding.UTF8.GetBytes(text), style);
        EffectFile typed = file.Deserialize(EffectsJson.Default.EffectFile)!;
        IReadOnlyList<EffectPart> parts = typed.Parts ?? [];
        List<string> wanted = id is null ? [.. parts.Select(part => part.Id)] : FindTogether(parts, id);
        float[] begins = EffectTimes.FindEarliestBegins(parts);
        List<JsonObject> taken = [];

        foreach (string name in wanted)
        {
            int index = Enumerable.Range(0, parts.Count).First(place => parts[place].Id == name);
            JsonObject part = file["parts"]![index]!.DeepClone().AsObject();
            Free(part, parts[index], wanted, begins[index]);
            taken.Add(part);
        }

        HashSet<string> colors = [.. parts.Where(part => wanted.Contains(part.Id)).SelectMany(part => part.GetColorNames()).Select(use => use.Color ?? "")];
        HashSet<string> curves = [.. parts.Where(part => wanted.Contains(part.Id)).SelectMany(part => part.GetCurvedAmounts()).Select(use => use.Amount?.Curve ?? "")];
        return new PartSet(
            taken,
            file["colors"]!.AsObject().Where(color => colors.Contains(color.Key)).ToDictionary(color => color.Key, color => color.Value!.GetValue<string>()),
            (file["curves"] as JsonObject ?? []).Where(curve => curves.Contains(curve.Key)).ToDictionary(curve => curve.Key, curve => curve.Value!.DeepClone()));
    }

    /// <summary>Gives every part, color and curve a name that is free in another effect. What is the same there already is used again.</summary>
    public PartSet FitInto(JsonObject target)
    {
        JsonObject targetColors = target["colors"]!.AsObject();
        JsonObject targetCurves = target["curves"] as JsonObject ?? [];
        Dictionary<string, string> colorNames = [];
        Dictionary<string, string> curveNames = [];
        Dictionary<string, string> ids = [];
        List<string> takenIds = [.. target["parts"]!.AsArray().Select(part => part!["id"]!.GetValue<string>())];

        foreach ((string name, string color) in Colors)
        {
            bool isSame = targetColors[name]?.GetValue<string>().Equals(color, StringComparison.OrdinalIgnoreCase) ?? false;
            colorNames[name] = isSame ? name : PartEdits.CreateId(name, targetColors.Select(other => other.Key).Concat(colorNames.Values), "color");
        }

        foreach ((string name, JsonNode curve) in Curves)
        {
            curveNames[name] = JsonNode.DeepEquals(targetCurves[name], curve)
                ? name
                : PartEdits.CreateId(name, targetCurves.Select(other => other.Key).Concat(curveNames.Values).Concat(LibraryValues.UsualCurves.Keys), "curve");
        }

        foreach (JsonObject part in Parts)
        {
            string id = part["id"]!.GetValue<string>();
            ids[id] = PartEdits.CreateId(id, takenIds.Concat(ids.Values));
        }

        return new PartSet(
            [.. Parts.Select(part => UseNames(part, ids, colorNames, curveNames))],
            Colors.Where(color => targetColors[colorNames[color.Key]] is null).ToDictionary(color => colorNames[color.Key], color => color.Value),
            Curves.Where(curve => targetCurves[curveNames[curve.Key]] is null).ToDictionary(curve => curveNames[curve.Key], curve => curve.Value));
    }

    /// <summary>Finds what belongs to a part: what bursts out of it, what bursts out of that, and the bands behind all of them.</summary>
    private static List<string> FindTogether(IReadOnlyList<EffectPart> parts, string id)
    {
        List<string> together = [id];

        for (int index = 0; index < together.Count; index++)
        {
            EffectPart part = parts.First(other => other.Id == together[index]);
            IEnumerable<string> more = ((part as FlyingPart)?.BurstInto ?? [])
                .Concat(parts.OfType<RibbonPart>().Where(ribbon => ribbon.Behind == part.Id).Select(ribbon => ribbon.Id));
            together.AddRange(more.Where(other => !together.Contains(other)));
        }

        return together;
    }

    /// <summary>Lets a part no longer wait for parts that stay behind. It begins at the same moment without them.</summary>
    private static void Free(JsonObject json, EffectPart part, List<string> together, float begin)
    {
        if (part is RibbonPart { Behind: string behind } && !together.Contains(behind))
        {
            json.Remove("behind");
        }

        if ((part.StartWith ?? part.StartAfter) is string awaited && !together.Contains(awaited))
        {
            json.Remove("startWith");
            json.Remove("startAfter");

            if (float.IsFinite(begin))
            {
                json["start"] = JsonValue.Create(begin);
            }
        }
    }

    private static JsonObject UseNames(
        JsonObject original, Dictionary<string, string> ids, Dictionary<string, string> colors, Dictionary<string, string> curves)
    {
        JsonObject part = original.DeepClone().AsObject();
        EffectPart typed = part.Deserialize(EffectsJson.Default.EffectPart)!;

        foreach (string name in (string[])["id", "startWith", "startAfter", "behind"])
        {
            Replace(part, name, ids);
        }

        if (part["burstInto"] is JsonArray targets)
        {
            part["burstInto"] = new JsonArray([.. targets.Select(target => (JsonNode)ids[target!.GetValue<string>()])]);
        }

        foreach ((string name, _) in typed.GetColorNames())
        {
            Replace(part, name, colors);
        }

        foreach ((string name, _) in typed.GetCurvedAmounts())
        {
            if (part[name] is JsonArray { Count: > 0 } list && list[0]!.GetValueKind() == JsonValueKind.String)
            {
                list[0] = curves.GetValueOrDefault(list[0]!.GetValue<string>(), list[0]!.GetValue<string>());
            }
            else if (part[name]?.GetValueKind() == JsonValueKind.String)
            {
                Replace(part, name, curves);
            }
        }

        return part;
    }

    private static void Replace(JsonObject part, string name, Dictionary<string, string> names)
    {
        if (part[name]?.GetValue<string>() is string before && names.TryGetValue(before, out string? after))
        {
            part[name] = after;
        }
    }
}
