// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.Numbers;

/// <summary>A number that upgrades and things can change, such as how far somebody reaches, for data files.</summary>
/// <remarks>A game makes its own record from it when its files say more about a number, such as the word that a card shows.</remarks>
public record NumberSettings
{
    /// <summary>Gets the number while nothing changes it.</summary>
    [DataValue("The number while nothing changes it.")]
    public required float Start { get; init; }

    /// <summary>Gets the least that it can become.</summary>
    [DataValue("The least that it can become, whatever changes it.")]
    public required float Least { get; init; }

    /// <summary>Gets the most that it can become.</summary>
    [DataValue("The most that it can become, whatever changes it.")]
    public required float Most { get; init; }

    /// <summary>Finds out whether the three numbers fit together.</summary>
    /// <returns>What is wrong, or null.</returns>
    public string? FindMistake()
    {
        return Least <= Start && Start <= Most ? null : $"'start' is {Start}, but it must lie between 'least' ({Least}) and 'most' ({Most})";
    }
}
