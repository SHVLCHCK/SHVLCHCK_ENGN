// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Races;

/// <summary>A computer driver of a race, for data files. It is a part of <see cref="RaceSettings"/>.</summary>
public sealed record RaceDriver
{
    /// <summary>Gets the name in the order of the race.</summary>
    [DataValue("The name in the order of the race.")]
    public required string Name { get; init; }

    /// <summary>Gets where on the road the driver likes to be.</summary>
    [DataValue(
        "How far to the right of the middle of the road the driver likes to be. Below 0, it is to the left. Different numbers keep the "
            + "drivers from driving in one row.",
        Minimum = -30,
        Maximum = 30)]
    public required float Side { get; init; }

    /// <summary>Gets how fast the driver is, compared with the level.</summary>
    [DataValue("How fast the driver is, compared with the level. 1 is as fast, and 1.02 is a little faster.", Minimum = 0.5, Maximum = 1.5)]
    public required float Pace { get; init; }

    /// <summary>A file was checked by its schema already, but a driver can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Side, -30f, 30f, nameof(Side));
        NumberCheck.ThrowIfOutside(Pace, 0.5f, 1.5f, nameof(Pace));
    }
}
