// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>How much of a map the picture shows, and how it follows the player. It is a part of the data file of a place in a game.</summary>
public sealed record LevelViewSettings
{
    /// <summary>Gets how many tiles the picture is wide at least.</summary>
    [DataValue("How many tiles the picture is wide at least.", Minimum = 5, Maximum = 200)]
    public required float TilesWide { get; init; }

    /// <summary>Gets how many tiles the picture is high.</summary>
    [DataValue("How many tiles the picture is high.", Minimum = 5, Maximum = 200)]
    public required float TilesHigh { get; init; }

    /// <summary>Gets how the view follows the player.</summary>
    [DataValue("How the view follows the player.")]
    public required LevelCameraSettings Camera { get; init; }

    /// <summary>Makes the camera that follows somebody.</summary>
    /// <param name="mapSize">How many tiles the map is wide and high.</param>
    /// <param name="feet">Where the player is at first: the middle of the lower side.</param>
    /// <param name="stepsPerSecond">How many steps make one second, which is <c>stepsPerSecond</c> in <c>game.json</c>.</param>
    /// <returns>The camera, which already shows the player.</returns>
    public LevelCamera CreateCamera(Vector2 mapSize, Vector2 feet, int stepsPerSecond)
    {
        Camera view = new() { ViewHeight = TilesHigh, MinimumViewWidth = TilesWide };
        return new LevelCamera(Camera, view, mapSize, feet, stepsPerSecond);
    }
}
