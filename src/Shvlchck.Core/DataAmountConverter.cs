// 261228_code
// 261228_documentation
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Shvlchck.Core;

/// <summary>Lets data files write an <see cref="Amount"/> as a number, a range or the name of a curve. Amounts use it by themselves.</summary>
public sealed class DataAmountConverter : JsonConverter<Amount>
{
    /// <summary>Reads an amount.</summary>
    /// <param name="reader">The reader, which is at the value.</param>
    /// <param name="typeToConvert">Always <see cref="Amount"/>.</param>
    /// <param name="options">Not used.</param>
    /// <returns>The amount.</returns>
    /// <exception cref="JsonException">
    /// Thrown when the value is something else.
    /// </exception>
    public override Amount Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.Number => new Amount(reader.GetSingle()),
            JsonTokenType.String => new Amount(1f, 1f, reader.GetString()),
            JsonTokenType.StartArray => ReadList(ref reader),
            _ => throw CreateError(),
        };
    }

    /// <summary>Writes an amount as short as possible.</summary>
    /// <param name="writer">Where to write it.</param>
    /// <param name="value">The amount.</param>
    /// <param name="options">Not used.</param>
    public override void Write(Utf8JsonWriter writer, Amount value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);

        if (value.Curve is null && !value.IsRange)
        {
            writer.WriteNumberValue(value.From);
        }
        else if (value is { Curve: not null, From: 1f, To: 1f })
        {
            writer.WriteStringValue(value.Curve);
        }
        else
        {
            WriteList(writer, value);
        }
    }

    private static Amount ReadList(ref Utf8JsonReader reader)
    {
        reader.Read();
        string? curve = null;

        if (reader.TokenType == JsonTokenType.String)
        {
            curve = reader.GetString();
            reader.Read();
        }

        float from = ReadNumber(ref reader);
        float to = from;
        reader.Read();

        if (reader.TokenType == JsonTokenType.Number)
        {
            to = reader.GetSingle();
            reader.Read();
        }

        return reader.TokenType == JsonTokenType.EndArray ? new Amount(from, to, curve) : throw CreateError();
    }

    private static float ReadNumber(ref Utf8JsonReader reader)
    {
        return reader.TokenType == JsonTokenType.Number ? reader.GetSingle() : throw CreateError();
    }

    private static void WriteList(Utf8JsonWriter writer, Amount value)
    {
        writer.WriteStartArray();

        if (value.Curve is not null)
        {
            writer.WriteStringValue(value.Curve);
        }

        writer.WriteNumberValue(value.From);

        if (value.IsRange)
        {
            writer.WriteNumberValue(value.To);
        }

        writer.WriteEndArray();
    }

    private static JsonException CreateError()
    {
        return new JsonException("The value must be a number, a range such as [1, 2], or the name of a curve.");
    }
}
