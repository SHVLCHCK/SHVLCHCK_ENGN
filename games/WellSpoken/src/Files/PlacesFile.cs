// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.WellSpoken.Files;

/// <summary>The contents of <c>places.json</c>: where the story happens.</summary>
internal sealed record PlacesFile
{
    public const string FileName = "places.json";

    public static DataFormat<PlacesFile> Format { get; } = new(
        "places", version: 1, "The places where the story happens.", WellSpokenJson.Default.PlacesFile);

    [DataValue("The places by their names.")]
    public required IReadOnlyDictionary<string, StoryPlace> Places { get; init; }
}

/// <summary>A place, which is only made of plain boxes until it is painted.</summary>
internal sealed record StoryPlace
{
    [DataValue("The echo of everybody who speaks here, by its name in sounds.json. Without it there is none.")]
    public string? Echo { get; init; }

    [DataValue("The color behind everything.")]
    public required Color Background { get; init; }

    [DataValue("The boxes, from the back to the front.")]
    public required IReadOnlyList<PlainBox> Boxes { get; init; }
}

/// <summary>A box of one color, in the unit of <c>stage.json</c>.</summary>
internal sealed record PlainBox
{
    [DataValue("Where the left side is, from the left edge of the picture. It can be outside, for wide windows.", Minimum = -10000, Maximum = 10000)]
    public required float X { get; init; }

    [DataValue("Where the top is, from the upper edge of the picture.", Minimum = -10000, Maximum = 10000)]
    public required float Y { get; init; }

    [DataValue("The width.", Minimum = 1, Maximum = 20000)]
    public required float Width { get; init; }

    [DataValue("The height.", Minimum = 1, Maximum = 20000)]
    public required float Height { get; init; }

    [DataValue("The color.")]
    public required Color Color { get; init; }
}
