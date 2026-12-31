// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Numbers;

namespace Shvlchck.Games.ActionRoguelite.Upgrades;

/// <summary>Finds the mistakes in <c>fight/upgrades.json</c> that the engine cannot find, such as a number that the game does not know.</summary>
internal static class HeroineUpgradesCheck
{
    /// <summary>Checks the file.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="file">The upgrades.</param>
    /// <param name="heroine">Her tools and jars.</param>
    /// <exception cref="ShvlchckException">Thrown for the first mistake.</exception>
    public static void ThrowIfWrong(GameData data, UpgradesFile file, HeroineFile heroine)
    {
        if (FindMistake(file, heroine) is string mistake)
        {
            throw DataMistake.In(UpgradesFile.FileName, mistake);
        }

        UpgradesCheck.ThrowIfWrong(data, UpgradesFile.FileName, file.CreateOffers());
    }

    private static string? FindMistake(UpgradesFile file, HeroineFile heroine)
    {
        return FindMistakeOfNumbers(file)
            ?? file.Upgrades
                .Select(upgrade => FindMistake(heroine, upgrade.Value) is string mistake ? $"upgrades.{upgrade.Key}: {mistake}" : null)
                .FirstOrDefault(mistake => mistake is not null);
    }

    private static string? FindMistakeOfNumbers(UpgradesFile file)
    {
        if (HeroineNumbers.All.FirstOrDefault(name => !file.Numbers.ContainsKey(name)) is string missing)
        {
            return $"'numbers' needs '{missing}'.";
        }

        if (file.Numbers.Keys.FirstOrDefault(name => !HeroineNumbers.All.Contains(name)) is string unknown)
        {
            return $"numbers.{unknown}: The game does not know this number. It knows {string.Join(", ", HeroineNumbers.All)}.";
        }

        // The numbers are put on top of what the other files say, so at the start they must not change anything.
        foreach ((string name, ShownNumber number) in file.Numbers)
        {
            float? start = number.Shown == NumberKind.Share ? 1f : name is HeroineNumbers.MoreHearts or HeroineNumbers.Damage ? 0f : null;

            if (start is float needed && number.Start != needed)
            {
                return $"numbers.{name}: 'start' must be {needed}, because the number is put on top of what other files say. Change those instead.";
            }
        }

        return null;
    }

    private static string? FindMistake(HeroineFile heroine, UpgradeEntry upgrade)
    {
        if (upgrade.Tools?.FirstOrDefault(tool => heroine.Tools.All(entry => entry.Name != tool)) is string unknownTool)
        {
            return $"There is no tool '{unknownTool}'.";
        }

        return upgrade.Jars?.FirstOrDefault(jar => heroine.Jars.All(entry => entry.Name != jar)) is string unknownJar ? $"There is no jar '{unknownJar}'." : null;
    }
}
