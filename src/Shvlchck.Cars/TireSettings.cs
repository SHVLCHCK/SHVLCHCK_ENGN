// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Cars;

/// <summary>How the tires of a car hold on to the ground, for data files. All of it is multiplied by the friction of the ground.</summary>
public sealed record TireSettings
{
    /// <summary>Gets how well the front tires hold.</summary>
    [DataValue("How well the front tires hold. More makes the car turn in better.", Minimum = 0, Maximum = 10)]
    public required float FrontGrip { get; init; }

    /// <summary>Gets how well the rear tires hold.</summary>
    [DataValue("How well the rear tires hold. When it is less than at the front, the rear slides first in a fast corner.", Minimum = 0, Maximum = 10)]
    public required float RearGrip { get; init; }

    /// <summary>Gets the sideways slip at which a tire holds best, as a part of the speed.</summary>
    [DataValue("The sideways slip at which a tire holds best, as a part of the speed. Less makes the car answer faster, and more makes it softer.", Minimum = 0.01, Maximum = 1)]
    public required float BestSlip { get; init; }

    /// <summary>Gets the sideways slip from which a tire only slides.</summary>
    [DataValue("The sideways slip from which a tire only slides. It is above the best slip.", Minimum = 0.02, Maximum = 5)]
    public required float SlidingSlip { get; init; }

    /// <summary>Gets the part of the grip that is left while a tire slides.</summary>
    [DataValue("The part of the grip that is left while a tire slides. More makes a slide easier to catch.", Minimum = 0, Maximum = 1)]
    public required float SlidingGrip { get; init; }

    /// <summary>
    /// Gets the speed, in meters per second, below which the tires hold more than their slip alone would give, so that a car can stand on a
    /// slope. They hold fully at rest, and this help is gone at this speed. It is also the lowest speed that slip is worked out with.
    /// </summary>
    [DataValue("Below this speed, in meters per second, slow tires get more grip, fully at rest, so that a car can stand on a slope. It is also the lowest speed that slip is worked out with.", Minimum = 0.1, Maximum = 50)]
    public required float SlowSpeed { get; init; }

    /// <summary>Gets how much the car leans in corners and when it brakes.</summary>
    [DataValue("How much the car leans in corners and when it brakes. 0 does not lean, and 1 leans like a real car.", Minimum = 0, Maximum = 1)]
    public required float Lean { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(FrontGrip, 0f, 10f, nameof(FrontGrip));
        NumberCheck.ThrowIfOutside(RearGrip, 0f, 10f, nameof(RearGrip));
        NumberCheck.ThrowIfOutside(BestSlip, 0.01f, 1f, nameof(BestSlip));
        NumberCheck.ThrowIfOutside(SlidingSlip, 0.02f, 5f, nameof(SlidingSlip));
        NumberCheck.ThrowIfOutside(SlidingGrip, 0f, 1f, nameof(SlidingGrip));
        NumberCheck.ThrowIfOutside(SlowSpeed, 0.1f, 50f, nameof(SlowSpeed));
        NumberCheck.ThrowIfOutside(Lean, 0f, 1f, nameof(Lean));
    }
}
