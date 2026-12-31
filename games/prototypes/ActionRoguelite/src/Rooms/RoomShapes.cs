// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.ActionRoguelite.Rooms;

/// <summary>Everything in a room that has the same picture.</summary>
/// <param name="Picture">The name of the picture.</param>
/// <param name="Shape">The shape, in its place in the world.</param>
internal sealed record RoomSurface(string Picture, MeshData Shape);

/// <summary>
/// Makes the ground, walls, pillars and holes of a room from a map that is seen from above. It knows no game: what is where is in the
/// map, and how it looks is in a <see cref="RoomLook"/>.
/// </summary>
/// <remarks>
/// Column 0 begins at X = 0, and row 0 at Z = 0. Rows go away from the viewer, so the place (x, y) of the map is at (x, 0, -y) in the world.
/// </remarks>
internal sealed class RoomShapes
{
    /// <summary>Each tile of ground has this many squares in each direction, so that it can get darker softly near a wall.</summary>
    private const int SquaresPerTile = 4;

    /// <summary>How dark a hole is just below its edge.</summary>
    private const float DarknessBelowEdge = 0.45f;

    private static readonly (int Column, int Row)[] Neighbors = [(0, -1), (1, 0), (0, 1), (-1, 0)];

    private readonly RoomTiles tiles;
    private readonly RoomLook look;
    private readonly Dictionary<string, SurfaceBuilder> builders = [];

    private RoomShapes(RoomTiles tiles, RoomLook look)
    {
        this.tiles = tiles;
        this.look = look;
    }

    /// <summary>Makes the shapes of a room.</summary>
    /// <param name="map">The map.</param>
    /// <param name="look">How it looks.</param>
    /// <returns>One shape for each picture, sorted by the name of the picture.</returns>
    /// <exception cref="ArgumentException">Thrown when the tiles of a round hole are not a rectangle.</exception>
    public static IReadOnlyList<RoomSurface> Build(TileMap map, RoomLook look)
    {
        RoomShapes shapes = new(new RoomTiles(map, look), look);

        for (int row = 0; row < map.Rows; row++)
        {
            for (int column = 0; column < map.Columns; column++)
            {
                shapes.AddTile(column, row);
            }
        }

        foreach (RoundHole hole in RoundHole.FindAll(shapes.tiles))
        {
            hole.AddTo(shapes);
        }

        foreach (GroundPatch patch in GroundPatch.FindAll(shapes.tiles))
        {
            patch.AddTo(shapes);
        }

        return [.. shapes.builders.OrderBy(builder => builder.Key, StringComparer.Ordinal).Select(builder => new RoomSurface(builder.Key, builder.Value.Create()))];
    }

    /// <summary>Puts a place of the map into the world.</summary>
    public static Vector3 ToWorld(Vector2 place, float height = 0f)
    {
        return new Vector3(place.X, height, -place.Y);
    }

    /// <summary>Turns a place or a direction of the map into one on the ground of the world, as X and Z.</summary>
    public static Vector2 ToGround(Vector2 place)
    {
        return new Vector2(place.X, -place.Y);
    }

    /// <summary>Turns a direction in the world into one on the map. How far it goes up does not count.</summary>
    public static Vector2 ToMap(Vector3 direction)
    {
        return new Vector2(direction.X, -direction.Z);
    }

    /// <summary>Gives the builder for everything with a certain picture.</summary>
    public SurfaceBuilder GetBuilder(string picture)
    {
        if (!builders.TryGetValue(picture, out SurfaceBuilder? builder))
        {
            builder = new SurfaceBuilder(look.TilesPerPicture);
            builders.Add(picture, builder);
        }

        return builder;
    }

    /// <summary>Gives how bright the ground is at a place, from 0 to 1.</summary>
    public float GetGroundBrightness(Vector2 place)
    {
        return 1f - GetCornerDarkness(tiles.FindDistanceToWall(place));
    }

    private float GetCornerDarkness(float distance)
    {
        float closeness = MathF.Max(1f - (distance / look.Corners.Reach), 0f);
        return look.Corners.Darkness * closeness * closeness;
    }

    private void AddTile(int column, int row)
    {
        RoomTile tile = tiles.Get(column, row);

        if (tile.IsHigh)
        {
            AddHighTop(column, row, tile);
        }
        else if (!tile.IsRoundHole)
        {
            AddGround(column, row, tile);
        }

        foreach ((int columnsAside, int rowsAside) in Neighbors)
        {
            AddSide(column, row, tile, (columnsAside, rowsAside));
        }
    }

    private void AddGround(int column, int row, RoomTile tile)
    {
        SurfaceBuilder builder = GetBuilder(tile.Top);
        const float Size = 1f / SquaresPerTile;

        for (int index = 0; index < SquaresPerTile * SquaresPerTile; index++)
        {
            Vector2 corner = new(column + (index % SquaresPerTile * Size), row + (index / SquaresPerTile * Size));
            AddLevel(builder, corner, new Vector2(Size), tile.Height, place => tile.Height < 0f ? 0f : GetGroundBrightness(place));
        }
    }

