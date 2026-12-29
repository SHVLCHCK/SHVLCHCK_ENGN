// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Puts copies that are close to each other next to each other in the list, so that groups of them can be left out.</summary>
internal static class CopySorter
{
    /// <param name="copies">The copies, which are sorted in place. Those in the same square keep their order.</param>
    /// <param name="copiesInGroup">About how many should be in one square of the land.</param>
    public static void PutNeighborsTogether(MeshCopy[] copies, int copiesInGroup)
    {
        if (copies.Length <= copiesInGroup)
        {
            return;
        }

        foreach (ref readonly MeshCopy copy in copies.AsSpan())
        {
            copy.ThrowIfImpossible();
        }

        CopyGroup all = CopyGroup.Around(copies, first: 0);
        int squaresInRow = Math.Max(1, (int)MathF.Sqrt((float)copies.Length / copiesInGroup));
        float squareSize = MathF.Max(2f * all.Radius / squaresInRow, 0.0001f);
        Vector3 corner = all.Center - new Vector3(all.Radius);
        long[] keys = new long[copies.Length];

        for (int index = 0; index < copies.Length; index++)
        {
            Vector3 place = (copies[index].Position - corner) / squareSize;
            int row = (int)place.Z;

            // Every other row goes back, so that the end of one is beside the start of the next.
            int column = row % 2 == 0 ? (int)place.X : squaresInRow - (int)place.X;
            keys[index] = ((((long)row * (squaresInRow + 2)) + column) << 24) | (uint)index;
        }

        Array.Sort(keys, copies);
    }
}
