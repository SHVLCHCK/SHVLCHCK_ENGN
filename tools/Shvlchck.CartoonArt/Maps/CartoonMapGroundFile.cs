// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.CartoonArt.Maps;

/// <summary>The ground of a map that is seen from above, with what lies on it, such as a path, and its walls. Lengths are in pixels of the picture.</summary>
internal sealed record CartoonMapGroundFile
{
    public const string FileName = "map-ground.json";

    public static DataFormat<CartoonMapGroundFile> Format { get; } = new(
        "map-ground",
        version: 1,
        "The cartoon ground of a map that is seen from above, for the art program. A tile has 96 pixels.",
        CartoonMapGroundJson.Default.CartoonMapGroundFile);

    [DataValue("The usual ground. Its pattern repeats after eight tiles.")]
    public required CartoonGroundArt Ground { get; init; }

    [DataValue("What lies on it, by the marks of the map, such as 'path'. Each needs an edge. Their patterns repeat after four tiles.")]
    public required IReadOnlyDictionary<string, CartoonGroundArt> Marks { get; init; }

    [DataValue("The upper side of the walls. It needs an edge.")]
    public required CartoonGroundArt WallTop { get; init; }

    [DataValue("The front of the walls, which is one tile high.")]
    public required CartoonWallFrontArt WallFront { get; init; }
}

/// <summary>A surface of flat patches, with small things on it.</summary>
internal sealed record CartoonGroundArt
{
    [DataValue("The name of its color in colors.json. Its three tones are the patches.")]
    public required string Color { get; init; }

    [DataValue("Any number. Another one gives other patches.")]
    public required int Seed { get; init; }

    [DataValue("How many patches are beside each other in a tile.", Minimum = 0.25, Maximum = 8)]
    public required float PatchesInATile { get; init; }

    [DataValue("How much is dark and how much is light, from 0 to 1. The rest has the middle tone.")]
    public required IReadOnlyList<float> Shares { get; init; }

    [DataValue("Small things on it. Left out, there are none.")]
    public IReadOnlyList<CartoonGroundStamp>? Stamps { get; init; }

    [DataValue("How it ends where another ground begins. Left out, it never ends.")]
    public CartoonGroundEdge? Edge { get; init; }
}

/// <summary>A small thing that is in many places of a ground.</summary>
internal sealed record CartoonGroundStamp
{
    [DataValue("What it is: 'tuft' of grass, 'flower', 'pebble' or 'wave'.")]
    public required CartoonStampShape Shape { get; init; }

    [DataValue("The name of its color in colors.json.")]
    public required string Color { get; init; }

    [DataValue("The color in the middle of a flower. Left out, it is the same.")]
    public string? HeartColor { get; init; }

    [DataValue("How many are in a square of four tiles by four.", Minimum = 1, Maximum = 400)]
    public required int Count { get; init; }

    [DataValue("How large the largest is, from its middle to its side.", Minimum = 1, Maximum = 40)]
    public required float Size { get; init; }
}

/// <summary>What a small thing on the ground looks like.</summary>
[JsonConverter(typeof(DataEnumConverter<CartoonStampShape>))]
internal enum CartoonStampShape
{
    Tuft,
    Flower,
    Pebble,
    Wave,
}

/// <summary>The edge of a ground that lies on another one.</summary>
internal sealed record CartoonGroundEdge
{
    [DataValue("The name of the color of its line in colors.json. The line has the dark tone.")]
    public required string LineColor { get; init; }

    [DataValue("How wide the line is.", Minimum = 0, Maximum = 20)]
    public required float LineWidth { get; init; }

    [DataValue("How far it begins inside of its tiles.", Minimum = 0, Maximum = 30)]
    public required float Inset { get; init; }

    [DataValue("How far it goes in and out.", Minimum = 0, Maximum = 20)]
    public required float Unevenness { get; init; }

    [DataValue("How round its corners are.", Minimum = 0, Maximum = 48)]
    public required float Roundness { get; init; }

    [DataValue("How wide a stripe beside the line has another tone.", Minimum = 0, Maximum = 30)]
    public required float Rim { get; init; }

    [DataValue("The tone of that stripe.")]
    public required CartoonTone RimTone { get; init; }

    [DataValue("The name of the color of a bank, which can be seen at the far side of water. Left out, there is none.")]
    public string? BankColor { get; init; }

    [DataValue("How high that bank looks.", Minimum = 0, Maximum = 48)]
    public float? BankHeight { get; init; }
}

/// <summary>Stones in rows that stand upright.</summary>
internal sealed record CartoonWallFrontArt
{
    [DataValue("The name of the color of the stones in colors.json.")]
    public required string Color { get; init; }

    [DataValue("The name of the color between them, which has the dark tone.")]
    public required string LineColor { get; init; }

    [DataValue("Any number. Another one gives other stones.")]
    public required int Seed { get; init; }

    [DataValue("How many rows of stones it has.", Minimum = 1, Maximum = 8)]
    public required int Rows { get; init; }

    [DataValue("How many stones are in four tiles of a row.", Minimum = 2, Maximum = 32)]
    public required int StonesInARow { get; init; }
}

/// <summary>The code that .NET generates for reading and writing these files.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CartoonMapGroundFile))]
internal sealed partial class CartoonMapGroundJson : JsonSerializerContext;
