// 261231_code
// 261231_documentation
using System.Numerics;

namespace Shvlchck.MapRooms;

/// <summary>A round hole with a rim that fills a rectangle of tiles.</summary>
internal sealed class RoundHole
{
    /// <summary>How many corners the circle has. A corner of the rectangle can always be one of them, because it can be divided by 8.</summary>
    private const int Sides = 48;

    /// <summary>The level ground reaches a little farther in than the rim begins, so that no gap can show between them.</summary>
    private const float Overlap = 0.02f;

    private readonly Vector2 middle;
    private readonly Vector2 half;
    private readonly RoomTile tile;
    private readonly RoomHole hole;
    private readonly RoomRim rim;

    private RoundHole(Vector2 firstCorner, Vector2 lastCorner, RoomTile tile, RoomHole hole, RoomRim rim)
    {
        middle = (firstCorner + lastCorner) / 2f;
        half = (lastCorner - firstCorner) / 2f;
        this.tile = tile;
        this.hole = hole;
        this.rim = rim;
    }

    /// <summary>Finds all round holes of a room.</summary>
    /// <exception cref="ArgumentException">Thrown when the tiles of one are not a rectangle.</exception>
    public static IEnumerable<RoundHole> FindAll(RoomTiles tiles)
    {
        HashSet<(int Column, int Row)> found = [];

        for (int row = 0; row < tiles.Rows; row++)
        {
            for (int column = 0; column < tiles.Columns; column++)
            {
                if (tiles.Get(column, row) is { Hole: { RoundRim: RoomRim rim } hole } tile && !found.Contains((column, row)))
                {
                    yield return Find(tiles, column, row, found, new HoleKind(tile, hole, rim));
                }
            }
        }
    }

    /// <summary>Adds the ground around the hole, its rim and its depth.</summary>
    public void AddTo(RoomShapeMaker shapes)
    {
        const float BrightnessAtRim = 0.6f;
        RoomSurfaceBuilder ground = shapes.GetBuilder(tile.Top);
        RoomSurfaceBuilder rimBuilder = shapes.GetBuilder(rim.Picture);
        RoomSurfaceBuilder sides = shapes.GetBuilder(tile.Sides);
        Vector2 inner = half - new Vector2(rim.Width);

        RoomSurfaceCorner[] onRectangle = CreateLine(FindOnRectangle, 0f, shapes.GetGroundBrightness);
        RoomSurfaceCorner[] belowRim = CreateLine(angle => FindOnCircle(angle, half - new Vector2(Overlap)), 0f, shapes.GetGroundBrightness);
        ground.AddStrip(onRectangle, belowRim);

        RoomSurfaceCorner[] outerRim = CreateLine(angle => FindOnCircle(angle, half), 0f, shapes.GetGroundBrightness);
        RoomSurfaceCorner[] topOfRim = CreateLine(angle => FindOnCircle(angle, (half + inner) / 2f), rim.Height, _ => 1f);
        RoomSurfaceCorner[] innerRim = CreateLine(angle => FindOnCircle(angle, inner), 0f, _ => BrightnessAtRim);
        rimBuilder.AddStrip(outerRim, topOfRim);
        rimBuilder.AddStrip(topOfRim, innerRim);

        RoomSurfaceCorner[] bottom = CreateLine(angle => FindOnCircle(angle, inner), -hole.Depth, _ => 0f);
        sides.AddStrip(Unroll(innerRim), Unroll(bottom));
        sides.AddStrip(bottom, CreateLine(_ => middle, -hole.Depth, _ => 0f));
    }

    private static RoundHole Find(RoomTiles tiles, int column, int row, HashSet<(int Column, int Row)> found, HoleKind kind)
    {
        // The first tile is the lower left one, so a rectangle can only reach to the right and up.
        int endColumn = column;
        int endRow = row;

        while (tiles.Get(endColumn, row).Mark == kind.Tile.Mark)
        {
            endColumn++;
        }

        while (tiles.Get(column, endRow).Mark == kind.Tile.Mark)
        {
            endRow++;
        }

        for (int nearRow = row - 1; nearRow <= endRow; nearRow++)
        {
            for (int nearColumn = column - 1; nearColumn <= endColumn; nearColumn++)
            {
                bool isInside = nearColumn >= column && nearColumn < endColumn && nearRow >= row && nearRow < endRow;
                bool isCorner = (nearColumn < column || nearColumn == endColumn) && (nearRow < row || nearRow == endRow);

                // Two holes may touch at a corner.
                if (!isCorner && isInside != (tiles.Get(nearColumn, nearRow).Mark == kind.Tile.Mark))
                {
                    throw new ArgumentException(
                        $"The tiles '{kind.Tile.Mark}' around column {column} and row {row}, counted from the lower left corner, are not a rectangle, "
                            + "so no round hole fits into them. Change the map, or leave out 'roundRim'.");
                }

                if (isInside)
                {
                    found.Add((nearColumn, nearRow));
                }
            }
        }

        return new RoundHole(new Vector2(column, row), new Vector2(endColumn, endRow), kind.Tile, kind.Hole, kind.Rim);
    }

    /// <summary>The way around the hole once, counterclockwise as seen from above, so that each inner line is to the left of the outer one.</summary>
    private static RoomSurfaceCorner[] CreateLine(Func<float, Vector2> findPlace, float height, Func<Vector2, float> getBrightness)
    {
        RoomSurfaceCorner[] line = new RoomSurfaceCorner[Sides + 1];

        for (int index = 0; index <= Sides; index++)
        {
            Vector2 place = findPlace(index % Sides * MathF.Tau / Sides);
            line[index] = RoomSurfaceCorner.OnGround(RoomShapes.ToWorld(place, height), getBrightness(place));
        }

        return line;
    }

    /// <summary>Lays the picture along the round side of the hole, and not from above.</summary>
    private RoomSurfaceCorner[] Unroll(RoomSurfaceCorner[] line)
    {
        float around = MathF.Tau * (half.X + half.Y) / 2f;
        return [.. line.Select((corner, index) => corner with { OnPicture = new Vector2(around * index / Sides, -corner.Place.Y) })];
    }

    private Vector2 FindOnCircle(float angle, Vector2 size)
    {
        (float sine, float cosine) = MathF.SinCos(angle);
        return middle + (new Vector2(cosine, sine) * size);
    }

    /// <summary>Goes from the middle of the hole through a corner of the circle to the edge of the rectangle.</summary>
    private Vector2 FindOnRectangle(float angle)
    {
        (float sine, float cosine) = MathF.SinCos(angle);
        float longer = MathF.Max(MathF.Abs(sine), MathF.Abs(cosine));
        return middle + (new Vector2(cosine, sine) / longer * half);
    }

    private readonly record struct HoleKind(RoomTile Tile, RoomHole Hole, RoomRim Rim);
}
