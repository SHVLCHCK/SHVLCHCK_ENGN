// 261231_code
// 261231_documentation
using System.Numerics;

namespace Shvlchck.MapRooms;

/// <summary>
/// Tiles with other ground, such as soft earth, as one patch with a round and uneven edge. The tiles can have any shape together.
/// </summary>
/// <remarks>
/// Between the middles of the tiles, the patch fades from 1 to 0 like a hill. Its edge is where the hill is half as high, which is a
/// straight line along the sides of tiles and round at their corners.
/// </remarks>
internal sealed class GroundPatch
{
    private const int SquaresPerTile = 8;
    private const float Edge = 0.5f;

    /// <summary>High enough above each other not to flicker, and too low to be seen.</summary>
    private const float RimHeight = 0.005f;
    private const float PatchHeight = 0.01f;

    /// <summary>How many hills of unevenness there are along one tile.</summary>
    private const float HillsPerTile = 3f;

    private readonly RoomTiles tiles;
    private readonly RoomTile tile;
    private readonly RoomPatch patch;

    private GroundPatch(RoomTiles tiles, RoomTile tile, RoomPatch patch)
    {
        this.tiles = tiles;
        this.tile = tile;
        this.patch = patch;
    }

    /// <summary>Finds the patches of a room, one for each kind of mark.</summary>
    public static IEnumerable<GroundPatch> FindAll(RoomTiles tiles)
    {
        HashSet<string> found = [];

        for (int row = 0; row < tiles.Rows; row++)
        {
            for (int column = 0; column < tiles.Columns; column++)
            {
                if (tiles.Get(column, row) is { Patch: RoomPatch patch, Mark: string mark } tile && found.Add(mark))
                {
                    yield return new GroundPatch(tiles, tile, patch);
                }
            }
        }
    }

    /// <summary>Lays the patch on the ground.</summary>
    public void AddTo(RoomShapeMaker shapes)
    {
        RoomSurfaceBuilder builder = shapes.GetBuilder(patch.Picture);

        // A dark patch that is a little larger looks like a rim.
        if (patch.RimWidth > 0f)
        {
            AddLayer(builder, Edge - patch.RimWidth, RimHeight, place => shapes.GetGroundBrightness(place) * (1f - patch.RimDarkness));
        }

        AddLayer(builder, Edge, PatchHeight, shapes.GetGroundBrightness);
    }

    private void AddLayer(RoomSurfaceBuilder builder, float edge, float height, Func<Vector2, float> getBrightness)
    {
        const float Size = 1f / SquaresPerTile;

        for (int down = 0; down < tiles.Rows * SquaresPerTile; down++)
        {
            for (int across = 0; across < tiles.Columns * SquaresPerTile; across++)
            {
                Vector2 corner = new Vector2(across, down) * Size;
                PatchPoint first = Look(corner);
                PatchPoint second = Look(corner + new Vector2(Size, 0f));
                PatchPoint third = Look(corner + new Vector2(Size, Size));
                PatchPoint fourth = Look(corner + new Vector2(0f, Size));
                AddPart(builder, [first, second, third], edge, height, getBrightness);
                AddPart(builder, [first, third, fourth], edge, height, getBrightness);
            }
        }
    }

    /// <summary>Adds the part of a triangle that is inside the edge.</summary>
    private static void AddPart(
        RoomSurfaceBuilder builder, ReadOnlySpan<PatchPoint> triangle, float edge, float height, Func<Vector2, float> getBrightness)
    {
        List<RoomSurfaceCorner> corners = [];

        for (int index = 0; index < triangle.Length; index++)
        {
            PatchPoint point = triangle[index];
            PatchPoint next = triangle[(index + 1) % triangle.Length];

            if (point.Hill >= edge)
            {
                AddCorner(point.Place);
            }

            if (point.Hill >= edge != next.Hill >= edge)
            {
                AddCorner(Vector2.Lerp(point.Place, next.Place, (edge - point.Hill) / (next.Hill - point.Hill)));
            }
        }

        if (corners.Count >= triangle.Length)
        {
            builder.AddFlat([.. corners]);
        }

        void AddCorner(Vector2 place)
        {
            corners.Add(RoomSurfaceCorner.OnGround(RoomShapes.ToWorld(place, height), getBrightness(place)));
        }
    }

    private PatchPoint Look(Vector2 place)
    {
        // The hill is known in the middles of the tiles, and in between it is mixed from the four around the place.
        Vector2 fromMiddles = place - new Vector2(0.5f);
        int column = (int)MathF.Floor(fromMiddles.X);
        int row = (int)MathF.Floor(fromMiddles.Y);
        Vector2 share = fromMiddles - new Vector2(column, row);
        float near = float.Lerp(GetHill(column, row), GetHill(column + 1, row), share.X);
        float far = float.Lerp(GetHill(column, row + 1), GetHill(column + 1, row + 1), share.X);
        float hill = float.Lerp(near, far, share.Y);

        // Only the edge gets uneven. Far inside and outside, the hill stays 1 and 0.
        float unevenness = GetUnevenness(place * HillsPerTile) * patch.Unevenness;
        return new PatchPoint(place, hill + (unevenness * 4f * hill * (1f - hill)));
    }

    private float GetHill(int column, int row)
    {
        return tiles.Get(column, row).Mark == tile.Mark ? 1f : 0f;
    }

    /// <summary>A number from -1 to 1 that changes softly from place to place, and is always the same at the same place.</summary>
    private static float GetUnevenness(Vector2 place)
    {
        return (MathF.Sin(place.X * 2.3f) + MathF.Sin((place.Y * 2.9f) + 1.3f) + MathF.Sin(((place.X + place.Y) * 1.7f) + 4.1f)) / 3f;
    }

    /// <summary>A place on the ground, and how far inside the patch it is.</summary>
    private readonly record struct PatchPoint(Vector2 Place, float Hill);
}
