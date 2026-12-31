// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Games.Spaces.Map;

/// <summary>The size and colors of the boxes of one kind on the map, for the data file.</summary>
internal sealed record MapBoxLook
{
    [DataValue("The width.", Minimum = 10, Maximum = 1000)]
    public required float Width { get; init; }

    [DataValue("The height.", Minimum = 5, Maximum = 500)]
    public required float Height { get; init; }

    [DataValue("The color of a box that is built.")]
    public required Color Color { get; init; }

    [DataValue("The height of its text.", Minimum = 5, Maximum = 200)]
    public required float LineHeight { get; init; }
}

/// <summary>The contents of <c>placeholder_map.json</c>: how the map looks. What is on it comes from <see cref="SpaceList"/>.</summary>
internal sealed record MapLook
{
    public const string FileName = "placeholder_map.json";

    public static DataFormat<MapLook> Format { get; } = new(
        "map", version: 1, "How the map with all spaces looks. All sizes are for a picture of 'designWidth' by 'designHeight'.",
        Shared.SharedJson.Default.MapLook);

    [DataValue("The font.", FileExtension = ".json")]
    public required string Font { get; init; }

    [DataValue("The width of the picture that all places and sizes are for. On other screens the map grows or shrinks.", Minimum = 100, Maximum = 10000)]
    public required float DesignWidth { get; init; }

    [DataValue("The height of that picture.", Minimum = 100, Maximum = 10000)]
    public required float DesignHeight { get; init; }

    [DataValue("The free space at the left, the right and the top.", Minimum = 0, Maximum = 500)]
    public required float Margin { get; init; }

    [DataValue("Where the map ends and the lines with the words begin.", Minimum = 100, Maximum = 10000)]
    public required float Bottom { get; init; }

    [DataValue("The box in the middle.")]
    public required MapBoxLook Middle { get; init; }

    [DataValue("The boxes of the spaces.")]
    public required MapBoxLook Space { get; init; }

    [DataValue("The boxes of the spaces without subspaces. Lines pass at their sides, so they are narrower.")]
    public required MapBoxLook Alone { get; init; }

    [DataValue("The boxes of the subspaces.")]
    public required MapBoxLook Subspace { get; init; }

    [DataValue("How far the spaces are from the middle to the left and to the right.", Minimum = 0, Maximum = 5000)]
    public required float SpaceDistance { get; init; }

    [DataValue("How much nearer the highest and the lowest of them are, so that they stand in a bow.", Minimum = 0, Maximum = 1000)]
    public required float Bow { get; init; }

    [DataValue("How far the spaces without subspaces are above and below the middle.", Minimum = 0, Maximum = 5000)]
    public required float DistanceAboveAndBelow { get; init; }

    [DataValue("The free space between the subspaces of two spaces.", Minimum = 0, Maximum = 500)]
    public required float GroupGap { get; init; }

    [DataValue("How thick the lines are.", Minimum = 0.5, Maximum = 50)]
    public required float LineWidth { get; init; }

    [DataValue("How long the dashes of missing things are. The gaps between them are as long.", Minimum = 1, Maximum = 100)]
    public required float DashLength { get; init; }

    [DataValue("The background.")]
    public required Color Background { get; init; }

    [DataValue("The lines to what is built.")]
    public required Color Line { get; init; }

    [DataValue("The dashes of what is missing.")]
    public required Color MissingLine { get; init; }

    [DataValue("A box whose tests fail.")]
    public required Color Failing { get; init; }

    [DataValue("The edge of the selected box.")]
    public required Color Selected { get; init; }

    [DataValue("The text of what is built.")]
    public required Color Text { get; init; }

    [DataValue("The text of what is missing.")]
    public required Color MissingText { get; init; }

    [DataValue("The line below the map that says what is selected.")]
    public required TextStyle Words { get; init; }

    [DataValue("The line below it with the keys.")]
    public required TextStyle Help { get; init; }

    [DataValue("The words of the map.")]
    public required MapTexts Texts { get; init; }
}

/// <summary>The words of the map.</summary>
internal sealed record MapTexts
{
    [DataValue("What stands in the middle.")]
    public required string Middle { get; init; }

    [DataValue("What the map says while the middle is selected.")]
    public required string MiddleSays { get; init; }

    [DataValue("The line for something that is built, where {title} is its name and {says} is what it shows.")]
    public required string Built { get; init; }

    [DataValue("The same for something that is missing.")]
    public required string Missing { get; init; }

    [DataValue("The same for something whose tests fail.")]
    public required string Failing { get; init; }

    [DataValue("The line with the keys.")]
    public required string Help { get; init; }
}
