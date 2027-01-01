// 270101_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.Placeholders;

/// <summary>The contents of <c>placeholder_blocks.json</c>: the colors and sizes of the blocks and lines everywhere in a game.</summary>
public sealed record BlocksLook
{
    /// <summary>The name of the file in the data folder.</summary>
    public const string FileName = "placeholder_blocks.json";

    /// <summary>Gets the format, with which a game reads the file.</summary>
    public static DataFormat<BlocksLook> Format { get; } = new(
        "placeholder-blocks", version: 1, "The colors and sizes of the blocks and lines everywhere in a game.", PlaceholdersJson.Default.BlocksLook);

    /// <summary>Gets the color around the map.</summary>
    [DataValue("Around the map.")]
    public required Color Outside { get; init; }

    /// <summary>Gets the color of the ground of a map.</summary>
    [DataValue("The ground of a map.")]
    public required Color Floor { get; init; }

    /// <summary>Gets the color of walls, solid ground and slopes.</summary>
    [DataValue("Walls, solid ground and slopes.")]
    public required Color Wall { get; init; }

    /// <summary>Gets the color of ledges, through which somebody can jump from below.</summary>
    [DataValue("Ledges, through which somebody can jump from below.")]
    public required Color Ledge { get; init; }

    /// <summary>Gets the color of the player.</summary>
    [DataValue("The player.")]
    public required Color Player { get; init; }

    /// <summary>Gets the color of whoever helps or follows the player.</summary>
    [DataValue("Whoever helps or follows the player.")]
    public required Color Friend { get; init; }

    /// <summary>Gets the color of an enemy that has not noticed the player.</summary>
    [DataValue("An enemy that has not noticed the player.")]
    public required Color CalmEnemy { get; init; }

    /// <summary>Gets the color of an enemy that is after the player.</summary>
    [DataValue("An enemy that is after the player.")]
    public required Color Enemy { get; init; }

    /// <summary>Gets the color of somebody who was just hit.</summary>
    [DataValue("Somebody who was just hit.")]
    public required Color Hit { get; init; }

    /// <summary>Gets the color of things to find, and closed chests.</summary>
    [DataValue("Things to find, and closed chests.")]
    public required Color Thing { get; init; }

    /// <summary>Gets the color of closed doors.</summary>
    [DataValue("Closed doors.")]
    public required Color Door { get; init; }

    /// <summary>Gets the color of swords and arrows.</summary>
    [DataValue("Swords and arrows.")]
    public required Color Weapon { get; init; }

    /// <summary>Gets the color of fireballs and their explosions.</summary>
    [DataValue("Fireballs and their explosions.")]
    public required Color Fire { get; init; }

    /// <summary>Gets the color of lightning.</summary>
    [DataValue("Lightning.")]
    public required Color Lightning { get; init; }

    /// <summary>Gets the color of the area that an attack is going to hit.</summary>
    [DataValue("The area that an attack is going to hit.")]
    public required Color Warning { get; init; }

    /// <summary>Gets the color of the health that is left, in the line above a block.</summary>
    [DataValue("The health that is left, in the line above a block.")]
    public required Color Health { get; init; }

    /// <summary>Gets the color of the health that is gone.</summary>
    [DataValue("The health that is gone.")]
    public required Color LostHealth { get; init; }

    /// <summary>Gets the color of the mark on a block that shows where it faces.</summary>
    [DataValue("The mark on a block that shows where it faces.")]
    public required Color Mark { get; init; }

    /// <summary>Gets how long that mark is, as a share of the smaller side of the block.</summary>
    [DataValue("How long that mark is, as a share of the smaller side of the block.", Minimum = 0.05, Maximum = 1)]
    public required float MarkShare { get; init; }

    /// <summary>Gets how thick lines are, in tiles.</summary>
    [DataValue("How thick lines are, in tiles.", Minimum = 0.01, Maximum = 1)]
    public required float LineTiles { get; init; }
}
