// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Cars;

/// <summary>A rounded bar of a car, for data files.</summary>
public sealed record ChassisBar
{
    /// <summary>Gets where the middle of one end is.</summary>
    [DataValue("Where the middle of one end is.")]
    public required ChassisPoint Start { get; init; }

    /// <summary>Gets where the middle of the other end is.</summary>
    [DataValue("Where the middle of the other end is.")]
    public required ChassisPoint End { get; init; }

    /// <summary>Gets its radius.</summary>
    [DataValue("Its radius.", Minimum = 0.05, Maximum = 10)]
    public required float Radius { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        Start.ThrowIfWrong();
        End.ThrowIfWrong();
        NumberCheck.ThrowIfOutside(Radius, 0.05f, 10f, nameof(Radius));
    }
}
