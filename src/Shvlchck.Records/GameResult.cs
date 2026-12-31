// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Records;

/// <summary>A result in a list, such as the points of a game or the time of a race.</summary>
public sealed record GameResult
{
    /// <summary>Gets the result itself. A time is in seconds.</summary>
    [DataValue("The result. A time is in seconds.")]
    public required double Value { get; init; }

    /// <summary>
    /// Gets numbers that belong to it, by names of your own, such as the level that was reached. Null means none. They do not change the place.
    /// </summary>
    [DataValue("Numbers that belong to it, such as the level that was reached.")]
    public IReadOnlyDictionary<string, double>? Details { get; init; }

    /// <summary>Gives one of the numbers that belong to it.</summary>
    /// <param name="name">Its name, such as "level".</param>
    /// <returns>The number, or null when this result does not have it.</returns>
    public double? GetDetail(string name)
    {
        return Details is not null && Details.TryGetValue(name, out double number) ? number : null;
    }
}
