// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.MapRooms;

/// <summary>Everything in a room that has the same picture.</summary>
/// <param name="Picture">The name of the picture.</param>
/// <param name="Shape">The shape, in its place in the world.</param>
public sealed record RoomSurface(string Picture, MeshData Shape);

/// <summary>
/// Makes the ground, walls, pillars and holes of a room in 3D from a map that is seen from above. What is where is in the map, and how it looks is in a
/// <see cref="RoomLook"/>. It also turns places of the map into places in the world.
/// </summary>
/// <remarks>
/// Column 0 begins at X = 0, and row 0 at Z = 0. Rows go away from the viewer, so the place (x, y) of the map is at (x, 0, -y) in the world. One tile is
/// 1 long. A <see cref="RoomMeshes"/> draws the shapes.
/// </remarks>
/// <example>
/// <code>
/// RoomMeshes room = new(RoomShapes.Build(map, look), pictures, context.Graphics);
/// Vector3 feet = RoomShapes.ToWorld(hero.Place);
/// </code>
/// </example>
public static class RoomShapes
{
    /// <summary>Makes the shapes of a room.</summary>
    /// <param name="map">The map, seen from above. The viewer is below its first row.</param>
    /// <param name="look">How it looks.</param>
    /// <returns>One shape for each picture, sorted by the name of the picture.</returns>
    /// <exception cref="ArgumentException">Thrown when the tiles of a round hole are not a rectangle.</exception>
    public static IReadOnlyList<RoomSurface> Build(TileMap map, RoomLook look)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(look);
        return new RoomShapeMaker(map, look).Build();
    }

    /// <summary>Puts a place of the map into the world.</summary>
    /// <param name="place">The place, in tiles.</param>
    /// <param name="height">How high it is above the ground.</param>
    /// <returns>The place in the world.</returns>
    public static Vector3 ToWorld(Vector2 place, float height = 0f)
    {
        return new Vector3(place.X, height, -place.Y);
    }

    /// <summary>Turns a place or a direction of the map into one on the ground of the world, as X and Z.</summary>
    /// <param name="place">The place or direction, in tiles.</param>
    /// <returns>X and Z in the world.</returns>
    public static Vector2 ToGround(Vector2 place)
    {
        return new Vector2(place.X, -place.Y);
    }

    /// <summary>Turns a direction in the world into one on the map. How far it goes up does not count.</summary>
    /// <param name="direction">The direction in the world.</param>
    /// <returns>The direction on the map.</returns>
    public static Vector2 ToMap(Vector3 direction)
    {
        return new Vector2(direction.X, -direction.Z);
    }
}
