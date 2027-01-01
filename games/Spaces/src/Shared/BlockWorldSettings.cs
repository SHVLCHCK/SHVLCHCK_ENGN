// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>An open world in 3D that is made from a map, and how somebody walks in it. It is a part of the data file of a space.</summary>
internal sealed record BlockWorldSettings
{
    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

    [DataValue("How high the block of the player is, in tiles.", Minimum = 0.1, Maximum = 5)]
    public required float TilesHigh { get; init; }

    [DataValue("The camera, which follows the player.")]
    public required FollowCameraSettings Camera { get; init; }

    [DataValue("The color of the ground.")]
    public required Color Ground { get; init; }

    [DataValue("The color of the walls.")]
    public required Color Wall { get; init; }

    [DataValue("How high the walls are, in tiles.", Minimum = 0.1, Maximum = 20)]
    public required float WallHeight { get; init; }
}
