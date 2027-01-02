// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>The contents of a file that says how painted pictures move, such as <c>living-pictures.json</c>.</summary>
/// <remarks>The format is <c>schemas/living-pictures.schema.json</c>. Read it with <see cref="LivingPictures.Load"/>.</remarks>
public sealed record LivingPicturesFile
{
    /// <summary>Gets the format, for reading the file and making its schema.</summary>
    public static DataFormat<LivingPicturesFile> Format { get; } = new(
        "living-pictures",
        version: 1,
        "How painted pictures move a little by themselves, such as on cards, behind a title and as portraits.",
        LivingPicturesJson.Default.LivingPicturesFile);

    /// <summary>Gets the looks by names of the game's own.</summary>
    [DataValue("What moves in a picture, by names of your own, such as sea.")]
    public required IReadOnlyDictionary<string, LivingPictureLook> Looks { get; init; }

    /// <summary>Gets the shines by names of the game's own.</summary>
    [DataValue("Lights that sweep over a picture from time to time, by names of your own, such as golden. Any picture can have any of them.")]
    public IReadOnlyDictionary<string, LivingShine>? Shines { get; init; }

    /// <summary>Gets the glowing eyes by the names of the pictures.</summary>
    [DataValue("The places that glow, such as eyes and gems, by the names that the game gives its pictures. A picture can have four.")]
    public IReadOnlyDictionary<string, IReadOnlyList<LivingEye>>? Eyes { get; init; }
}

/// <summary>The code that .NET generates for reading the file.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(LivingPicturesFile))]
internal sealed partial class LivingPicturesJson : JsonSerializerContext;
