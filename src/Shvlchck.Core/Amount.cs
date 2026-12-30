// 261228_code
// 261228_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Core;

/// <summary>A value of a data file that is one number, a range to choose from, or a curve that changes over time.</summary>
/// <remarks>
/// A file writes it as short as possible: <c>2.5</c>, <c>[2, 3]</c> for any number in between, <c>"swell"</c> for a curve,
/// <c>["swell", 2.5]</c> for a curve that is 2.5 times as high, or <c>["swell", 2, 3]</c> for both.<br/>
/// It only holds what the file says. Whoever uses it chooses the number and knows what the names of the curves mean.
/// </remarks>
/// <param name="From">The smallest number.</param>
/// <param name="To">The largest number, which is the same when the file has only one.</param>
/// <param name="Curve">The name of the curve by which the number is multiplied, or null for none.</param>
[JsonConverter(typeof(DataAmountConverter))]
public readonly record struct Amount(float From, float To, string? Curve = null)
{
    /// <summary>Makes a value that is always the same number.</summary>
    /// <param name="number">The number.</param>
    public Amount(float number)
        : this(number, number)
    {
    }

    /// <summary>Gets whether there is more than one number to choose from.</summary>
    public bool IsRange => From != To;

    /// <summary>Chooses a number of the range. The curve is not part of it.</summary>
    /// <param name="random">The random numbers. It always takes one of them, so that a range changes nothing for what comes later.</param>
    /// <returns>The number.</returns>
    public float Choose(RandomNumbers random)
    {
        ArgumentNullException.ThrowIfNull(random);
        return float.Lerp(From, To, random.NextFloat());
    }
}
