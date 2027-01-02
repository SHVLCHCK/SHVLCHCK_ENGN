// 270101_code
// 270101_documentation
using System.Numerics;

namespace Shvlchck.CartoonArt;

/// <summary>Repeats a part, such as one tile of a roof, a stone of a wall or a petal. The same file always gives the same copies.</summary>
internal static class CartoonCopying
{
    private const int MostCopies = 4000;

    private static readonly Matrix4x4 Mirror = Matrix4x4.CreateScale(1f, 1f, -1f);

    /// <summary>Copies a part.</summary>
    /// <param name="first">The part.</param>
    /// <param name="name">Its name, which decides how uneven the copies are.</param>
    /// <param name="copies">How it is repeated.</param>
    /// <param name="isOnLeft">Whether it is the mirrored one of two, whose copies go the other way too.</param>
    /// <param name="findJoint">Gives the number of a copy that has lines of its own.</param>
    /// <exception cref="CartoonFileException">Thrown when there would be too many.</exception>
    public static IEnumerable<SolidCartoonPart> Copy(SolidCartoonPart first, string name, CartoonCopies copies, bool isOnLeft, Func<int, int> findJoint)
    {
        int count = copies.Rows.Aggregate(1, (all, row) => all * row.Count);

        if (count > MostCopies)
        {
            throw new CartoonFileException($"The part '{name}' would have {count} copies. At most {MostCopies} are possible.");
        }

        Vector3 uneven = copies.UnevenPlace is null ? Vector3.Zero : CartoonPartBuilder.ReadPlace(copies.UnevenPlace);

        for (int copy = 0; copy < count; copy++)
        {
            Vector3 aside = new Vector3(GetChance(name, copy, 1), GetChance(name, copy, 2), GetChance(name, copy, 3)) * uneven;
            Matrix4x4 move = FindMove(copies.Rows, copy) * Matrix4x4.CreateTranslation(aside);
            SolidCartoonPart moved = first.Move(isOnLeft ? Mirror * move * Mirror : move);
            yield return moved with
            {
                Lighter = moved.Lighter + (GetChance(name, copy, 4) * (copies.UnevenLight ?? 0f)),
                Joint = copies.HaveLines == true ? findJoint(copy) : moved.Joint,
            };
        }
    }

    /// <summary>The first row counts fastest. A later one repeats everything before it.</summary>
    private static Matrix4x4 FindMove(IReadOnlyList<CartoonCopyRow> rows, int copy)
    {
        Matrix4x4 move = Matrix4x4.Identity;
        int left = copy;

        foreach (CartoonCopyRow row in rows)
        {
            (left, int index) = Math.DivRem(left, row.Count);

            if (row.Turn is float degrees)
            {
                move *= Matrix4x4.CreateRotationY(float.DegreesToRadians(degrees * index));
            }

            Vector3 step = row.Step is null ? Vector3.Zero : CartoonPartBuilder.ReadPlace(row.Step) * index;
            Vector3 everySecond = row.EverySecond is null ? Vector3.Zero : CartoonPartBuilder.ReadPlace(row.EverySecond) * (index % 2);
            move *= Matrix4x4.CreateTranslation(step + everySecond);
        }

        return move;
    }

    /// <summary>Gives a number from -1 to 1 that looks random, but is always the same one.</summary>
    private static float GetChance(string name, int copy, int question)
    {
        uint mixed = 2166136261u;

        foreach (char letter in name)
        {
            mixed = unchecked((mixed ^ letter) * 16777619u);
        }

        mixed = unchecked((mixed ^ (uint)((copy * 31) + question)) * 2654435761u);
        mixed = unchecked((mixed ^ (mixed >> 15)) * 2246822519u);
        mixed = unchecked((mixed ^ (mixed >> 13)) * 3266489917u);
        return ((mixed ^ (mixed >> 16)) / (float)uint.MaxValue * 2f) - 1f;
    }
}
