// 270101_code
// 270101_documentation
using System.Text.Json;

namespace Shvlchck.Core.Data;

/// <summary>Reads the schemas that <see cref="SchemaWriter"/> writes, so that a tool can check a file without its C# type.</summary>
/// <remarks>It refuses schemas that use anything else, because it would otherwise skip a rule without saying so.</remarks>
internal static class SchemaReader
{
    /// <exception cref="FormatException">
    /// Thrown when the schema was not written by <see cref="SchemaWriter"/>.
    /// </exception>
    public static DataFileShape Read(ReadOnlyMemory<byte> schema)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(schema);
            return ReadFile(document.RootElement);
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new FormatException(exception.Message, exception);
        }
    }

    private static DataFileShape ReadFile(JsonElement root)
    {
        ThrowIfUnknownKeywords(root, "$schema", "title", "description", "type", "properties", "required", "additionalProperties");
        JsonElement versions = root.GetProperty("properties").GetProperty(DataFileShape.VersionProperty);
        bool isOnlyOne = versions.TryGetProperty("const", out JsonElement only);
        int version = (isOnlyOne ? only : versions.GetProperty("maximum")).GetInt32();
        string adviceForOlder = FindText(versions, SchemaWriter.AdviceForOlderKeyword) ?? DataFileOrigin.Engine.AdviceForOlder;
        return new DataFileShape(
            root.GetProperty("title").GetString()!, version, root.GetProperty("description").GetString()!, ReadGroup(root))
        {
            Origin = DataFileOrigin.Engine with { AdviceForOlder = adviceForOlder },
            OldestVersion = isOnlyOne ? version : versions.GetProperty("minimum").GetInt32(),
        };
    }

    private static DataShape ReadValue(JsonElement schema)
    {
        if (schema.TryGetProperty("enum", out JsonElement names))
        {
            ThrowIfUnknownKeywords(schema, "description", "enum");
            return new ChoiceShape(ReadNames(names));
        }

        if (schema.TryGetProperty(SchemaWriter.AmountKeyword, out JsonElement ways))
        {
            ThrowIfUnknownKeywords(schema, "description", SchemaWriter.AmountKeyword);
            return ReadAmount(ways);
        }

        if (schema.TryGetProperty(SchemaWriter.KindKeyword, out JsonElement kindName))
        {
            ThrowIfUnknownKeywords(schema, "description", SchemaWriter.KindKeyword, "oneOf");
            return ReadKinds(kindName.GetString()!, schema.GetProperty("oneOf"));
        }

        string? type = schema.GetProperty("type").GetString();

        switch (type)
        {
            case "string":
                ThrowIfUnknownKeywords(
                    schema,
                    "description",
                    "type",
                    "pattern",
                    "patternErrorMessage",
                    "format",
                    SchemaWriter.FileKeyword,
                    SchemaWriter.OtherFileKeyword,
                    SchemaWriter.SpokenKeyword,
                    SchemaWriter.VoiceKeyword);
                return new TextShape(
                    FindText(schema, "pattern"),
                    FindText(schema, "patternErrorMessage"),
                    FindText(schema, SchemaWriter.FileKeyword),
                    FindText(schema, "format"))
                {
                    OtherFileExtension = FindText(schema, SchemaWriter.OtherFileKeyword),
                    IsSpoken = HasMark(schema, SchemaWriter.SpokenKeyword),
                    IsVoiceName = HasMark(schema, SchemaWriter.VoiceKeyword),
                };

            case "integer" or "number":
                ThrowIfUnknownKeywords(schema, "description", "type", "minimum", "maximum");
                return new NumberShape(type == "integer", FindNumber(schema, "minimum"), FindNumber(schema, "maximum"));

            case "boolean":
                ThrowIfUnknownKeywords(schema, "description", "type");
                return new SwitchShape();

            case "array":
                ThrowIfUnknownKeywords(schema, "description", "type", "items");
                return new ListShape(ReadValue(schema.GetProperty("items")));

            case "object" when schema.TryGetProperty("properties", out _):
                ThrowIfUnknownKeywords(schema, "description", "type", "properties", "required", "additionalProperties");
                return ReadGroup(schema);

            case "object":
                ThrowIfUnknownKeywords(schema, "description", "type", "additionalProperties");
                return new NamedValuesShape(ReadValue(schema.GetProperty("additionalProperties")));

            default:
                throw new FormatException($"The type '{type}' is not supported.");
        }
    }

    /// <summary>The first way is always a plain number. An amount with curves has two ways more than one without.</summary>
    private static AmountShape ReadAmount(JsonElement ways)
    {
        const int WaysWithoutCurve = 2;
        return ReadValue(ways[0]) is NumberShape number
            ? new AmountShape(number, CanUseCurve: ways.GetArrayLength() > WaysWithoutCurve)
            : throw new FormatException($"'{SchemaWriter.AmountKeyword}' must begin with a number.");
    }

    private static KindsShape ReadKinds(string kindName, JsonElement groups)
    {
        Dictionary<string, GroupShape> kinds = [];

        foreach (JsonElement group in groups.EnumerateArray())
        {
            GroupShape values = (GroupShape)ReadValue(group);
            ChoiceShape kind = (ChoiceShape)values.Properties.First(property => property.Name == kindName).Shape;
            kinds.Add(kind.Names[0], values);
        }

        return new KindsShape(kindName, kinds);
    }

    private static GroupShape ReadGroup(JsonElement schema)
    {
        if (schema.GetProperty("additionalProperties").ValueKind != JsonValueKind.False)
        {
            throw new FormatException("'additionalProperties' must be false.");
        }

        IReadOnlyList<string> requiredNames = ReadNames(schema.GetProperty("required"));
        IEnumerable<DataProperty> properties =
            from property in schema.GetProperty("properties").EnumerateObject()
            where property.Name is not (DataFileShape.SchemaProperty or DataFileShape.VersionProperty)
            select new DataProperty(
                property.Name,
                property.Value.GetProperty("description").GetString()!,
                ReadValue(property.Value),
                requiredNames.Contains(property.Name));
        return new GroupShape([.. properties]);
    }

    private static IReadOnlyList<string> ReadNames(JsonElement names)
    {
        return [.. names.EnumerateArray().Select(name => name.GetString()!)];
    }

    private static string? FindText(JsonElement schema, string keyword)
    {
        return schema.TryGetProperty(keyword, out JsonElement text) ? text.GetString() : null;
    }

    private static bool HasMark(JsonElement schema, string keyword)
    {
        return schema.TryGetProperty(keyword, out JsonElement mark) && mark.GetBoolean();
    }

    private static double? FindNumber(JsonElement schema, string keyword)
    {
        return schema.TryGetProperty(keyword, out JsonElement number) ? number.GetDouble() : null;
    }

    private static void ThrowIfUnknownKeywords(JsonElement schema, params ReadOnlySpan<string> knownKeywords)
    {
        foreach (JsonProperty keyword in schema.EnumerateObject())
        {
            if (!knownKeywords.Contains(keyword.Name))
            {
                throw new FormatException($"The keyword '{keyword.Name}' is not supported.");
            }
        }
    }
}
