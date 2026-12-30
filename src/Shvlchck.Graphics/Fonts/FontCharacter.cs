// 261228_code
// 261228_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Fonts;

/// <summary>One character of a font.</summary>
internal sealed record FontCharacter
{
    [DataValue("How many pixels its picture is from the left side of the font's picture.", Minimum = 0, Maximum = Image.MaximumSize)]
    public required int X { get; init; }

    [DataValue("How many pixels its picture is from the top of the font's picture.", Minimum = 0, Maximum = Image.MaximumSize)]
    public required int Y { get; init; }

    [DataValue("The width of its picture in pixels. A space has no picture, so its width is 0.", Minimum = 0, Maximum = Image.MaximumSize)]
    public required int Width { get; init; }

    [DataValue("The height of its picture in pixels. A space has no picture, so its height is 0.", Minimum = 0, Maximum = Image.MaximumSize)]
    public required int Height { get; init; }

    [DataValue("How many pixels its picture is to the right of the place where the character starts.", Minimum = -1000, Maximum = 1000)]
    public required float Left { get; init; }

    [DataValue("How many pixels its picture is below the top of the line.", Minimum = -1000, Maximum = 1000)]
    public required float Top { get; init; }

    [DataValue("How many pixels to the right the next character starts.", Minimum = 0, Maximum = 1000)]
    public required float Advance { get; init; }

    [JsonIgnore]
    public bool HasPicture => Width > 0 && Height > 0;

    [JsonIgnore]
    public PixelRegion Region => new(X, Y, Width, Height);
}
