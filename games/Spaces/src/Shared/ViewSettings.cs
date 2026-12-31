// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>How much of a map the picture shows, and how it follows the player. It is a part of the data file of a space.</summary>
internal sealed record ViewSettings
{
    [DataValue("How many tiles the picture is wide at least.", Minimum = 5, Maximum = 200)]
    public required float TilesWide { get; init; }

    [DataValue("How many tiles the picture is high.", Minimum = 5, Maximum = 200)]
    public required float TilesHigh { get; init; }

    [DataValue("How the view follows the player.")]
    public required LevelCameraSettings Camera { get; init; }

    public LevelCamera CreateCamera(TileMap map, Vector2 feet, int stepsPerSecond)
    {
        Camera view = new() { ViewHeight = TilesHigh, MinimumViewWidth = TilesWide };
        return new LevelCamera(Camera, view, new Vector2(map.Columns, map.Rows), feet, stepsPerSecond);
    }
}
