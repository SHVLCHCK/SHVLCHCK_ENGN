// 270102_code
// 270102_documentation
namespace Shvlchck.Graphics.Fonts;

/// <summary>
/// Turns a shape into a picture of how far each pixel is from its edge. Such a picture can be drawn at any size and turned in any way, and its edge
/// stays sharp. It can also have an outline or a raised edge.
/// </summary>
/// <remarks>
/// The distances come from the lower envelope of parabolas, which Felzenszwalb and Huttenlocher described in "Distance Transforms of Sampled
/// Functions". Pixels at the edge are partly covered, and that says where in the pixel the edge is.
/// </remarks>
internal static class EdgeDistances
{
    /// <summary>A distance that no picture has.</summary>
    private const float Far = 1e9f;

    /// <summary>Finds the distances around a shape.</summary>
    /// <param name="coverage">How much of each pixel the shape covers, row by row.</param>
    /// <param name="width">How many pixels are in a row.</param>
    /// <param name="height">How many rows there are.</param>
    /// <param name="reach">How many pixels from the edge the distances go on. Everything farther away is the same.</param>
    /// <returns>A number for each pixel. 0 is far outside, 255 far inside, and the edge is between 127 and 128.</returns>
    public static byte[] Find(ReadOnlySpan<byte> coverage, int width, int height, int reach)
    {
        float[] toInside = new float[width * height];
        float[] toOutside = new float[width * height];

        for (int index = 0; index < coverage.Length; index++)
        {
            float covered = coverage[index] / 255f;

            // How far the edge is from the middle of a pixel that it goes through.
            float inPixel = 0.5f - covered;
            toInside[index] = coverage[index] == 0 ? Far : MathF.Pow(MathF.Max(inPixel, 0f), 2f);
            toOutside[index] = coverage[index] == byte.MaxValue ? Far : MathF.Pow(MathF.Max(-inPixel, 0f), 2f);
        }

        SpreadDistances(toInside, width, height);
        SpreadDistances(toOutside, width, height);
        byte[] distances = new byte[width * height];

        for (int index = 0; index < distances.Length; index++)
        {
            float inside = MathF.Sqrt(toOutside[index]) - MathF.Sqrt(toInside[index]);
            distances[index] = (byte)Math.Clamp(((0.5f + (inside / (2f * reach))) * 255f) + 0.5f, 0f, 255f);
        }

        return distances;
    }

    /// <summary>Replaces each squared distance by the least one that is reached from any pixel.</summary>
    private static void SpreadDistances(float[] squares, int width, int height)
    {
        int longest = Math.Max(width, height);
        float[] line = new float[longest];
        float[] result = new float[longest];
        int[] parabolas = new int[longest];
        float[] borders = new float[longest + 1];

        for (int column = 0; column < width; column++)
        {
            for (int row = 0; row < height; row++)
            {
                line[row] = squares[(row * width) + column];
            }

            SpreadLine(line, result, parabolas, borders, height);

            for (int row = 0; row < height; row++)
            {
                squares[(row * width) + column] = result[row];
            }
        }

        for (int row = 0; row < height; row++)
        {
            squares.AsSpan(row * width, width).CopyTo(line);
            SpreadLine(line, result, parabolas, borders, width);
            result.AsSpan(0, width).CopyTo(squares.AsSpan(row * width, width));
        }
    }

    /// <summary>Does it for one row or column. Each pixel is the lowest point of a parabola, and the lowest parabola at a place wins.</summary>
    private static void SpreadLine(float[] line, float[] result, int[] parabolas, float[] borders, int length)
    {
        int last = 0;
        parabolas[0] = 0;
        borders[0] = float.NegativeInfinity;
        borders[1] = float.PositiveInfinity;

        for (int place = 1; place < length; place++)
        {
            float border = FindBorder(line, parabolas[last], place);

            while (last > 0 && border <= borders[last])
            {
                last--;
                border = FindBorder(line, parabolas[last], place);
            }

            last++;
            parabolas[last] = place;
            borders[last] = border;
            borders[last + 1] = float.PositiveInfinity;
        }

        int current = 0;

        for (int place = 0; place < length; place++)
        {
            while (borders[current + 1] < place)
            {
                current++;
            }

            float way = place - parabolas[current];
            result[place] = (way * way) + line[parabolas[current]];
        }
    }

    /// <summary>Finds where two parabolas cross.</summary>
    private static float FindBorder(float[] line, int left, int right)
    {
        return (line[right] - line[left] + ((float)right * right) - ((float)left * left)) / (2f * (right - left));
    }
}
