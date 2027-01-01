// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.CartoonArt.Maps;

/// <summary>
/// Things for a map that is seen from above, such as a house or a fence. All places are lists of three numbers: toward the viewer, up, and to the right of
/// the picture. The ground is at height 0, and the middle of the tiles that a thing covers is at 0, 0, 0.
/// </summary>
/// <remarks><see cref="CartoonMapView"/> has the scale, the view and the light, which are the same for every picture, so the file does not have them.</remarks>
internal sealed record CartoonMapThingsFile
{
    public const string FileName = "map-things.json";

    public static DataFormat<CartoonMapThingsFile> Format { get; } = new(
        "map-things",
        version: 1,
        "Cartoon things for a map that is seen from above, for the art program. A tile is 30 wide and 50 deep, and somebody is about 55 high.",
        CartoonMapJson.Default.CartoonMapThingsFile);

    [DataValue("The things, by their roles. A single one is 'whole'. Left out, there are only the pieces of 'row'.")]
    public IReadOnlyDictionary<string, CartoonMapThing>? Things { get; init; }

    [DataValue("Something that goes on over the tiles, such as a fence. It gets a piece for each of the sixteen ways. Left out, there is none.")]
    public CartoonMapRow? Row { get; init; }

    [DataValue("The shapes, by their names.")]
    public required IReadOnlyDictionary<string, CartoonPart> Parts { get; init; }
}

/// <summary>One thing on a map.</summary>
internal sealed record CartoonMapThing
{
    [DataValue("The names of its shapes.")]
    public required IReadOnlyList<string> Parts { get; init; }

    [DataValue("How many tiles of ground it covers from the left to the right. Left out, it is 1.", Minimum = 1, Maximum = 32)]
    public int? TilesWide { get; init; }

    [DataValue("How many tiles of ground it covers from the front to the back. Left out, it is 1.", Minimum = 1, Maximum = 32)]
    public int? TilesDeep { get; init; }

    [DataValue("True when it lies flat on the ground, so that nobody is behind it. Left out, it stands.")]
    public bool? IsFlat { get; init; }
}

/// <summary>A fence, a hedge or a wall. Each tile has its middle, and goes on to those neighbors that have the same.</summary>
internal sealed record CartoonMapRow
{
    [DataValue("The names of the shapes in the middle of each tile, such as a post.")]
    public required IReadOnlyList<string> Middle { get; init; }

    [DataValue("The shapes from the middle to the right side of the tile.")]
    public required IReadOnlyList<string> Right { get; init; }

    [DataValue("The shapes from the middle to the left side. Left out, they are those of 'right' in a mirror.")]
    public IReadOnlyList<string>? Left { get; init; }

    [DataValue("The shapes from the middle to the far side of the tile, which is up on the map.")]
    public required IReadOnlyList<string> Up { get; init; }

    [DataValue("The shapes from the middle to the near side. Left out, they are those of 'up' in a mirror.")]
    public IReadOnlyList<string>? Down { get; init; }

    [DataValue("From its middle to its side where it goes up and down. Nothing of it may be wider there.", Minimum = 0.5, Maximum = 15)]
    public required float HalfWidth { get; init; }

    [DataValue("How high the shapes are that go to the right and the left. Only those in the middle may be higher.", Minimum = 1, Maximum = 120)]
    public required float Height { get; init; }

    [DataValue("Its gates, by their roles, such as 'gate-shut' and 'gate-side-shut'. Left out, there are none.")]
    public IReadOnlyDictionary<string, CartoonMapGate>? Gates { get; init; }
}

/// <summary>A gate in a fence or a wall, which fills a whole tile.</summary>
internal sealed record CartoonMapGate
{
    [DataValue("The names of its shapes, with what goes on from it to the sides of the tile.")]
    public required IReadOnlyList<string> Parts { get; init; }

    [DataValue("True for a gate in a fence that goes up and down. Left out, the fence goes to the right and the left.")]
    public bool? IsFromSide { get; init; }
}

/// <summary>The code that .NET generates for reading and writing these files.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CartoonMapThingsFile))]
internal sealed partial class CartoonMapJson : JsonSerializerContext;