    /// <summary>The upper side of a wall is darker, except for its edges where it goes down.</summary>
    private void AddHighTop(int column, int row, RoomTile tile)
    {
        SurfaceBuilder builder = GetBuilder(tile.Top);
        float edge = look.Edges.Width;
        ReadOnlySpan<float> borders = [0f, edge, 1f - edge, 1f];

        for (int down = 0; down < borders.Length - 1; down++)
        {
            for (int across = 0; across < borders.Length - 1; across++)
            {
                Vector2 size = new(borders[across + 1] - borders[across], borders[down + 1] - borders[down]);

                if (size.X <= 0f || size.Y <= 0f)
                {
                    continue;
                }

                // The middle one of the nine squares has no edge, and one in a corner has up to two.
                bool isEdge = IsLower(column + across - 1, row, tile) || IsLower(column, row + down - 1, tile)
                    || IsLower(column + across - 1, row + down - 1, tile);
                float brightness = isEdge ? 1f : 1f - look.Edges.DarknessInside;
                AddLevel(builder, new Vector2(column + borders[across], row + borders[down]), size, tile.Height, _ => brightness);
            }
        }
    }

    private bool IsLower(int column, int row, RoomTile tile)
    {
        return tiles.Get(column, row).Height < tile.Height;
    }

    /// <summary>Adds what can be seen of a side: only as much as is higher than the neighbor.</summary>
    private void AddSide(int column, int row, RoomTile tile, (int Columns, int Rows) toNeighbor)
    {
        RoomTile neighbor = tiles.Get(column + toNeighbor.Columns, row + toNeighbor.Rows);

        if (neighbor.Height >= tile.Height)
        {
            return;
        }

        bool isOutside = !tiles.Contains(column + toNeighbor.Columns, row + toNeighbor.Rows);
        Vector2 outward = new(toNeighbor.Columns, toNeighbor.Rows);
        Vector2 middle = new Vector2(column + 0.5f, row + 0.5f) + (outward / 2f);

        // Below the ground, the sides belong to the hole, and above it to the wall.
        if (neighbor.Height < 0f)
        {
            float top = MathF.Min(tile.Height, 0f);
            float depth = -neighbor.Height;
            AddUpright(GetBuilder(neighbor.Sides), middle, outward, neighbor.Height, top, height => (1f - DarknessBelowEdge) * (1f + (height / depth)));
        }

        if (tile.Height > 0f)
        {
            float bottom = MathF.Max(neighbor.Height, 0f);
            float bend = MathF.Min(bottom + look.Corners.Reach, tile.Height);
            float darkness = isOutside ? look.Corners.DarknessOutside : look.Corners.Darkness;
            SurfaceBuilder builder = GetBuilder(tile.Sides);
            float darknessAtBend = isOutside ? darkness * (1f - (bend / tile.Height)) : 0f;
            AddUpright(builder, middle, outward, bottom, bend, height => 1f - (height > bottom ? darknessAtBend : darkness));
            AddUpright(builder, middle, outward, bend, tile.Height, height => 1f - (height > bend ? 0f : darknessAtBend));
        }
    }

    private static void AddLevel(SurfaceBuilder builder, Vector2 corner, Vector2 size, float height, Func<Vector2, float> getBrightness)
    {
        ReadOnlySpan<Vector2> places = [corner, corner + new Vector2(size.X, 0f), corner + size, corner + new Vector2(0f, size.Y)];
        Span<SurfaceCorner> corners = stackalloc SurfaceCorner[places.Length];

        for (int index = 0; index < places.Length; index++)
        {
            corners[index] = SurfaceCorner.OnGround(ToWorld(places[index], height), getBrightness(places[index]));
        }

        builder.AddFlat(corners);
    }

    private static void AddUpright(SurfaceBuilder builder, Vector2 middle, Vector2 outward, float bottom, float top, Func<float, float> getBrightness)
    {
        if (top <= bottom)
        {
            return;
        }

        // Seen from outside, this is the way to the right.
        Vector2 toRight = new(-outward.Y, outward.X);
        Vector2 left = middle - (toRight / 2f);
        Vector2 right = middle + (toRight / 2f);
        float along = Vector2.Dot(left, toRight);

        builder.AddFlat(
        [
            new SurfaceCorner(ToWorld(left, bottom), new Vector2(along, -bottom), getBrightness(bottom)),
            new SurfaceCorner(ToWorld(right, bottom), new Vector2(along + 1f, -bottom), getBrightness(bottom)),
            new SurfaceCorner(ToWorld(right, top), new Vector2(along + 1f, -top), getBrightness(top)),
            new SurfaceCorner(ToWorld(left, top), new Vector2(along, -top), getBrightness(top)),
        ]);
    }
}
