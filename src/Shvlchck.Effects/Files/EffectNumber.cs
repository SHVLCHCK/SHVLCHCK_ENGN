// 261229_code
// 261229_documentation
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.Effects;

/// <summary>One number of an effect with everything that an editor needs to show and change it.</summary>
/// <param name="Group">The way to its part or other group, such as <c>parts</c> and <c>[2]</c>.</param>
/// <param name="Id">The id of the part, or the name of the family, such as mood.</param>
/// <param name="Name">The name of the value in the file.</param>
/// <param name="About">What it does.</param>
/// <param name="Amount">What it is now. A plain number has no range and no curve.</param>
/// <param name="Shape">What it can be.</param>
internal sealed record EffectNumber(
    IReadOnlyList<string> Group, string Id, string Name, string About, Amount Amount, DataShape Shape)
{
    /// <summary>Gets the smallest number that is allowed.</summary>
    public float Least => (float)Limits.SmallestAllowed;

    /// <summary>Gets the largest number that is allowed.</summary>
    public float Most => (float)Limits.LargestAllowed;

    public bool IsWhole => Limits.IsWhole;

    /// <summary>Gets whether chance can choose it between two numbers.</summary>
    public bool CanBeRange => Shape is AmountShape;

    /// <summary>Gets whether it can change over time.</summary>
    public bool CanUseCurve => Shape is AmountShape { CanUseCurve: true };

    public string Place => $"{Id}.{Name}";

    /// <summary>Lists every number that a file has in its parts or its other family, in the order of the file.</summary>
    /// <param name="text">A file without mistakes.</param>
    /// <param name="style">The style whose values count. The controls change nothing here.</param>
    public static IReadOnlyList<EffectNumber> List(string text, ArtStyleName style)
    {
        JsonObject file = EffectText.ParseInStyle(Encoding.UTF8.GetBytes(text), style);
        List<EffectNumber> numbers = [];

        foreach ((IReadOnlyList<string> group, string id, JsonObject values) in FindGroups(file))
        {
            foreach ((string name, JsonNode? value) in values)
            {
                if (EffectText.FindPlace(file, $"{id}.{name}") is { Limits: not null } place && value is not null)
                {
                    numbers.Add(new EffectNumber(
                        group,
                        id,
                        name,
                        place.About,
                        value.Deserialize(EffectsJson.Default.Amount),
                        place.Property.Shape));
                }
            }
        }

        return numbers;
    }

    /// <summary>Gives when a part begins that begins at once. The file then says nothing about it, but somebody can still change it.</summary>
    /// <param name="index">The place of the part in the file.</param>
    /// <param name="id">Its id.</param>
    public static EffectNumber CreateStart(int index, string id)
    {
        // Every kind of part has this value.
        const string AnyKind = "particles";
        DataProperty start = EffectText.FindPartShape(AnyKind).Properties.First(property => property.Name == "start");
        return new EffectNumber(["parts", $"[{index}]"], id, start.Name, start.Description, default, start.Shape);
    }

    private NumberShape Limits => Shape as NumberShape ?? ((AmountShape)Shape).Number;

    private static IEnumerable<(IReadOnlyList<string> Group, string Id, JsonObject Values)> FindGroups(JsonObject file)
    {
        if (file["parts"] is JsonArray parts)
        {
            for (int index = 0; index < parts.Count; index++)
            {
                JsonObject part = parts[index]!.AsObject();
                yield return (["parts", $"[{index}]"], part["id"]!.GetValue<string>(), part);
            }
        }

        foreach (string name in EffectText.AllGroups)
        {
            if (file[name] is JsonObject group)
            {
                yield return ([name], name, group);
            }
        }
    }
}
