// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Breaking;

/// <summary>The middles of the pieces of something solid. Every place belongs to the nearest one.</summary>
/// <param name="Places">The middles.</param>
/// <param name="Weights">How much a way in each direction counts. The pieces are longer where it is less.</param>
internal sealed record SolidSeeds(Vector3[] Places, Vector3 Weights)
{
    /// <summary>Chooses the middles for a mesh.</summary>
    public static SolidSeeds Place(MeshData whole, BreakMaterial material, Vector3 hit, float chance, int mostPieces)
    {
        (Vector3 lowest, Vector3 highest) = FindBounds(whole);
        Vector3 size = highest - lowest;
        Vector3 middle = (highest + lowest) / 2f;

        return material is BreakMaterial.Glass or BreakMaterial.Metal
            ? PlaceThroughAll(material, size, middle, hit, chance, mostPieces)
            : PlaceInSpace(material, size, middle, chance, mostPieces);
    }

    /// <summary>Glass and metal break all the way through, so their pieces are placed as for something flat.</summary>
    private static SolidSeeds PlaceThroughAll(
        BreakMaterial material, Vector3 size, Vector3 middle, Vector3 hit, float chance, int mostPieces)
    {
        // Glass breaks along the way of what hit it, and a plate of metal along its thin side.
        int through = material == BreakMaterial.Glass ? FindLongest(Vector3.Abs(hit - middle) / size) : FindShortest(size);
        int right = (through + 1) % 3;
        int up = (through + 2) % 3;

        // The pieces of metal are high, so the longer side is the height.
        if (size[right] > size[up])
        {
            (right, up) = (up, right);
        }

        Span<Vector2> flat = stackalloc Vector2[BreakPattern.MostPieces];
        Vector2 flatSize = new(size[right], size[up]);
        Vector2 flatHit = Vector2.Clamp(new Vector2(hit[right] - middle[right], hit[up] - middle[up]), -flatSize / 2f, flatSize / 2f);
        int count = BreakSeeds.Place(flat, material, flatSize, flatHit, chance, mostPieces, isSolid: true);
        BreakChance dice = new(chance + 1f);
        Vector3[] places = new Vector3[count];

        for (int index = 0; index < count; index++)
        {
            Vector3 place = middle;
            place[right] += flat[index].X;
            place[up] += flat[index].Y;

            // The cuts are not quite straight.
            place[through] += (dice.Next() - 0.5f) * size[through] * 0.3f;
            places[index] = place;
        }

        Vector3 weights = Vector3.One;
        float heightWeight = BreakSeeds.FindHeightWeight(material, isSolid: true);
        weights[up] = heightWeight * heightWeight;
        return new SolidSeeds(places, weights);
    }

    private static SolidSeeds PlaceInSpace(BreakMaterial material, Vector3 size, Vector3 middle, float chance, int mostPieces)
    {
        int wished = material == BreakMaterial.Clay ? Math.Max(mostPieces * 2 / 3, 2) : mostPieces;
        float length = MathF.Cbrt(size.X * size.Y * size.Z / wished);
        int columns = Math.Clamp((int)MathF.Round(size.X / length), 1, wished);
        int rows = Math.Clamp((int)MathF.Round(size.Y / length), 1, Math.Max(wished / columns, 1));
        int layers = Math.Max(wished / (columns * rows), 1);

        if (columns * rows * layers < 2)
        {
            columns = 2;
        }

        BreakChance dice = new(chance);
        Vector3[] places = new Vector3[columns * rows * layers];

        for (int index = 0; index < places.Length; index++)
        {
            int column = index % columns;
            int row = index / columns % rows;
            int layer = index / (columns * rows);
            Vector3 jump = new Vector3(dice.Next(), dice.Next(), dice.Next()) - new Vector3(0.5f);
            Vector3 onGrid = new Vector3(column + (0.25f * (row % 2)), row, layer) + new Vector3(0.45f) + (jump * 0.7f);
            places[index] = middle + (((onGrid / new Vector3(columns, rows, layers)) - new Vector3(0.5f)) * size);
        }

        return new SolidSeeds(places, Vector3.One);
    }

    private static (Vector3 Lowest, Vector3 Highest) FindBounds(MeshData whole)
    {
        Vector3 lowest = new(float.MaxValue);
        Vector3 highest = new(float.MinValue);

        foreach (MeshVertex vertex in whole.Vertices)
        {
            lowest = Vector3.Min(lowest, vertex.Position);
            highest = Vector3.Max(highest, vertex.Position);
        }

        // Something without any thickness would divide by 0.
        return (lowest, Vector3.Max(highest, lowest + new Vector3(0.0001f)));
    }

    private static int FindLongest(Vector3 way)
    {
        return way.Z >= way.X && way.Z >= way.Y ? 2 : way.X >= way.Y ? 0 : 1;
    }

    private static int FindShortest(Vector3 way)
    {
        return way.Z <= way.X && way.Z <= way.Y ? 2 : way.X <= way.Y ? 0 : 1;
    }
}
