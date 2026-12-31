// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Games.ActionRoguelite.Art.Textures;

/// <summary>The contents of <c>surfaces.json</c>: how the ground and the walls of rooms look.</summary>
internal sealed record SurfacesFile
{
    public const string FileName = "surfaces.json";

    public static DataFormat<SurfacesFile> Format { get; } = new(
        "surfaces", version: 1, "The pictures for the ground and the walls of rooms, for the art program.", SurfacesJson.Default.SurfacesFile);

    [DataValue("How many pixels wide and high each picture is. It repeats on all sides.", Minimum = 16, Maximum = 2048)]
    public required int Size { get; init; }

    [DataValue("Pictures of earth and stone slabs.")]
    public required IReadOnlyDictionary<string, EarthSurface> Earth { get; init; }

    [DataValue("Pictures of walls.")]
    public required IReadOnlyDictionary<string, WallSurface> Walls { get; init; }

    [DataValue("Pictures of walls with wood below and paper above. The lower edge of the picture is the ground.")]
    public required IReadOnlyDictionary<string, PanelSurface> Panels { get; init; }
}

/// <summary>Earth with darker and lighter patches and pebbles.</summary>
internal sealed record EarthSurface
{
    [DataValue("Any number. Another one moves the patches and pebbles.")]
    public required int Seed { get; init; }

    [DataValue("The color of dark patches.")]
    public required Color Dark { get; init; }

    [DataValue("The color of most of it.")]
    public required Color Middle { get; init; }

    [DataValue("The color of light patches.")]
    public required Color Light { get; init; }

    [DataValue("How many patches fit into the picture in each direction.", Minimum = 1, Maximum = 64)]
    public required int Patches { get; init; }

    [DataValue("How much of it is covered by dark patches, and how much by light ones.")]
    public required IReadOnlyList<float> Shares { get; init; }

    [DataValue("How many pebbles there are.", Minimum = 0, Maximum = 500)]
    public required int Pebbles { get; init; }

    [DataValue("The size of the largest pebble as a part of the picture.", Minimum = 0, Maximum = 0.2)]
    public required float PebbleSize { get; init; }

    [DataValue("The color of the pebbles.")]
    public required Color PebbleColor { get; init; }

    [DataValue("Roots that hang down through the earth. Leave them out for none.")]
    public SurfaceRoots? Roots { get; init; }
}

/// <summary>Roots in the earth of a wall.</summary>
internal sealed record SurfaceRoots
{
    [DataValue("How many there are.", Minimum = 1, Maximum = 50)]
    public required int Count { get; init; }

    [DataValue("How wide the thickest one is, as a part of the picture.", Minimum = 0.001, Maximum = 0.3)]
    public required float Width { get; init; }

    [DataValue("How far they wind to the sides, as a part of the picture.", Minimum = 0, Maximum = 0.5)]
    public required float Winding { get; init; }

    [DataValue("Their color.")]
    public required Color Color { get; init; }
}

/// <summary>Rows of stones, tiles or boards.</summary>
internal sealed record WallSurface
{
    [DataValue("Any number. Another one changes the stones.")]
    public required int Seed { get; init; }

    [DataValue("How many rows of stones there are.", Minimum = 1, Maximum = 64)]
    public required int Rows { get; init; }

    [DataValue("How many stones are in a row.", Minimum = 1, Maximum = 64)]
    public required int StonesInARow { get; init; }

    [DataValue("How wide the gaps are, as a part of the height of a row.", Minimum = 0, Maximum = 0.5)]
    public required float Gap { get; init; }

    [DataValue("The color between the stones.")]
    public required Color GapColor { get; init; }

    [DataValue("The colors that a stone can have. Each stone takes one of them.")]
    public required IReadOnlyList<Color> Stones { get; init; }

    [DataValue("How much lighter the upper edge of a stone is, and how much darker the lower one.", Minimum = 0, Maximum = 1)]
    public required float Edges { get; init; }

    [DataValue("How much later every second row begins, in stones. Leave it out for 0.5.", Minimum = 0, Maximum = 0.5)]
    public float? Shift { get; init; }

    [DataValue("How uneven the stones are: 1 is like stones from a field, and 0 is cut exactly. Leave it out for 1.", Minimum = 0, Maximum = 1)]
    public float? Unevenness { get; init; }

    [DataValue("Whether the colors take turns like on a board for draughts. Leave it out for a random color for each stone.")]
    public bool? IsChecked { get; init; }

    [DataValue("Whether the rows go up instead of to the side, such as upright boards. Leave it out for rows to the side.")]
    public bool? IsUpright { get; init; }

    [DataValue("How strong the lines of wood are, from 0 for stone. Leave it out for 0.", Minimum = 0, Maximum = 1)]
    public float? Grain { get; init; }
}

/// <summary>A wall in a tidy house: wooden panels below, a rail, and striped paper above.</summary>
internal sealed record PanelSurface
{
    [DataValue("How high the wood is, as a part of the picture.", Minimum = 0.05, Maximum = 0.95)]
    public required float WoodShare { get; init; }

    [DataValue("How many panels are beside each other.", Minimum = 1, Maximum = 32)]
    public required int Panels { get; init; }

    [DataValue("The color of the wood.")]
    public required Color Wood { get; init; }

    [DataValue("The color of the rail above the wood.")]
    public required Color Rail { get; init; }

    [DataValue("The color of the paper.")]
    public required Color Paper { get; init; }

    [DataValue("The color of the stripes on the paper.")]
    public required Color Stripe { get; init; }

    [DataValue("How many stripes there are.", Minimum = 1, Maximum = 64)]
    public required int Stripes { get; init; }
}

/// <summary>The code that .NET generates for reading and writing this file.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(SurfacesFile))]
internal sealed partial class SurfacesJson : JsonSerializerContext;
