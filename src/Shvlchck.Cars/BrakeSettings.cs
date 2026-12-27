// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Cars;

/// <summary>Everything that makes a car slower, for data files.</summary>
public sealed record BrakeSettings
{
    /// <summary>Gets how much slower the brakes make the car in one second, in meters per second.</summary>
    [DataValue("How much slower the brakes make the car in one second, in meters per second. The grip of the tires is the limit.", Minimum = 0, Maximum = 1000)]
    public required float Slowing { get; init; }

    /// <summary>Gets the part of the braking at the front wheels.</summary>
    [DataValue("The part of the braking at the front wheels. Too little of it makes the rear slide when the car brakes in a corner.", Minimum = 0, Maximum = 1)]
    public required float FrontShare { get; init; }

    /// <summary>Gets how much slower the car gets in one second when no pedal is down, in meters per second.</summary>
    [DataValue("How much slower the car gets in one second when no pedal is down, in meters per second.", Minimum = 0, Maximum = 1000)]
    public required float Coasting { get; init; }

    /// <summary>Gets how strongly the air slows the car.</summary>
    [DataValue("How strongly the air slows the car. The slowing is this times the speed, times the speed again.", Minimum = 0, Maximum = 1)]
    public required float AirDrag { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Slowing, 0f, 1000f, nameof(Slowing));
        NumberCheck.ThrowIfOutside(FrontShare, 0f, 1f, nameof(FrontShare));
        NumberCheck.ThrowIfOutside(Coasting, 0f, 1000f, nameof(Coasting));
        NumberCheck.ThrowIfOutside(AirDrag, 0f, 1f, nameof(AirDrag));
    }
}
