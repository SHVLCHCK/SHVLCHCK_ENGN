// 261228_code
// 261228_documentation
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
/// <param name="Least">The smallest number that is allowed.</param>
/// <param name="Most">The largest number that is allowed.</param>
internal sealed record EffectNumber(
    IReadOnlyList<string> Group, string Id, string Name, string About, Amount Amount, float Least, float Most)
{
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
                if (EffectText.FindPlace(file, $"{id}.{name}") is { Limits: NumberShape limits } place && value is not null)
                {
                    numbers.Add(new EffectNumber(
                        group,
                        id,
                        name,
                        place.About,
                        value.Deserialize(EffectsJson.Default.Amount),
                        (float)limits.SmallestAllowed,
                        (float)limits.LargestAllowed));
                }
            }
        }

        return numbers;
    }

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

        foreach (string name in EffectText.SingleGroups)
        {
            if (file[name] is JsonObject group)
            {
                yield return ([name], name, group);
            }
        }
    }
}
