// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Cars;

/// <summary>What keeps a car on its wheels, for data files.</summary>
public sealed record BalanceSettings
{
    /// <summary>
    /// Gets how many degrees the car leans before it is turned back. It is no hard limit: a hard hit can take it further for a moment.
    /// </summary>
    [DataValue("From this many degrees of lean on, the car is turned back, so that it does not fall over.", Minimum = 10, Maximum = 80)]
    public required float MostDegrees { get; init; }

    /// <summary>Gets how quickly the car turns level while no more than one wheel is on the ground.</summary>
    [DataValue("How quickly the car turns level while no more than one wheel is on the ground. 0 leaves it as it is.", Minimum = 0, Maximum = 20)]
    public required float Leveling { get; init; }

    /// <summary>Gets how strongly the car stops turning by itself on the ground.</summary>
    [DataValue("How strongly the car stops turning by itself on the ground. More makes a slide slower and easier to catch.", Minimum = 0, Maximum = 20)]
    public required float Steadiness { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(MostDegrees, 10f, 80f, nameof(MostDegrees));
        NumberCheck.ThrowIfOutside(Leveling, 0f, 20f, nameof(Leveling));
        NumberCheck.ThrowIfOutside(Steadiness, 0f, 20f, nameof(Steadiness));
    }
}
