// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Races;

/// <summary>How good the computer drivers of a race are, for data files. It is a part of <see cref="RaceSettings"/>.</summary>
public sealed record DriverLevel
{
    /// <summary>Gets its name, with which the game chooses it.</summary>
    [DataValue("Its name, with which the game chooses it.")]
    public required string Name { get; init; }

    /// <summary>Gets how hard a driver lets the tires push to the side in a corner.</summary>
    [DataValue(
        "How hard a driver lets the tires push to the side in a corner, in meters per second, each second, on a surface with the friction 1. "
            + "More is faster, until the car slides off the road.",
        Minimum = 0.5,
        Maximum = 100)]
    public required float Cornering { get; init; }

    /// <summary>Gets how hard a driver brakes before a corner.</summary>
    [DataValue(
        "How hard a driver brakes before a corner, in meters per second, each second, on a surface with the friction 1. More brakes later.",
        Minimum = 0.5,
        Maximum = 100)]
    public required float Braking { get; init; }

    /// <summary>Gets the highest speed of a driver.</summary>
    [DataValue("The highest speed of a driver, in meters per second.", Minimum = 1, Maximum = 500)]
    public required float TopSpeed { get; init; }

    /// <summary>Gets how much faster or slower a driver is from lap to lap.</summary>
    [DataValue("How much faster or slower than usual a driver can be in each lap, as a part of the speed.", Minimum = 0, Maximum = 0.5)]
    public required float Variation { get; init; }

    /// <summary>Gets how long a driver waits after the start.</summary>
    [DataValue("How many seconds a driver waits after the start.", Minimum = 0, Maximum = 10)]
    public required float StartDelay { get; init; }

    /// <summary>A file was checked by its schema already, but a level can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Cornering, 0.5f, 100f, nameof(Cornering));
        NumberCheck.ThrowIfOutside(Braking, 0.5f, 100f, nameof(Braking));
        NumberCheck.ThrowIfOutside(TopSpeed, 1f, 500f, nameof(TopSpeed));
        NumberCheck.ThrowIfOutside(Variation, 0f, 0.5f, nameof(Variation));
        NumberCheck.ThrowIfOutside(StartDelay, 0f, 10f, nameof(StartDelay));
    }
}
