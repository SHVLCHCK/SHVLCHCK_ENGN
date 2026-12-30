// 261228_code
// 261228_documentation
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Shvlchck.Core.Data;

namespace Shvlchck.Effects;

/// <summary>Writes a new part the way the recipes of the library are written: short ones in one line, and long ones in a few.</summary>
internal static class PartText
{
    /// <summary>What stands in front of a part in the file.</summary>
    public const string Gap = "\n    ";

    private const string ValueGap = "\n      ";
    private const int MostLineLength = 142;

    public static string Write(JsonObject part)
    {
        string[] values = [.. part.Select(value => $"{JsonTextPatch.Quote(value.Key)}: {WriteValue(value.Value!)}")];
        string line = $"{{ {string.Join(", ", values)} }}";
        return line.Length + Gap.Length <= MostLineLength ? line : WriteLines(values);
    }

    /// <summary>Writes one value in one line.</summary>
    public static string WriteValue(JsonNode value)
    {
        return value switch
        {
            JsonArray list => $"[{string.Join(", ", list.Select(item => WriteValue(item!)))}]",
            JsonObject group => $"{{ {string.Join(", ", group.Select(item => $"{JsonTextPatch.Quote(item.Key)}: {WriteValue(item.Value!)}"))} }}",
            _ when value.GetValueKind() == JsonValueKind.String => JsonTextPatch.Quote(value.GetValue<string>()),
            _ when value.GetValueKind() == JsonValueKind.Number => WriteNumber(value),
            _ => value.ToJsonString(),
        };
    }

    /// <summary>A number that was multiplied has more digits than anybody wants to read.</summary>
    private static string WriteNumber(JsonNode value)
    {
        return EffectEdits.Write(float.Parse(value.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture));
    }

    private static string WriteLines(string[] values)
    {
        StringBuilder text = new("{");
        int length = MostLineLength;

        for (int index = 0; index < values.Length; index++)
        {
            string value = index < values.Length - 1 ? $"{values[index]}," : values[index];

            if (length + value.Length + 1 > MostLineLength)
            {
                text.Append(ValueGap).Append(value);
                length = ValueGap.Length + value.Length;
            }
            else
            {
                text.Append(' ').Append(value);
                length += value.Length + 1;
            }
        }

        return text.Append(Gap).Append('}').ToString();
    }
}
