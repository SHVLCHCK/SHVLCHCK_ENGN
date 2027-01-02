// 270102_code
// 270102_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>The contents of a file with signs, such as <c>signs.json</c>. A sign is a shape in one color, such as a flame or a sword.</summary>
/// <remarks>The format is <c>schemas/signs.schema.json</c>. Read it with <see cref="SignSheet.Load"/>.</remarks>
public sealed record SignsFile
{
    /// <summary>Gets the format, for reading the file and making its schema.</summary>
    public static DataFormat<SignsFile> Format { get; } = new(
        "signs", version: 1, "Signs that are drawn from outlines, such as a flame or a sword.", SignsJson.Default.SignsFile);

    /// <summary>Gets the signs by names of the game's own.</summary>
    [DataValue("The signs, by names of your own, such as flame.")]
    public required IReadOnlyDictionary<string, SignOutline> Signs { get; init; }
}

/// <summary>The outlines of one sign, in a square that is 100 wide and high. 0, 0 is its upper left corner.</summary>
public sealed record SignOutline
{
    /// <summary>Gets the outlines that are filled.</summary>
    [DataValue(
        "The outlines that are filled, in a square from 0, 0 at the upper left to 100, 100 at the lower right. They are written as in the d of a path in "
            + "an SVG file, with these capital letters: M x y starts an outline, L x y is a line, H x and V y are straight lines, Q is a curve with one "
            + "point between, C is a curve with two, and Z closes the outline.")]
    public required IReadOnlyList<string> Shapes { get; init; }

    /// <summary>Gets the outlines that are cut out again, or null for none.</summary>
    [DataValue("Outlines that are cut out of the filled ones, written in the same way. Left out, nothing is cut out.")]
    public IReadOnlyList<string>? Holes { get; init; }

    /// <summary>Gets the outlines that are filled again inside of holes, or null for none.</summary>
    [DataValue("Outlines that are filled again inside of holes, such as the pupil of an eye. Left out, there are none.")]
    public IReadOnlyList<string>? Inlays { get; init; }
}

/// <summary>The code that .NET generates for reading the file.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(SignsFile))]
internal sealed partial class SignsJson : JsonSerializerContext;
