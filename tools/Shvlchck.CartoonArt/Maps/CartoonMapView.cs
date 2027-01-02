// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.JointedFigures;

namespace Shvlchck.CartoonArt.Maps;

/// <summary>
/// The one scale, view and light of every cartoon for a map that is seen from above. Pictures fit together only because all of them have the same, so no
/// recipe can choose another one.
/// </summary>
/// <remarks>
/// The viewer looks down by about 37 degrees, so the ground shows 3/5 of its depth and a wall 4/5 of its height. That is why a tile is deeper than it is wide
/// here, and a square on the map. Places are lists of three numbers as everywhere in the cartoon tool, but to the right means to the right of the picture.
/// </remarks>
internal static class CartoonMapView
{
    /// <summary>A tile on the map.</summary>
    public const int PixelsPerTile = 96;

    /// <summary>How wide a tile is in the files.</summary>
    public const float TileWidth = 30f;

    /// <summary>How deep a tile is in the files.</summary>
    public const float TileDepth = 50f;

    /// <summary>How much of a depth can be seen.</summary>
    public const float SeenDepth = 0.6f;

    /// <summary>How much of a height can be seen.</summary>
    public const float SeenHeight = 0.8f;

    /// <summary>How many pixels are as long as 1 in the files.</summary>
    public const float PixelsPerUnit = PixelsPerTile / TileWidth;

    private const float DepthForLine = 3f;

    /// <summary>The lines have the color and the widths of our other cartoons.</summary>
    public static CartoonLook Look { get; } = new(
        PixelsPerUnit,
        new CartoonLines { Color = new Color(0.102f, 0.059f, 0.078f), Outside = 3f, Inside = 2f, DepthForLine = DepthForLine },
        LightFrom: 0.7f,
        DarkBelow: 0.2f);

    /// <summary>The light comes from the upper left, and shadows fall to the right and a little down, where they can be seen.</summary>
    public static CartoonSight Sight { get; } = new(
        Vector3.Zero,
        new ViewDirections(new Vector3(SeenHeight, SeenDepth, 0f), Vector3.UnitZ, new Vector3(-SeenDepth, SeenHeight, 0f)),
        Vector3.Normalize(new Vector3(0.5f, 0.78f, -0.38f)),
        new CartoonGround(new Vector3(-0.16f, 1f, -0.38f), new Color(0.07f, 0.09f, 0.16f, 0.3f)));

    /// <summary>Gives the move from the middle of a tile to the middle of another one.</summary>
    /// <param name="columns">How many tiles to the right.</param>
    /// <param name="rows">How many tiles up on the map.</param>
    public static Matrix4x4 MoveByTiles(int columns, int rows)
    {
        return Matrix4x4.CreateTranslation(-rows * TileDepth, 0f, columns * TileWidth);
    }

    /// <summary>Gives where a place is on the picture, seen from its middle and as long as in the files. Y counts down.</summary>
    public static Vector2 FindOnPicture(Vector3 place)
    {
        return new Vector2(Vector3.Dot(place, Sight.Directions.Right), -Vector3.Dot(place, Sight.Directions.Up));
    }
}
