// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Races;

/// <summary>
/// Keeps the computer drivers closer to the player, for data files. It is a part of <see cref="RaceSettings"/>, and a race without it is fair.
/// </summary>
public sealed record CatchUpSettings
{
    /// <summary>Gets how far from the player the change is complete.</summary>
    [DataValue("How many meters ahead of the player or behind the change is complete. Closer, it is smaller.", Minimum = 1, Maximum = 10000)]
    public required float FullDistance { get; init; }

    /// <summary>Gets how much slower a driver ahead of the player gets.</summary>
    [DataValue("How much slower a driver ahead of the player gets, as a part of the speed.", Minimum = 0, Maximum = 0.5)]
    public required float Slower { get; init; }

    /// <summary>Gets how much faster a driver behind the player gets.</summary>
    [DataValue("How much faster a driver behind the player gets, as a part of the speed.", Minimum = 0, Maximum = 0.5)]
    public required float Faster { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(FullDistance, 1f, 10000f, nameof(FullDistance));
        NumberCheck.ThrowIfOutside(Slower, 0f, 0.5f, nameof(Slower));
        NumberCheck.ThrowIfOutside(Faster, 0f, 0.5f, nameof(Faster));
    }

    /// <summary>How fast a driver goes, compared with the usual speed.</summary>
    /// <param name="ahead">How far the driver is ahead of the player. Below 0, it is behind.</param>
    internal float GetFactor(float ahead)
    {
        float share = Math.Clamp(ahead / FullDistance, -1f, 1f);
        return 1f - (share * (share > 0f ? Slower : Faster));
    }
}
