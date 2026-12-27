// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Cars;

/// <summary>How the steering wheel moves the front wheels of a car, for data files.</summary>
public sealed record SteeringSettings
{
    /// <summary>Gets how many degrees the front wheels turn when the car is slow.</summary>
    [DataValue("How many degrees the front wheels turn when the car is slow.", Minimum = 1, Maximum = 60)]
    public required float SlowDegrees { get; init; }

    /// <summary>Gets how many degrees the front wheels turn when the car is fast.</summary>
    [DataValue("How many degrees the front wheels turn when the car is fast.", Minimum = 0.5, Maximum = 60)]
    public required float FastDegrees { get; init; }

    /// <summary>Gets the speed from which the car counts as fast, in meters per second.</summary>
    [DataValue("The speed in meters per second from which the car counts as fast. Below it, the wheels turn further bit by bit.", Minimum = 1, Maximum = 1000)]
    public required float FastSpeed { get; init; }

    /// <summary>Gets how long the wheels need from straight ahead to the side.</summary>
    [DataValue("How long the wheels need from straight ahead to the side. It makes steering with keys softer.", Minimum = 0, Maximum = 5)]
    public required float SecondsToSide { get; init; }

    /// <summary>Gets how long the wheels need from the side back to straight ahead.</summary>
    [DataValue("How long the wheels need from the side back to straight ahead.", Minimum = 0, Maximum = 5)]
    public required float SecondsToMiddle { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(SlowDegrees, 1f, 60f, nameof(SlowDegrees));
        NumberCheck.ThrowIfOutside(FastDegrees, 0.5f, 60f, nameof(FastDegrees));
        NumberCheck.ThrowIfOutside(FastSpeed, 1f, 1000f, nameof(FastSpeed));
        NumberCheck.ThrowIfOutside(SecondsToSide, 0f, 5f, nameof(SecondsToSide));
        NumberCheck.ThrowIfOutside(SecondsToMiddle, 0f, 5f, nameof(SecondsToMiddle));
    }
}
