// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Cars;

/// <summary>The engine of a car and its gears, for data files.</summary>
public sealed record CarEngineSettings
{
    /// <summary>Gets the gears from the slowest to the fastest.</summary>
    [DataValue("The gears from the slowest to the fastest. The car changes them itself.")]
    public required IReadOnlyList<GearSettings> Gears { get; init; }

    /// <summary>Gets the gear for driving backward.</summary>
    [DataValue("The gear for driving backward.")]
    public required GearSettings Reverse { get; init; }

    /// <summary>Gets the part of a gear's top speed at which the next gear comes.</summary>
    [DataValue("The next gear comes at this part of a gear's top speed.", Minimum = 0.1, Maximum = 1)]
    public required float ShiftUpAt { get; init; }

    /// <summary>Gets the part of the top speed of the gear below at which that gear comes back.</summary>
    [DataValue("The gear below comes back at this part of its top speed. It is less than for shifting up, so that the gears do not flutter.", Minimum = 0.05, Maximum = 1)]
    public required float ShiftDownAt { get; init; }

    /// <summary>Gets how many seconds the engine does not pull while it shifts up. Shifting down takes no time.</summary>
    [DataValue("How many seconds the engine does not pull while it shifts up a gear. Shifting down takes no time.", Minimum = 0, Maximum = 5)]
    public required float ShiftSeconds { get; init; }

    /// <summary>Gets the part of the pull that goes to the front wheels.</summary>
    [DataValue("The part of the pull that goes to the front wheels. 0 pulls only at the rear, and 1 only at the front.", Minimum = 0, Maximum = 1)]
    public required float FrontShare { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        foreach (GearSettings gear in Gears)
        {
            gear.ThrowIfWrong();
        }

        Reverse.ThrowIfWrong();
        NumberCheck.ThrowIfOutside(ShiftUpAt, 0.1f, 1f, nameof(ShiftUpAt));
        NumberCheck.ThrowIfOutside(ShiftDownAt, 0.05f, 1f, nameof(ShiftDownAt));
        NumberCheck.ThrowIfOutside(ShiftSeconds, 0f, 5f, nameof(ShiftSeconds));
        NumberCheck.ThrowIfOutside(FrontShare, 0f, 1f, nameof(FrontShare));
    }
}
