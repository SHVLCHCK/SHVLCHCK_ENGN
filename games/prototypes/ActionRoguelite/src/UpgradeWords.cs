// 261231_code
// 261231_documentation
using System.Globalization;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Numbers;
using Shvlchck.Games.ActionRoguelite.Upgrades;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>Writes the numbers of upgrades, such as <c>Reach 100% to 112%</c>.</summary>
/// <param name="file">The upgrades.</param>
/// <param name="hearts">How many hearts she always has.</param>
internal sealed class UpgradeWords(UpgradesFile file, int hearts)
{
    /// <summary>Writes what one more upgrade changes.</summary>
    public string WriteSteps(IReadOnlyList<UpgradeStep> steps)
    {
        return string.Join(
            "\n", steps.Select(step => $"{file.Numbers[step.Number].Word} {WriteNumber(step.Number, step.Before)} to {WriteNumber(step.Number, step.After)}"));
    }

    /// <summary>Writes what the numbers of an upgrade are now.</summary>
    /// <param name="upgrade">The name of the upgrade.</param>
    /// <param name="numbers">All numbers as they are now.</param>
    public string WriteNumbers(string upgrade, IReadOnlyDictionary<string, NumberResult> numbers)
    {
        return string.Join(
            ", ", file.Upgrades[upgrade].Changes.Select(change => $"{file.Numbers[change.Number].Word} {WriteNumber(change.Number, numbers[change.Number].Value)}"));
    }

    /// <summary>Writes one number in its own way.</summary>
    /// <param name="name">Which number it is.</param>
    /// <param name="value">How much it is.</param>
    public string WriteNumber(string name, float value)
    {
        return file.Numbers[name].Shown switch
        {
            NumberKind.Share => string.Create(CultureInfo.InvariantCulture, $"{MathF.Round(value * 100f)}%"),
            NumberKind.Hearts => string.Create(CultureInfo.InvariantCulture, $"{MathF.Round(value) + hearts}"),
            NumberKind.Seconds => string.Create(CultureInfo.InvariantCulture, $"{value:0.#} s"),
            NumberKind.Tiles => string.Create(CultureInfo.InvariantCulture, $"{value:0.#} tiles"),
            NumberKind.YesNo => value > 0f ? "yes" : "no",
            _ => string.Create(CultureInfo.InvariantCulture, $"{MathF.Round(value)}"),
        };
    }
}
