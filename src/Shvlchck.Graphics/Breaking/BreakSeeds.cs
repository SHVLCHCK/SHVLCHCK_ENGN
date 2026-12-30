// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Breaking;

/// <summary>Chooses the middles of the pieces for each material. Every place then belongs to the nearest one.</summary>
internal static class BreakSeeds
{
    /// <summary>How many splinters the rings around the hit have, from the inside to the outside. The last one goes on with its number.</summary>
    private static readonly int[] SplintersInRing = [4, 6, 7, 8, 9];

    /// <summary>How far each ring is from the hit, as a part of the longer side.</summary>
    private static readonly float[] RingDistances = [0.09f, 0.24f, 0.46f, 0.74f, 1.05f];

    /// <summary>In a corner, many splinters of a ring are outside. Going around more often gives enough of them everywhere.</summary>
    private const int RoundsAroundHit = 4;

    /// <summary>How far two middles are apart at least, as a part of the way to the hit.</summary>
    private const float SmallestGap = 0.4f;

    /// <summary>Gives how much the edges of the pieces swing, as a part of the shorter side.</summary>
    public static float FindRaggedness(BreakMaterial material)
    {
        return material switch
        {
            BreakMaterial.Clay => 0.16f,
            BreakMaterial.Earth => 0.2f,
            _ => 0f,
        };
    }

    /// <summary>Gives how much a way up counts. Plates of metal are long, and most of all solid ones, which are fewer.</summary>
    public static float FindHeightWeight(BreakMaterial material, bool isSolid)
    {
        return material != BreakMaterial.Metal ? 1f : isSolid ? 0.4f : 0.6f;
    }

    /// <summary>Fills the list with the middles for something flat, or for something solid that breaks all the way through.</summary>
    /// <returns>How many there are.</returns>
    public static int Place(Span<Vector2> seeds, BreakMaterial material, Vector2 size, Vector2 hit, float chance, int mostPieces, bool isSolid)
    {
        BreakChance dice = new(chance);

        return material switch
        {
            BreakMaterial.Glass => PlaceAroundHit(seeds, size, hit, ref dice, mostPieces),
            BreakMaterial.Metal when isSolid => PlaceInRows(seeds, size, ref dice, Math.Clamp(mostPieces / 3, 2, 9), widthForHeight: 0.4f),
            BreakMaterial.Metal => PlaceInRows(seeds, size, ref dice, Math.Clamp(mostPieces * 2 / 3, 2, mostPieces), widthForHeight: 1.3f),
            BreakMaterial.Clay => PlaceInRows(seeds, size, ref dice, Math.Clamp(mostPieces * 2 / 3, 2, mostPieces), widthForHeight: 1f),
            _ => PlaceInRows(seeds, size, ref dice, mostPieces, widthForHeight: 1f),
        };
    }

    /// <summary>Glass has a small piece at the hit, and more and larger ones around it.</summary>
    private static int PlaceAroundHit(Span<Vector2> seeds, Vector2 size, Vector2 hit, ref BreakChance dice, int mostPieces)
    {
        float longSide = MathF.Max(size.X, size.Y);
        Vector2 half = size / 2f;
        int count = 0;

        for (int ring = 0; ring < RingDistances.Length * RoundsAroundHit; ring++)
        {
            float turned = dice.Next() * MathF.Tau;

            for (int splinter = 0; splinter < SplintersInRing[ring % RingDistances.Length] && count < mostPieces; splinter++)
            {
                float angle = turned + ((splinter + (dice.Next() * 0.6f)) / SplintersInRing[ring % RingDistances.Length] * MathF.Tau);
                float distance = RingDistances[ring % RingDistances.Length] * longSide * (0.8f + (dice.Next() * 0.4f));
                Vector2 seed = hit + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance);

                // One that is far outside would leave nothing but a splinter that nobody can see.
                bool isNear = MathF.Abs(seed.X) < half.X * 1.1f && MathF.Abs(seed.Y) < half.Y * 1.1f;

                if (isNear && !IsCrowded(seeds[..count], seed, distance * SmallestGap))
                {
                    seeds[count++] = seed;
                }
            }
        }

        return AddUntilTwo(seeds, count, hit, size);
    }

    private static bool IsCrowded(ReadOnlySpan<Vector2> seeds, Vector2 place, float gap)
    {
        foreach (Vector2 seed in seeds)
        {
            if (Vector2.DistanceSquared(seed, place) < gap * gap)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Spreads the pieces evenly, but none is exactly where one expects it.</summary>
    private static int PlaceInRows(Span<Vector2> seeds, Vector2 size, ref BreakChance dice, int wished, float widthForHeight)
    {
        int columns = Math.Clamp((int)MathF.Round(MathF.Sqrt(wished * size.X / (size.Y * widthForHeight))), 1, wished);
        int rows = Math.Max(wished / columns, 1);
        int count = 0;

        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                float aside = column + (0.5f * (row % 2)) + 0.25f + ((dice.Next() - 0.5f) * 0.75f);
                float up = row + 0.5f + ((dice.Next() - 0.5f) * 0.75f);
                seeds[count++] = (new Vector2(aside / columns, up / rows) - new Vector2(0.5f)) * size;
            }
        }

        return AddUntilTwo(seeds, count, Vector2.Zero, size);
    }

    /// <summary>One piece alone would not look broken.</summary>
    private static int AddUntilTwo(Span<Vector2> seeds, int count, Vector2 near, Vector2 size)
    {
        while (count < 2)
        {
            seeds[count] = near + (size * (count == 0 ? -0.2f : 0.2f));
            count++;
        }

        return count;
    }
}
