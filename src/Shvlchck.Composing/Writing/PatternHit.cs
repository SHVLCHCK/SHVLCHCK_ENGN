// 261230_code
// 261230_documentation
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Shvlchck.Composing.Writing;

/// <summary>One place in the pattern of a bar where a part plays. In a genre's file it is a list, such as [0, 4, 0, 2].</summary>
/// <param name="Step">When it starts, in steps. A bar has 16 steps.</param>
/// <param name="Length">How long it lasts, in steps.</param>
/// <param name="Degrees">
/// The notes, as places in the scale above the first note of the chord. A rhythm for a tune has none, because the tune chooses
/// its own.
/// </param>
[JsonConverter(typeof(PatternHitConverter))]
internal sealed record PatternHit(int Step, int Length, IReadOnlyList<int> Degrees);

/// <summary>Reads a <see cref="PatternHit"/> from its list of numbers.</summary>
internal sealed class PatternHitConverter : JsonConverter<PatternHit>
{
    private const int NumbersBeforeDegrees = 2;

    public override PatternHit Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        List<int> numbers = [];

        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            numbers.Add(reader.GetInt32());
        }

        return numbers.Count >= NumbersBeforeDegrees
            ? new PatternHit(numbers[0], numbers[1], numbers[NumbersBeforeDegrees..])
            : throw new JsonException("A place in a pattern needs at least its step and its length.");
    }

    public override void Write(Utf8JsonWriter writer, PatternHit value, JsonSerializerOptions options)
    {
        throw new NotSupportedException("Genres are only read.");
    }
}
