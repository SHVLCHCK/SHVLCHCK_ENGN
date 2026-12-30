// 261229_code
// 261229_documentation
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.Effects;

/// <summary>Works on the file of an effect while it is still JSON: finds its values by their place, and uses its controls and styles.</summary>
/// <remarks>
/// A control can change any number of any part. Here that needs no code for each value, and a kind of part that is added later works
/// by itself.
/// </remarks>
internal static class EffectText
{
    private const string PartsName = "parts";
    private const string IdName = "id";

    /// <summary>The families whose values are in one group instead of in parts.</summary>
    public static IReadOnlyList<string> SingleGroups { get; } = ["mood", "sky", "brightLight", "blur", "screen", "change", "water", "material", "wind", "grass", "weather", "slime", "jelly"];

    /// <summary>The group with the marks, which come together with a family and are none themselves.</summary>
    public const string MarksName = "marks";

    /// <summary>The group with the sound, which can come together with every family, or be alone.</summary>
    public const string SoundName = "sound";

    /// <summary>The groups that say where and how something is heard. They are only in files without anything to see.</summary>
    public static IReadOnlyList<string> SurroundingsGroups { get; } = ["room", "filter", "movement"];

    /// <summary>All groups with values of their own.</summary>
    public static IReadOnlyList<string> AllGroups { get; } = [.. SingleGroups, MarksName, SoundName, .. SurroundingsGroups];

    /// <summary>No part can have these names. Files from before a family existed can have a part with its name, so the newer ones are missing.</summary>
    public static IReadOnlyList<string> ForbiddenIds { get; } = ["mood", "sky", "brightLight", "blur"];

    /// <summary>Gives the effect as it is drawn in a style, with all of its controls used.</summary>
    /// <param name="contents">A file without mistakes.</param>
    /// <param name="style">The style in which it will be drawn.</param>
    public static EffectFile Adjust(byte[] contents, ArtStyleName style)
    {
        return AdjustJson(contents, style).Deserialize(EffectsJson.Default.EffectFile)!;
    }

    /// <summary>The same, still as JSON.</summary>
    public static JsonObject AdjustJson(byte[] contents, ArtStyleName style)
    {
        JsonObject file = ParseInStyle(contents, style);
        UseControls(file);
        return file;
    }

    /// <summary>Gives the file with the values of a style, before its controls change anything.</summary>
    public static JsonObject ParseInStyle(byte[] contents, ArtStyleName style)
    {
        JsonObject file = Parse(contents);
        UseStyle(file, JsonNamingPolicy.CamelCase.ConvertName(style.ToString()));
        return file;
    }

    /// <summary>Gives the effect as it is in its file, before its controls and styles change anything.</summary>
    public static EffectFile ReadAsWritten(byte[] contents)
    {
        return Parse(contents).Deserialize(EffectsJson.Default.EffectFile)!;
    }

    public static JsonObject Parse(byte[] contents)
    {
        return JsonNode.Parse(DataFileChecker.SkipByteOrderMark(contents))!.AsObject();
    }

    /// <summary>Finds a value by the id of its part and its name, such as smoke.count.</summary>
    /// <returns>Where it is, or null when there is no such part, or nothing with this name can be in it.</returns>
    public static EffectPlace? FindPlace(JsonObject file, string place)
    {
        string[] steps = place.Split('.');

        if (steps.Length != 2)
        {
            return null;
        }

        (JsonObject? group, DataShape? shape) = AllGroups.Contains(steps[0]) && file[steps[0]] is JsonObject single
            ? (single, FindShape(EffectFile.Format.Shape.Contents, steps[0]))
            : FindPart(file, steps[0]);
        DataProperty? property = (shape as GroupShape)?.Properties.FirstOrDefault(property => property.Name == steps[1]);
        return group is not null && property is not null ? new EffectPlace(group, property) : null;
    }

