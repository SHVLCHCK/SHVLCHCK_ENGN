// 261228_code
// 261226_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Fonts;

/// <summary>The contents of a font's JSON file: where each character is in the font's picture.</summary>
internal sealed record FontFile
{
    public static DataFormat<FontFile> Format { get; } = new(
        "font", version: 1, "A font whose characters are drawn from a picture.", GraphicsJson.Default.FontFile);

    [DataValue("The picture with all the characters. They should be white, and get their color when they are drawn.", FileExtension = ".png")]
    public required string Picture { get; init; }

    [DataValue("The distance from the top of one line to the top of the next, in pixels of the picture.", Minimum = 1, Maximum = 1000)]
    public required int LineHeight { get; init; }

    [DataValue("The characters. The name of each one is the character itself, such as \"A\".")]
    public required IReadOnlyDictionary<string, FontCharacter> Characters { get; init; }
}

/// <summary>The code that .NET generates for reading the data files of this library.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(FontFile))]
internal sealed partial class GraphicsJson : JsonSerializerContext;
