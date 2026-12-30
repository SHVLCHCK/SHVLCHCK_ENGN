// 261228_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Fonts;

/// <summary>How much of each pixel a character covers.</summary>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
/// <param name="Left">How many pixels it is to the right of the place where the character starts.</param>
/// <param name="Top">How many pixels it is below the baseline, which is nearly always below 0.</param>
/// <param name="Coverage">One byte for each pixel, in rows from the top. 0 is empty and 255 is covered.</param>
internal sealed record CharacterPicture(int Width, int Height, int Left, int Top, byte[] Coverage);

/// <summary>Turns the outline of a character into pixels with smooth edges.</summary>
/// <remarks>It is taken over from the Soundtrack Editor.</remarks>
internal static class OutlinePainter
{
    /// <summary>Paints an outline.</summary>
    /// <param name="outline">The closed lines around the character.</param>
    /// <param name="pixelsPerUnit">How many pixels one unit of the font is.</param>
    /// <returns>The picture, or null when there is nothing to see, such as for a space.</returns>
    public static CharacterPicture? Paint(List<List<OutlinePoint>> outline, float pixelsPerUnit)
    {
        List<List<Vector2>> shapes = [.. outline.Select(contour => Flatten(contour, pixelsPerUnit)).Where(shape => shape.Count >= 3)];

        if (shapes.Count == 0)
        {
            return null;
        }

        Vector2 least = shapes.SelectMany(shape => shape).Aggregate(Vector2.Min);
        Vector2 most = shapes.SelectMany(shape => shape).Aggregate(Vector2.Max);
        int left = (int)MathF.Floor(least.X);
        int top = (int)MathF.Floor(least.Y);
        int width = (int)MathF.Ceiling(most.X) - left;
        int height = (int)MathF.Ceiling(most.Y) - top;

        if (width <= 0 || height <= 0)
        {
            return null;
        }

        Vector2 corner = new(left, top);
        CoverageMap map = new(width, height);

        foreach (List<Vector2> shape in shapes)
        {
            for (int index = 0; index < shape.Count; index++)
            {
                map.AddEdge(shape[index] - corner, shape[(index + 1) % shape.Count] - corner);
            }
        }

        return new CharacterPicture(width, height, left, top, map.ToBytes());
    }

    /// <summary>Turns curves into short straight lines, in pixels with Y pointing down from the baseline.</summary>
    private static List<Vector2> Flatten(List<OutlinePoint> contour, float scale)
    {
        if (contour.Count == 0)
        {
            return [];
        }

        List<OutlinePoint> points = StartOnLine(contour);
        List<Vector2> result = [];
        Vector2 current = ToPixels(points[0], scale);
        result.Add(current);
        int index = 1;

        while (index <= points.Count)
        {
            OutlinePoint point = points[index % points.Count];
            index++;

            if (point.IsOnLine)
            {
                current = ToPixels(point, scale);
                result.Add(current);
                continue;
            }

            // The curve ends at the next point on the line, or halfway to the next one that it bends towards.
            OutlinePoint next = points[index % points.Count];
            Vector2 bend = ToPixels(point, scale);
            Vector2 end = next.IsOnLine ? ToPixels(next, scale) : (bend + ToPixels(next, scale)) / 2f;
            index += next.IsOnLine ? 1 : 0;
            AddCurve(result, current, bend, end);
            current = end;
        }

        return result;
    }

    /// <summary>Puts a point on the line first. When there is none, the middle between two others is on it.</summary>
    private static List<OutlinePoint> StartOnLine(List<OutlinePoint> contour)
    {
        int first = contour.FindIndex(point => point.IsOnLine);

        if (first >= 0)
        {
            return [.. contour[first..], .. contour[..first]];
        }

        OutlinePoint middle = new((contour[0].X + contour[^1].X) / 2f, (contour[0].Y + contour[^1].Y) / 2f, IsOnLine: true);
        return [middle, .. contour];
    }

    private static void AddCurve(List<Vector2> result, Vector2 start, Vector2 bend, Vector2 end)
    {
        float roundness = (start - (2f * bend) + end).Length();
        int steps = Math.Clamp((int)MathF.Ceiling(MathF.Sqrt(roundness) * 1.5f), 2, 24);

        for (int step = 1; step <= steps; step++)
        {
            float done = step / (float)steps;
            float left = 1f - done;
            result.Add((left * left * start) + (2f * left * done * bend) + (done * done * end));
        }
    }

    private static Vector2 ToPixels(OutlinePoint point, float scale)
    {
        return new Vector2(point.X * scale, -point.Y * scale);
    }
}
