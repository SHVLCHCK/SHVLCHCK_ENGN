// 261231_code
// 261231_documentation
namespace Shvlchck.Numbers;

/// <summary>
/// Works out what numbers become. The order is always the same, whatever order the sources come in: group after group, and in each group first
/// everything that is added and then everything that multiplies, each by the names of the sources. The limits come last.
/// </summary>
public static class NumberCounter
{
    /// <summary>Works out all numbers.</summary>
    /// <typeparam name="TNumber">The settings of the numbers, which can say more than their limits.</typeparam>
    /// <param name="numbers">The numbers, by name.</param>
    /// <param name="sources">Everything that changes them.</param>
    /// <returns>What each number has become, by the same names.</returns>
    /// <exception cref="ArgumentException">Thrown when something changes a number that does not exist.</exception>
    public static IReadOnlyDictionary<string, NumberResult> Count<TNumber>(
        IReadOnlyDictionary<string, TNumber> numbers, IReadOnlyCollection<NumberSource> sources)
        where TNumber : NumberSettings
    {
        ArgumentNullException.ThrowIfNull(numbers);
        ArgumentNullException.ThrowIfNull(sources);

        foreach (NumberChange change in sources.SelectMany(source => source.Changes))
        {
            if (!numbers.ContainsKey(change.Number))
            {
                throw new ArgumentException($"There is no number '{change.Number}'.", nameof(sources));
            }
        }

        NumberSource[] inOrder = [.. sources.OrderBy(source => source.Group).ThenBy(source => source.Name, StringComparer.Ordinal)];
        return numbers.ToDictionary(number => number.Key, number => CountOne(number.Key, number.Value, inOrder), StringComparer.Ordinal);
    }

    private static NumberResult CountOne(string name, NumberSettings settings, NumberSource[] inOrder)
    {
        List<NumberReason> reasons = [];
        float value = settings.Start;

        foreach (IGrouping<int, NumberSource> group in inOrder.GroupBy(source => source.Group))
        {
            Apply(group, static (before, change, count) => before + ((change.Add ?? 0f) * count));
            Apply(group, static (before, change, count) => before * MathF.Pow(change.Times ?? 1f, count));
        }

        Note(NumberReason.Limit, Math.Clamp(value, settings.Least, settings.Most));
        return new NumberResult(settings.Start, value, reasons);

        void Apply(IEnumerable<NumberSource> group, Func<float, NumberChange, int, float> change)
        {
            foreach (NumberSource source in group)
            {
                foreach (NumberChange one in source.Changes.Where(one => one.Number == name))
                {
                    Note(source.Name, change(value, one, source.Count));
                }
            }
        }

        void Note(string source, float after)
        {
            if (after != value)
            {
                reasons.Add(new NumberReason(source, value, after));
                value = after;
            }
        }
    }
}
