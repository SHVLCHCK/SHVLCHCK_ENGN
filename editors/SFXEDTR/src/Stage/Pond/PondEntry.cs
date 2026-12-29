// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Effects;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>A flat place seen from the side: a pond between two banks, ledges, and a cave.</summary>
internal sealed record PondEntry
{
    [DataValue("How many pixels of the art fit into a unit, which is one tile.", Minimum = 1, Maximum = 256)]
    public required float PixelsPerUnit { get; init; }

    [DataValue("How far to the right of the middle the first column of 'rows' begins.")]
    public required int Left { get; init; }

    [DataValue("How high the lower edge of the last row is.")]
    public required int Bottom { get; init; }

    [DataValue("The tiles, from the top to the bottom. '#' is earth, '=' a ledge of wood, 'c' the inside of the cave, '~' the pond and '.' air. Beyond the edges, the outermost tiles go on.")]
    public required IReadOnlyList<string> Rows { get; init; }

    [DataValue("The water of the pond.")]
    public required PondWaterEntry Water { get; init; }

    [DataValue("The color that the earth behind the cave gets.")]
    public required Color CaveColor { get; init; }

    [DataValue("The color that the earth behind the pond gets.")]
    public required Color PondColor { get; init; }

    [DataValue("Trees and other small things, each with its place in the picture of the tiles.")]
    public required IReadOnlyList<ThingEntry> Things { get; init; }

    [DataValue("How sounds echo in the cave.")]
    public required RoomValues CaveEcho { get; init; }

    [DataValue("Where the camera looks for each family of effects.")]
    public required PondViewsEntry Views { get; init; }

    [DataValue("Where the feet of the figure are at first.")]
    public required SpotEntry Figure { get; init; }

    [DataValue("Where the figure jumps from the bank.")]
    public required SpotEntry JumpFrom { get; init; }

    [DataValue("Where it climbs out of the pond.")]
    public required SpotEntry ClimbTo { get; init; }

    [DataValue("The middle of the slime on the floor of the cave. Its height is that of the ceiling above the floor.")]
    public required SpotEntry Slime { get; init; }

    [DataValue("Where the block of jelly stands.")]
    public required SpotEntry Jelly { get; init; }
}

/// <summary>The water of the flat pond.</summary>
internal sealed record PondWaterEntry
{
    [DataValue("Where its left end is.")]
    public required float Left { get; init; }

    [DataValue("Where its right end is.")]
    public required float Right { get; init; }

    [DataValue("How high its surface is.")]
    public required float Height { get; init; }

    [DataValue("How high its ground is.")]
    public required float Bottom { get; init; }

    [DataValue("The effect of the library that it looks like while an effect without water is shown.")]
    public required string Usual { get; init; }
}

/// <summary>Where the camera of the flat pond looks. The height is how much is seen from top to bottom.</summary>
internal sealed record PondViewsEntry
{
    [DataValue("For water.")]
    public required SpotEntry Pond { get; init; }

    [DataValue("For a view from under water.")]
    public required SpotEntry UnderWater { get; init; }

    [DataValue("For weather.")]
    public required SpotEntry Weather { get; init; }

    [DataValue("For slime.")]
    public required SpotEntry Slime { get; init; }

    [DataValue("For jelly.")]
    public required SpotEntry Jelly { get; init; }
}