    private static (JsonObject? Part, DataShape? Shape) FindPart(JsonObject file, string id)
    {
        return file[PartsName] is JsonArray parts && parts.FirstOrDefault(part => part?[IdName]?.GetValue<string>() == id) is JsonObject found
            ? (found, FindPartShape(found[EffectPart.KindName]!.GetValue<string>()))
            : (null, null);
    }

    /// <summary>Gives everything that a kind of part can have.</summary>
    public static GroupShape FindPartShape(string kind)
    {
        ListShape list = (ListShape)FindShape(EffectFile.Format.Shape.Contents, PartsName)!;
        return ((KindsShape)list.Item).Kinds[kind];
    }

    private static DataShape? FindShape(GroupShape group, string name)
    {
        return group.Properties.FirstOrDefault(property => property.Name == name)?.Shape;
    }

    private static void UseStyle(JsonObject file, string style)
    {
        if (file["styles"]?[style] is not JsonObject values)
        {
            return;
        }

        foreach ((string place, JsonNode? value) in values)
        {
            if (FindPlace(file, place) is EffectPlace found)
            {
                found.Group[found.Name] = value!.DeepClone();
            }
        }
    }

    private static void UseControls(JsonObject file)
    {
        if (file["controls"] is not JsonArray controls)
        {
            return;
        }

        foreach (JsonNode? control in controls)
        {
            double factor = control!["value"]?.GetValue<double>() ?? 1;

            foreach (JsonNode? change in control["changes"]!.AsArray())
            {
                if (factor != 1 && FindPlace(file, change!.GetValue<string>()) is EffectPlace place)
                {
                    place.Multiply(factor);
                }
            }
        }
    }
}

/// <summary>A value in the file of an effect.</summary>
/// <param name="Group">The part or other group that has it.</param>
/// <param name="Property">What the file can say there.</param>
internal sealed record EffectPlace(JsonObject Group, DataProperty Property)
{
    public string Name => Property.Name;

    public string About => Property.Description;

    /// <summary>Gets what a number must be here, or null when this is no number.</summary>
    public NumberShape? Limits => Property.Shape switch
    {
        AmountShape amount => amount.Number,
        NumberShape number => number,
        _ => null,
    };

    /// <summary>Gets whether a control would change something here: the file has the value, and it is not 0.</summary>
    public bool CanBeMultiplied => Limits is not null && Group[Name] is JsonNode value && HasNumber(value);

    /// <summary>Multiplies the number, both ends of the range, or the height of the curve. It stays inside the limits of the value.</summary>
    public void Multiply(double factor)
    {
        if (Limits is not NumberShape limits || Group[Name] is not JsonNode value)
        {
            return;
        }

        Group[Name] = value switch
        {
            JsonArray list => new JsonArray([.. list.Select(item => MultiplyItem(item!, factor, limits))]),
            _ when value.GetValueKind() == JsonValueKind.String => new JsonArray(value.DeepClone(), MultiplyNumber(1, factor, limits)),
            _ => MultiplyItem(value, factor, limits),
        };
    }

    private static bool HasNumber(JsonNode value)
    {
        return value switch
        {
            JsonArray list => list.Any(item => HasNumber(item!)),
            _ => value.GetValueKind() == JsonValueKind.Number && value.GetValue<double>() != 0
                || value.GetValueKind() == JsonValueKind.String && value.Parent is not JsonArray,
        };
    }

    private static JsonNode MultiplyItem(JsonNode item, double factor, NumberShape limits)
    {
        return item.GetValueKind() == JsonValueKind.Number ? MultiplyNumber(item.GetValue<double>(), factor, limits) : item.DeepClone();
    }

    private static JsonValue MultiplyNumber(double number, double factor, NumberShape limits)
    {
        double result = Math.Clamp(number * factor, limits.SmallestAllowed, limits.LargestAllowed);
        return JsonValue.Create(limits.IsWhole ? Math.Round(result) : result);
    }
}
