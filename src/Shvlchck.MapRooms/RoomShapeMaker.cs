// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.MapRooms;

/// <summary>Makes the shapes of one room for <see cref="RoomShapes"/>.</summary>
internal sealed class RoomShapeMaker
{
    /// <summary>Each tile of ground has this many squares in each direction, so that it can get darker softly near a wall.</summary>
    private const int SquaresPerTile = 4;

    /// <summary>How dark a hole is just below its edge.</summary>
    private const float DarknessBelowEdge = 0.45f;

    private static readonly (int Column, int Row)[] Neighbors = [(0, -1), (1, 0), (0, 1), (-1, 0)];

    private readonly RoomTiles tiles;
    private readonly RoomLook look;
    private readonly Dictionary<string, RoomSurfaceBuilder> builders = [];

    /// <param name="map">The map.</param>
    /// <param name="look">How the room looks.</param>
    public RoomShapeMaker(TileMap map, RoomLook look)
    {
        tiles = new RoomTiles(map, look);
        this.look = look;
    }

    /// <summary>Gives one shape for each picture, sorted by the name of the picture.</summary>
    /// <exception cref="ArgumentException">Thrown when the tiles of a round hole are not a rectangle.</exception>
    public IReadOnlyList<RoomSurface> Build()
    {
        for (int row = 0; row < tiles.Rows; row++)
        {
            for (int column = 0; column < tiles.Columns; column++)
            {
                AddTile(column, row);
            }
        }

        foreach (RoundHole hole in RoundHole.FindAll(tiles))
        {
            hole.AddTo(this);
        }

        foreach (GroundPatch patch in GroundPatch.FindAll(tiles))
        {
            patch.AddTo(this);
        }

        return [.. builders.OrderBy(builder => builder.Key, StringComparer.Ordinal).Select(builder => new RoomSurface(builder.Key, builder.Value.Create()))];
    }

    /// <summary>Gives the builder for everything with a certain picture.</summary>
    public RoomSurfaceBuilder GetBuilder(string picture)
    {
        if (!builders.TryGetValue(picture, out RoomSurfaceBuilder? builder))
        {
            builder = new RoomSurfaceBuilder(look.TilesPerPicture);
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
        RoomSurfaceBuilder builder = GetBuilder(tile.Top);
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
        RoomSurfaceBuilder builder = GetBuilder(tile.Top);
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
            RoomSurfaceBuilder builder = GetBuilder(tile.Sides);
            float darknessAtBend = isOutside ? darkness * (1f - (bend / tile.Height)) : 0f;
            AddUpright(builder, middle, outward, bottom, bend, height => 1f - (height > bottom ? darknessAtBend : darkness));
            AddUpright(builder, middle, outward, bend, tile.Height, height => 1f - (height > bend ? 0f : darknessAtBend));
        }
    }

    private static void AddLevel(RoomSurfaceBuilder builder, Vector2 corner, Vector2 size, float height, Func<Vector2, float> getBrightness)
    {
        ReadOnlySpan<Vector2> places = [corner, corner + new Vector2(size.X, 0f), corner + size, corner + new Vector2(0f, size.Y)];
        Span<RoomSurfaceCorner> corners = stackalloc RoomSurfaceCorner[places.Length];

        for (int index = 0; index < places.Length; index++)
        {
            corners[index] = RoomSurfaceCorner.OnGround(RoomShapes.ToWorld(places[index], height), getBrightness(places[index]));
        }

        builder.AddFlat(corners);
    }

    private static void AddUpright(RoomSurfaceBuilder builder, Vector2 middle, Vector2 outward, float bottom, float top, Func<float, float> getBrightness)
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
            new RoomSurfaceCorner(RoomShapes.ToWorld(left, bottom), new Vector2(along, -bottom), getBrightness(bottom)),
            new RoomSurfaceCorner(RoomShapes.ToWorld(right, bottom), new Vector2(along + 1f, -bottom), getBrightness(bottom)),
            new RoomSurfaceCorner(RoomShapes.ToWorld(right, top), new Vector2(along + 1f, -top), getBrightness(top)),
            new RoomSurfaceCorner(RoomShapes.ToWorld(left, top), new Vector2(along, -top), getBrightness(top)),
        ]);
    }
}
