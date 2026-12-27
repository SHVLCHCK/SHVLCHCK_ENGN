// 261227_code
// 261227_documentation
namespace Shvlchck.Measuring;

/// <summary>A result that was measured with a number of games, and how far away the true one can be.</summary>
/// <param name="Value">The result, usually of 100 games.</param>
/// <param name="Lowest">In 95 of 100 measurements the true result is not below this.</param>
/// <param name="Highest">In 95 of 100 measurements the true result is not above this.</param>
/// <param name="Count">How many games counted.</param>
public readonly record struct MeasuredShare(double Value, double Lowest, double Highest, int Count)
{
    /// <summary>How many standard errors away from the result 95 of 100 measurements are.</summary>
    private const double Width = 1.96;

    /// <summary>Measures for how many of 100 games something is true, such as that somebody wins.</summary>
    /// <remarks>
    /// It uses the interval of Wilson. Unlike the simple one, it does not say that something never happens because it did not happen in
    /// the games that were played.
    /// </remarks>
    /// <param name="yes">For how many games it was true.</param>
    /// <param name="count">How many games there were.</param>
    /// <returns>The share.</returns>
    public static MeasuredShare OfYesAndNo(int yes, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(yes);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(yes, count);

        if (count == 0)
        {
            return new MeasuredShare(0, 0, 100, 0);
        }

        double share = (double)yes / count;
        double square = Width * Width / count;
        double middle = (share + (square / 2)) / (1 + square);
        double reach = Width * Math.Sqrt((share * (1 - share) / count) + (square / count / 4)) / (1 + square);
        return new MeasuredShare(share * 100, Math.Max(middle - reach, 0) * 100, Math.Min(middle + reach, 1) * 100, count);
    }

    /// <summary>Measures how much one sum is, for 100 of another one, when both come from the same games.</summary>
    /// <param name="parts">What each game adds to the first sum.</param>
    /// <param name="wholes">What each game adds to the second one, in the same order.</param>
    /// <returns>The share. No game counts when the second sum is 0.</returns>
    /// <exception cref="ArgumentException">Thrown when one list is longer than the other.</exception>
    public static MeasuredShare OfRatio(IReadOnlyList<double> parts, IReadOnlyList<double> wholes)
    {
        ArgumentNullException.ThrowIfNull(parts);
        ArgumentNullException.ThrowIfNull(wholes);

        if (parts.Count != wholes.Count)
        {
            throw new ArgumentException($"There are {parts.Count} parts and {wholes.Count} wholes, but both must be from the same games.", nameof(wholes));
        }

        double averageWhole = wholes.DefaultIfEmpty().Average();

        if (averageWhole == 0)
        {
            return new MeasuredShare(0, double.NegativeInfinity, double.PositiveInfinity, 0);
        }

        double ratio = parts.Average() / averageWhole;

        // What a game has more or less than the ratio says is 0 on average, so its spread is the spread of the ratio.
        MeasuredShare rest = OfAverage([.. parts.Zip(wholes, (part, whole) => (part - (ratio * whole)) / averageWhole)]);
        return new MeasuredShare(ratio * 100, (ratio * 100) + rest.Lowest, (ratio * 100) + rest.Highest, parts.Count);
    }

    /// <summary>
    /// Measures the average of numbers, times 100. So the difference between two players in the same games is in games of 100.
    /// </summary>
    /// <param name="values">What each game adds, such as 1, 0 or -1.</param>
    /// <returns>The share.</returns>
    public static MeasuredShare OfAverage(IReadOnlyList<double> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (values.Count < 2)
        {
            return new MeasuredShare(values.FirstOrDefault() * 100, double.NegativeInfinity, double.PositiveInfinity, values.Count);
        }

        double average = values.Average();
        double variance = values.Sum(value => (value - average) * (value - average)) / (values.Count - 1);
        double reach = Width * Math.Sqrt(variance / values.Count);
        return new MeasuredShare(average * 100, (average - reach) * 100, (average + reach) * 100, values.Count);
    }
}
