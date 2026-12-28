// 261228_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Fonts;

/// <summary>Finds how much of each pixel is inside closed lines, exactly and not by trying single points.</summary>
/// <remarks>
/// Each line writes down how much it changes the covered part of the pixels it crosses. Adding up a row from the left then gives the
/// covered part of each pixel. Two lines in opposite directions cancel each other out, which makes the hole in an "o".
/// </remarks>
internal sealed class CoverageMap(int width, int height)
{
    /// <summary>A line on the right edge also changes the two pixels after it, which nobody sees.</summary>
    private readonly int rowLength = width + 2;

    private readonly float[] changes = new float[(width + 2) * height];

    /// <summary>Adds a straight line of the outline.</summary>
    public void AddEdge(Vector2 from, Vector2 to)
    {
        if (from.Y == to.Y)
        {
            return;
        }

        float direction = from.Y < to.Y ? 1f : -1f;
        (Vector2 upper, Vector2 lower) = from.Y < to.Y ? (from, to) : (to, from);
        float slope = (lower.X - upper.X) / (lower.Y - upper.Y);
        int lastRow = Math.Min(height, (int)MathF.Ceiling(lower.Y));
        float x = upper.X;

        for (int row = Math.Max(0, (int)upper.Y); row < lastRow; row++)
        {
            float rowPart = Math.Min(row + 1, lower.Y) - Math.Max(row, upper.Y);
            float nextX = x + (slope * rowPart);
            AddToRow(changes.AsSpan(row * rowLength, rowLength), Math.Min(x, nextX), Math.Max(x, nextX), rowPart * direction);
            x = nextX;
        }
    }

    /// <summary>Gives one byte for each pixel. 0 is empty and 255 is covered.</summary>
    public byte[] ToBytes()
    {
        byte[] coverage = new byte[width * height];

        for (int row = 0; row < height; row++)
        {
            float covered = 0f;

            for (int column = 0; column < width; column++)
            {
                covered += changes[(row * rowLength) + column];
                coverage[(row * width) + column] = (byte)Math.Min(255f, (MathF.Abs(covered) * 255f) + 0.5f);
            }
        }

        return coverage;
    }

    /// <summary>Adds the part of a line that is in one row of pixels.</summary>
    /// <param name="row">The changes of the row.</param>
    /// <param name="left">Where the line is farthest to the left.</param>
    /// <param name="right">Where it is farthest to the right.</param>
    /// <param name="amount">How much of the height of the row it goes through. It is below 0 when the line goes up.</param>
    private static void AddToRow(Span<float> row, float left, float right, float amount)
    {
        int first = Math.Clamp((int)MathF.Floor(left), 0, row.Length - 2);
        int last = Math.Clamp((int)MathF.Ceiling(right), first + 1, row.Length - 1);
        float coveredBefore = 0f;

        for (int column = first; column < last; column++)
        {
            float covered = FindCovered(column, left, right) * amount;
            row[column] += covered - coveredBefore;
            coveredBefore = covered;
        }

        row[last] += amount - coveredBefore;
    }

    /// <summary>Finds which part of a pixel is to the right of a line that goes evenly from one side to the other.</summary>
    private static float FindCovered(int column, float left, float right)
    {
        if (right - left < 0.0001f)
        {
            return Math.Clamp(column + 1 - left, 0f, 1f);
        }

        return IntegrateCovered(column + 1 - left, right - left) - IntegrateCovered(column - left, right - left);
    }

    /// <summary>The area to the right of the line up to a distance from its left end.</summary>
    private static float IntegrateCovered(float distance, float lineWidth)
    {
        if (distance <= 0f)
        {
            return 0f;
        }

        return distance >= lineWidth
            ? distance - (lineWidth / 2f)
            : distance * distance / (2f * lineWidth);
    }
}
