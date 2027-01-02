// 270102_code
// 270102_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>The contents of a file with letters for a few large words, such as <c>letters.json</c>. They are drawn from outlines, as signs are.</summary>
/// <remarks>The format is <c>schemas/raised-letters.schema.json</c>. Read it with <see cref="RaisedLetters.Load"/>.</remarks>
public sealed record RaisedLettersFile
{
    /// <summary>Gets the format, for reading the file and making its schema.</summary>
    public static DataFormat<RaisedLettersFile> Format { get; } = new(
        "raised-letters",
        version: 1,
        "Letters for a few large words, such as the name of a game, as if they were made of metal or stone.",
        RaisedLettersJson.Default.RaisedLettersFile);

    /// <summary>Gets how wide the space between two words is.</summary>
    [DataValue("How wide the space between two words is, where a letter is 100 high.", Minimum = 1, Maximum = 200)]
    public required float WordGap { get; init; }

    /// <summary>Gets the letters.</summary>
    [DataValue("The letters by what they stand for, such as A. A small letter that is missing is written as the capital one.")]
    public required IReadOnlyDictionary<string, RaisedLetter> Letters { get; init; }
}

/// <summary>The outline of one letter.</summary>
public sealed record RaisedLetter
{
    /// <summary>Gets its width.</summary>
    [DataValue("How wide it is. It begins at 0 in its square, and the next letter begins after this.", Minimum = 1, Maximum = 100)]
    public required float Width { get; init; }

    /// <summary>Gets the outlines that are filled.</summary>
    [DataValue("The outlines that are filled, in a square that is 100 wide and high, written as in a file with signs.")]
    public required IReadOnlyList<string> Shapes { get; init; }

    /// <summary>Gets the outlines that are cut out again, or null for none.</summary>
    [DataValue("Outlines that are cut out of the filled ones. Left out, nothing is cut out.")]
    public IReadOnlyList<string>? Holes { get; init; }

    /// <summary>Gets the outlines that are filled again inside of holes, or null for none.</summary>
    [DataValue("Outlines that are filled again inside of holes. Left out, there are none.")]
    public IReadOnlyList<string>? Inlays { get; init; }
}

/// <summary>How words of <see cref="RaisedLetters"/> look, for data files.</summary>
public sealed record RaisedWords
{
    /// <summary>Gets what the letters are made of, from the back to the front.</summary>
    [DataValue("What the letters are made of, from the back to the front, such as a shadow and then gold. All of them need the shape 'sign', and lengths are for letters that are 100 high.")]
    public required IReadOnlyList<RaisedPart> Parts { get; init; }

    /// <summary>Gets the space between two letters, or null for 8.</summary>
    [DataValue("The space between two letters, where a letter is 100 high. Left out, it is 8.", Minimum = -50, Maximum = 200)]
    public float? Gap { get; init; }

    /// <summary>Gets how high a small letter is, as a part of a capital one, or null for as high.</summary>
    [DataValue("How high a letter is that the text writes small, as a part of a capital one. Left out, it is as high.", Minimum = 0.3, Maximum = 1)]
    public float? SmallShare { get; init; }
}

/// <summary>The code that .NET generates for reading the file.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(RaisedLettersFile))]
internal sealed partial class RaisedLettersJson : JsonSerializerContext;
