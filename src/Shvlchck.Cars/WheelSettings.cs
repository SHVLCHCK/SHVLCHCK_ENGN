// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Cars;

/// <summary>Where the wheels of a car are, for data files. The places are measured from the middle of the car's weight.</summary>
public sealed record WheelSettings
{
    /// <summary>Gets the radius of a wheel.</summary>
    [DataValue("The radius of a wheel.", Minimum = 0.05, Maximum = 5)]
    public required float Radius { get; init; }

    /// <summary>Gets how far each wheel is to the side.</summary>
    [DataValue("How far each wheel is to the side.", Minimum = 0.1, Maximum = 10)]
    public required float ToSide { get; init; }

    /// <summary>Gets how far the front wheels are to the front.</summary>
    [DataValue("How far the front wheels are to the front.", Minimum = 0.1, Maximum = 10)]
    public required float ToFront { get; init; }

    /// <summary>Gets how far the rear wheels are to the back.</summary>
    [DataValue("How far the rear wheels are to the back.", Minimum = 0.1, Maximum = 10)]
    public required float ToBack { get; init; }

    /// <summary>Gets how high the upper ends of the springs are.</summary>
    [DataValue("How high the upper ends of the springs are. The wheels look down for the ground from there.", Minimum = -5, Maximum = 5)]
    public required float SpringTop { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Radius, 0.05f, 5f, nameof(Radius));
        NumberCheck.ThrowIfOutside(ToSide, 0.1f, 10f, nameof(ToSide));
        NumberCheck.ThrowIfOutside(ToFront, 0.1f, 10f, nameof(ToFront));
        NumberCheck.ThrowIfOutside(ToBack, 0.1f, 10f, nameof(ToBack));
        NumberCheck.ThrowIfOutside(SpringTop, -5f, 5f, nameof(SpringTop));
    }
}
