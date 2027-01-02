// 270101_code
// 270101_documentation
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Shvlchck.Walk.Results;

/// <summary>What a game said about itself at one moment, as plain lines such as <c>player.x: 3.5</c>.</summary>
/// <param name="Values">The values by name, in the order of the game.</param>
internal sealed record StateNotes(IReadOnlyDictionary<string, string> Values)
{
    /// <summary>Numbers that are closer together than this count as the same.</summary>
    private const double SmallestDifference = 0.02;

    /// <summary>The settings of the player are the same everywhere, and would only make the files longer.</summary>
    private const string SettingsGroup = "settings";

    /// <summary>Writes down a state.</summary>
    /// <param name="state">The state as the game gives it.</param>
    public static StateNotes From(JsonNode state)
    {
        Dictionary<string, string> values = [];

        foreach ((string name, JsonNode? value) in state.AsObject())
        {
            if (name != SettingsGroup)
            {
                Add(values, name, value);
            }
        }

        return new StateNotes(values);
    }

    /// <summary>Finds what is different, and says it in words such as <c>mana is 5 instead of 3</c>.</summary>
    /// <param name="good">What the game said in the last good walk.</param>
    public IReadOnlyList<string> FindDifferences(StateNotes good)
    {
        List<string> differences = [];

        foreach (string name in good.Values.Keys.Union(Values.Keys))
        {
            string before = good.Values.GetValueOrDefault(name, "missing");
            string now = Values.GetValueOrDefault(name, "missing");

            if (!IsSame(before, now))
            {
                differences.Add($"{name} is {now} instead of {before}");
            }
        }

        return differences;
    }

    private static bool IsSame(string one, string other)
    {
        return one == other
            || (double.TryParse(one, CultureInfo.InvariantCulture, out double first)
                && double.TryParse(other, CultureInfo.InvariantCulture, out double second)
                && Math.Abs(first - second) < SmallestDifference);
    }

    private static void Add(Dictionary<string, string> values, string name, JsonNode? value)
    {
        switch (value)
        {
            case JsonObject group:
                foreach ((string part, JsonNode? inner) in group)
                {
                    Add(values, $"{name}.{part}", inner);
                }

                break;

            case JsonArray list:
                for (int index = 0; index < list.Count; index++)
                {
                    Add(values, $"{name}[{index}]", list[index]);
                }

                break;

            default:
                values[name] = Write(value);
                break;
        }
    }

    private static string Write(JsonNode? value)
    {
        return value?.GetValueKind() switch
        {
            null => "nothing",
            JsonValueKind.Number => Math.Round(value.GetValue<double>(), 2).ToString(CultureInfo.InvariantCulture),
            _ => value.ToString(),
        };
    }
}
