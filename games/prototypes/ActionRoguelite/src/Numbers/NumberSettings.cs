// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.ActionRoguelite.Numbers;

/// <summary>A number that things and upgrades can change, such as how far somebody reaches.</summary>
internal record NumberSettings
{
    [DataValue("The number while nothing changes it.")]
    public required float Start { get; init; }

    [DataValue("The least that it can become, whatever changes it.")]
    public required float Least { get; init; }

    [DataValue("The most that it can become, whatever changes it.")]
    public required float Most { get; init; }

    /// <summary>Finds out whether the three numbers fit together.</summary>
    /// <returns>What is wrong, or null.</returns>
    public string? FindMistake()
    {
        return Least <= Start && Start <= Most ? null : $"'start' is {Start}, but it must lie between 'least' ({Least}) and 'most' ({Most})";
    }
}
