// 261227_code
// 261227_documentation
namespace Shvlchck.Games.Roadworks.Roads;

/// <summary>A value that changes smoothly along a closed way, such as the height of a road.</summary>
/// <remarks>It never goes above or below the two values that it is between, so a road has no hill that nobody asked for.</remarks>
internal sealed class ClosedCurve
{
    private readonly double length;
    private readonly double[] distances;
    private readonly double[] values;
    private readonly double[] slopes;

    /// <param name="length">How long the way is.</param>
    /// <param name="distances">Where on the way the values are, from the smallest to the largest.</param>
    /// <param name="values">The value at each of these places.</param>
    public ClosedCurve(double length, double[] distances, double[] values)
    {
        this.length = length;
        this.distances = distances;
        this.values = values;
        slopes = [.. Enumerable.Range(0, values.Length).Select(FindSlope)];
    }

    public double GetValue(double distance)
    {
        int first = FindLastUpTo(distances, distance);
        int next = (first + 1) % distances.Length;

        double width = GetWidth(first);
        double share = GetWayAhead(distances[first], distance) / width;
        double rest = 1.0 - share;

        // The usual curve through two values with a slope at each of them.
        return (values[first] * rest * rest * (1.0 + (2.0 * share)))
            + (values[next] * share * share * (3.0 - (2.0 * share)))
            + (slopes[first] * width * share * rest * rest)
            - (slopes[next] * width * share * share * rest);
    }

    /// <summary>Finds the last of some rising numbers that is not above a distance.</summary>
    /// <returns>Its index. Before the first number, it is that of the last one, because the way is closed.</returns>
    public static int FindLastUpTo(double[] risingDistances, double distance)
    {
        for (int index = risingDistances.Length - 1; index >= 0; index--)
        {
            if (risingDistances[index] <= distance)
            {
                return index;
            }
        }

        return risingDistances.Length - 1;
    }

    /// <summary>The slope at a value. At the top of a hill and at the bottom of a dip it is 0, so the curve turns around there.</summary>
    private double FindSlope(int index)
    {
        int before = (index + values.Length - 1) % values.Length;
        double slopeBefore = (values[index] - values[before]) / GetWidth(before);
        double slopeAfter = (values[(index + 1) % values.Length] - values[index]) / GetWidth(index);

        // Between two slopes of the same sign, this mean is close to the smaller one, which keeps the curve between its values.
        return slopeBefore * slopeAfter <= 0.0 ? 0.0 : 2.0 * slopeBefore * slopeAfter / (slopeBefore + slopeAfter);
    }

    private double GetWidth(int index)
    {
        double width = GetWayAhead(distances[index], distances[(index + 1) % distances.Length]);
        return width > 0.0 ? width : length;
    }

    private double GetWayAhead(double from, double to)
    {
        return to >= from ? to - from : to - from + length;
    }
}
