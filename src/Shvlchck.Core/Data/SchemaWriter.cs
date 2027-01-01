// 270101_code
// 270101_documentation
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Shvlchck.Core.Data;

/// <summary>Writes the JSON schema for a kind of data file. Code editors and the check command use it.</summary>
internal static class SchemaWriter
{
    /// <summary>The keyword of our own that says which kind of file a text names.</summary>
    public const string FileKeyword = "x-dataFile";

    /// <summary>Another kind of data file that the text can name instead.</summary>
    public const string OtherFileKeyword = "x-otherDataFile";

    /// <summary>The keyword of our own that says that a voice speaks a text.</summary>
    public const string SpokenKeyword = "x-spoken";

    /// <summary>The keyword of our own that says that a text names a voice.</summary>
    public const string VoiceKeyword = "x-voice";

    /// <summary>The keyword of our own that says which value names the kind of a group.</summary>
    public const string KindKeyword = "x-kind";

    /// <summary>An ordinary keyword of schemas, which the engine uses only for an <see cref="Amount"/>.</summary>
    public const string AmountKeyword = "anyOf";

    /// <summary>An ordinary keyword of schemas, which the engine uses only for what to do with a file of an older version.</summary>
    public const string AdviceForOlderKeyword = "$comment";

    private static readonly JsonWriterOptions WriterOptions = new()
    {
        Indented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string Write(DataFileShape file)
    {
        using MemoryStream stream = new();

        using (Utf8JsonWriter writer = new(stream, WriterOptions))
        {
            writer.WriteStartObject();
            writer.WriteString("$schema", "https://json-schema.org/draft/2020-12/schema");
            writer.WriteString("title", file.Name);
            writer.WriteString("description", file.Description);
            WriteGroup(writer, file.Contents, file);
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
    }

    private static void WriteValue(Utf8JsonWriter writer, DataShape shape, string? description)
    {
        writer.WriteStartObject();

        if (description is not null)
        {
            writer.WriteString("description", description);
        }

        switch (shape)
        {
            case TextShape text:
                WriteText(writer, text);
                break;

            case ChoiceShape choice:
                WriteNames(writer, "enum", choice.Names);
                break;

            case NumberShape number:
                WriteNumber(writer, number);
                break;

            case AmountShape amount:
                WriteAmount(writer, amount);
                break;

            case SwitchShape:
                writer.WriteString("type", "boolean");
                break;

            case ListShape list:
                writer.WriteString("type", "array");
                writer.WritePropertyName("items");
                WriteValue(writer, list.Item, description: null);
                break;

            case NamedValuesShape namedValues:
                writer.WriteString("type", "object");
                writer.WritePropertyName("additionalProperties");
                WriteValue(writer, namedValues.Value, description: null);
                break;

            case GroupShape group:
                WriteGroup(writer, group, file: null);
                break;

            case KindsShape kinds:
                WriteKinds(writer, kinds);
                break;

            default:
                throw new InvalidOperationException($"{shape.GetType().Name} has no schema.");
        }

        writer.WriteEndObject();
    }

    private static void WriteText(Utf8JsonWriter writer, TextShape text)
    {
        writer.WriteString("type", "string");

        if (text.Pattern is not null)
        {
            writer.WriteString("pattern", text.Pattern);
            // Visual Studio Code shows this text when the pattern does not match.
            writer.WriteString("patternErrorMessage", text.PatternMeaning);
        }

        if (text.EditorHint is not null)
        {
            writer.WriteString("format", text.EditorHint);
        }

        if (text.FileExtension is not null)
        {
            writer.WriteString(FileKeyword, text.FileExtension);
        }

        if (text.OtherFileExtension is not null)
        {
            writer.WriteString(OtherFileKeyword, text.OtherFileExtension);
        }

        if (text.IsSpoken)
        {
            writer.WriteBoolean(SpokenKeyword, true);
        }

        if (text.IsVoiceName)
        {
            writer.WriteBoolean(VoiceKeyword, true);
        }
    }

    private static void WriteNumber(Utf8JsonWriter writer, NumberShape number)
    {
        writer.WriteString("type", number.IsWhole ? "integer" : "number");

        if (number.Minimum is double minimum)
        {
            writer.WriteNumber("minimum", minimum);
        }

        if (number.Maximum is double maximum)
        {
            writer.WriteNumber("maximum", maximum);
        }
    }

    /// <summary>Lists what an <see cref="Amount"/> can be: a number, a range, and two ways to use a curve if it can have one.</summary>
    private static void WriteAmount(Utf8JsonWriter writer, AmountShape amount)
    {
        writer.WriteStartArray(AmountKeyword);
        WriteValue(writer, amount.Number, description: null);
        WriteNumberList(writer, amount.Number, hasCurve: false);

        if (amount.CanUseCurve)
        {
            WriteValue(writer, new TextShape(), description: null);
            WriteNumberList(writer, amount.Number, hasCurve: true);
        }

        writer.WriteEndArray();
    }

    private static void WriteNumberList(Utf8JsonWriter writer, NumberShape number, bool hasCurve)
    {
        writer.WriteStartObject();
        writer.WriteString("type", "array");

        if (hasCurve)
        {
            writer.WriteStartArray("prefixItems");
            WriteValue(writer, new TextShape(), description: null);
            writer.WriteEndArray();
        }

        writer.WritePropertyName("items");
        WriteValue(writer, number, description: null);
        writer.WriteNumber("minItems", 2);
        writer.WriteNumber("maxItems", hasCurve ? 3 : 2);
        writer.WriteEndObject();
    }

    private static void WriteKinds(Utf8JsonWriter writer, KindsShape kinds)
    {
        writer.WriteString(KindKeyword, kinds.KindName);
        writer.WriteStartArray("oneOf");

        foreach (GroupShape group in kinds.Kinds.Values)
        {
            WriteValue(writer, group, description: null);
        }

        writer.WriteEndArray();
    }

    /// <summary>The file is given for the outermost group, which has two values that every file has.</summary>
    private static void WriteGroup(Utf8JsonWriter writer, GroupShape group, DataFileShape? file)
    {
        writer.WriteString("type", "object");
        writer.WriteStartObject("properties");

        if (file is not null)
        {
            WriteSharedProperties(writer, file);
        }

        foreach (DataProperty property in group.Properties)
        {
            writer.WritePropertyName(property.Name);
            WriteValue(writer, property.Shape, property.Description);
        }

        writer.WriteEndObject();

        IEnumerable<string> sharedNames = file is null ? [] : [DataFileShape.VersionProperty];
        IEnumerable<string> ownNames = group.Properties.Where(property => property.IsRequired).Select(property => property.Name);
        WriteNames(writer, "required", sharedNames.Concat(ownNames));
        writer.WriteBoolean("additionalProperties", false);
    }

    private static void WriteSharedProperties(Utf8JsonWriter writer, DataFileShape file)
    {
        writer.WriteStartObject(DataFileShape.SchemaProperty);
        writer.WriteString("description", "The path from this file to its schema. The check command and code editors use it.");
        writer.WriteString("type", "string");
        writer.WriteEndObject();

        writer.WriteStartObject(DataFileShape.VersionProperty);
        writer.WriteString("description", "The version of this file format. It changes only when older files stop working.");

        if (file.OldestVersion == file.Version)
        {
            writer.WriteNumber("const", file.Version);
        }
        else
        {
            writer.WriteString("type", "integer");
            writer.WriteNumber("minimum", file.OldestVersion);
            writer.WriteNumber("maximum", file.Version);
        }

        if (file.Origin.AdviceForOlder != DataFileOrigin.Engine.AdviceForOlder)
        {
            writer.WriteString(AdviceForOlderKeyword, file.Origin.AdviceForOlder);
        }

        writer.WriteEndObject();
    }

    private static void WriteNames(Utf8JsonWriter writer, string keyword, IEnumerable<string> names)
    {
        writer.WriteStartArray(keyword);

        foreach (string name in names)
        {
            writer.WriteStringValue(name);
        }

        writer.WriteEndArray();
    }
}
