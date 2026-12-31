// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>The contents of <c>placeholder_blocks.json</c>: the colors and sizes of the blocks and lines in all spaces.</summary>
internal sealed record BlocksLook
{
    public const string FileName = "placeholder_blocks.json";

    public static DataFormat<BlocksLook> Format { get; } = new(
        "blocks", version: 1, "The colors and sizes of the blocks and lines in all spaces.", SharedJson.Default.BlocksLook);

    [DataValue("Around the map.")]
    public required Color Outside { get; init; }

    [DataValue("The ground of a map.")]
    public required Color Floor { get; init; }

    [DataValue("Walls, solid ground and slopes.")]
    public required Color Wall { get; init; }

    [DataValue("Ledges, through which somebody can jump from below.")]
    public required Color Ledge { get; init; }

    [DataValue("The player.")]
    public required Color Player { get; init; }

    [DataValue("Whoever helps or follows the player.")]
    public required Color Friend { get; init; }

    [DataValue("An enemy that has not noticed the player.")]
    public required Color CalmEnemy { get; init; }

    [DataValue("An enemy that is after the player.")]
    public required Color Enemy { get; init; }

    [DataValue("Somebody who was just hit.")]
    public required Color Hit { get; init; }

    [DataValue("Things to find, and closed chests.")]
    public required Color Thing { get; init; }

    [DataValue("Closed doors.")]
    public required Color Door { get; init; }

    [DataValue("Swords and arrows.")]
    public required Color Weapon { get; init; }

    [DataValue("Fireballs and their explosions.")]
    public required Color Fire { get; init; }

    [DataValue("Lightning.")]
    public required Color Lightning { get; init; }

    [DataValue("The area that an attack is going to hit.")]
    public required Color Warning { get; init; }

    [DataValue("The health that is left, in the line above a block.")]
    public required Color Health { get; init; }

    [DataValue("The health that is gone.")]
    public required Color LostHealth { get; init; }

    [DataValue("The mark on a block that shows where it faces.")]
    public required Color Mark { get; init; }

    [DataValue("How long that mark is, as a share of the smaller side of the block.", Minimum = 0.05, Maximum = 1)]
    public required float MarkShare { get; init; }

    [DataValue("How thick lines are, in tiles.", Minimum = 0.01, Maximum = 1)]
    public required float LineTiles { get; init; }
}
