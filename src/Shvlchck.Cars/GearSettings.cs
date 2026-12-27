// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Cars;

/// <summary>One gear of a car, for data files.</summary>
public sealed record GearSettings
{
    /// <summary>Gets the speed at which the gear pulls no more, in meters per second.</summary>
    [DataValue("The speed in meters per second at which the gear pulls no more.", Minimum = 0.5, Maximum = 1000)]
    public required float TopSpeed { get; init; }

    /// <summary>Gets how much faster the car gets in one second at the low end of the gear, in meters per second.</summary>
    [DataValue("How much faster the car gets in one second at the low end of the gear, in meters per second.", Minimum = 0.1, Maximum = 1000)]
    public required float Pull { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(TopSpeed, 0.5f, 1000f, nameof(TopSpeed));
        NumberCheck.ThrowIfOutside(Pull, 0.1f, 1000f, nameof(Pull));
    }
}
