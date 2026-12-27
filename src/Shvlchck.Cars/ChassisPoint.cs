// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Cars;

/// <summary>A point of a car, for data files. It is measured from the middle of the car's weight.</summary>
public sealed record ChassisPoint
{
    /// <summary>Gets how far it is to the right.</summary>
    [DataValue("How far it is to the right. Below 0, it is to the left.", Minimum = -20, Maximum = 20)]
    public required float Right { get; init; }

    /// <summary>Gets how far it is up.</summary>
    [DataValue("How far it is up. Below 0, it is down.", Minimum = -20, Maximum = 20)]
    public required float Up { get; init; }

    /// <summary>Gets how far it is to the back.</summary>
    [DataValue("How far it is to the back. Below 0, it is to the front.", Minimum = -20, Maximum = 20)]
    public required float Back { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Right, -20f, 20f, nameof(Right));
        NumberCheck.ThrowIfOutside(Up, -20f, 20f, nameof(Up));
        NumberCheck.ThrowIfOutside(Back, -20f, 20f, nameof(Back));
    }
}
