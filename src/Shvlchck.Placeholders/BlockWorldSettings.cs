// 270101_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.TopDown;

namespace Shvlchck.Placeholders;

/// <summary>An open world in 3D that is made from a map, and how somebody walks in it. It is a part of the data file of a place in a game.</summary>
public sealed record BlockWorldSettings
{
    /// <summary>Gets how the player walks.</summary>
    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

    /// <summary>Gets how high the block of the player is, in tiles.</summary>
    [DataValue("How high the block of the player is, in tiles.", Minimum = 0.1, Maximum = 5)]
    public required float TilesHigh { get; init; }

    /// <summary>Gets the camera, which follows the player.</summary>
    [DataValue("The camera, which follows the player.")]
    public required FollowCameraSettings Camera { get; init; }

    /// <summary>Gets the color of the ground.</summary>
    [DataValue("The color of the ground.")]
    public required Color Ground { get; init; }

    /// <summary>Gets the color of the walls.</summary>
    [DataValue("The color of the walls.")]
    public required Color Wall { get; init; }

    /// <summary>Gets how high the walls are, in tiles.</summary>
    [DataValue("How high the walls are, in tiles.", Minimum = 0.1, Maximum = 20)]
    public required float WallHeight { get; init; }
}
