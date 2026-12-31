// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.JointedFigures;

namespace Shvlchck.Cli.Figures;

/// <summary>The contents of a file that describes a figure with joints as blocks. The figures command draws its pictures.</summary>
internal sealed record BlockFigureFile
{
    public static DataFormat<BlockFigureFile> Format { get; } = new(
        "block-figure",
        version: 1,
        "A figure with joints that is made of blocks. The figures command draws the blocks from all sides, for a game that has no drawn figure yet.",
        BlockFigureJson.Default.BlockFigureFile);

    [DataValue("How many pixels of the picture are as long as 1 in this file.", Minimum = 0.1, Maximum = 20)]
    public required float PixelsPerUnit { get; init; }

    [DataValue("How high the standing figure is, from the ground to its top.", Minimum = 0.1, Maximum = 10000)]
    public required float Height { get; init; }

    [DataValue("How far from above the blocks are drawn, in degrees. Take a little less than the camera of the game looks down.", Minimum = 0, Maximum = 60)]
    public required float DegreesFromAbove { get; init; }

    [DataValue("The color of the line around the figure and along the edges of the blocks.")]
    public required Color LineColor { get; init; }

    [DataValue("How wide that line is, in the units of this file.", Minimum = 0, Maximum = 100)]
    public required float LineWidth { get; init; }

    [DataValue("How the figure is put together. The figures command copies it into the file for the game.")]
    public required JointedBuild Build { get; init; }

    [DataValue("The pictures of the parts, by the names that 'build' uses.")]
    public required IReadOnlyDictionary<string, BlockPicture> Pictures { get; init; }
}

/// <summary>One picture of a figure, drawn from several sides.</summary>
internal sealed record BlockPicture
{
    [DataValue("The blocks, at their places while the figure stands. For a part with 'turned', they are seen from the joint on which it hangs.")]
    public required IReadOnlyList<Block> Blocks { get; init; }

    [DataValue(
        "From where it is drawn, in degrees around it: 0 is its front, 90 its right side and 180 its back. The other side is mirrored, unless the "
            + "picture is uneven. Leave it out for 0, 45, 90, 135 and 180, and for an uneven picture also the other side.")]
    public IReadOnlyList<float>? Around { get; init; }

    [DataValue("True when its right side looks different from its left one, so that no side can be mirrored.")]
    public bool? IsUneven { get; init; }
}

/// <summary>A block.</summary>
internal sealed record Block
{
    [DataValue("Its middle: forward, up and to the right of the figure.")]
    public required IReadOnlyList<float> At { get; init; }

    [DataValue("How long it is from its back to its front, how high, and how wide.", Minimum = 0.01, Maximum = 10000)]
    public required IReadOnlyList<float> Size { get; init; }

    [DataValue("Its color. Its sides are a little darker than its top.")]
    public required Color Color { get; init; }
}

/// <summary>The code that .NET generates for reading the file.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(BlockFigureFile))]
internal sealed partial class BlockFigureJson : JsonSerializerContext;
