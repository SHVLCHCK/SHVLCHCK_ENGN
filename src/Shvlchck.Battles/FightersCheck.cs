// 261230_code
// 261230_documentation
using System.Text.RegularExpressions;
using Shvlchck.Core;

namespace Shvlchck.Battles;

/// <summary>Finds mistakes in fighters that no schema can find.</summary>
internal static class FightersCheck
{
    internal const string NamePattern = "^[a-z0-9]+(-[a-z0-9]+)*$";
    internal const string NamePatternMeaning = "lowercase letters and digits, with hyphens between words";
    private const string FightersPath = "fighters";
    private const string ActionsPath = "actions";
    private const string ConditionsPath = "conditions";

    /// <returns>All mistakes with their places in the file. It is empty when everything is right.</returns>
    public static IReadOnlyList<string> FindMistakes(FightersFile file, byte[] contents)
    {
        string[] wrongNames =
        [
            .. FindWrongNames(file.Fighters.Keys, FightersPath, contents),
            .. FindWrongNames(file.Actions.Keys, ActionsPath, contents),
            .. FindWrongNames(file.Conditions?.Keys ?? [], ConditionsPath, contents),
        ];

        // A wrong name cannot be a part of a path, so the place of any other mistake could not be found.
        return wrongNames.Length > 0
            ? wrongNames
            :
            [
                .. file.Fighters.SelectMany(fighter => FindMistakes(file, fighter.Value, $"{FightersPath}.{fighter.Key}"))
                    .Concat(file.Actions.SelectMany(action => FindMistakes(file, action.Value, $"{ActionsPath}.{action.Key}")))
                    .Concat((file.Conditions ?? new Dictionary<string, BattleCondition>()).SelectMany(
                        condition => FindMistakes(condition.Value, $"{ConditionsPath}.{condition.Key}")))
                    .Select(mistake => $"{JsonPlaceFinder.FindValue(contents, mistake.Path)}: {mistake.Message}"),
            ];
    }

    private static IEnumerable<string> FindWrongNames(IEnumerable<string> names, string path, byte[] contents)
    {
        return names.Where(name => !Regex.IsMatch(name, NamePattern)).Select(name =>
            $"{JsonPlaceFinder.FindName(contents, path, name)}: The name '{name}' cannot be used. It must be {NamePatternMeaning}, such as large-rat.");
    }

    private static IEnumerable<(string Path, string Message)> FindMistakes(FightersFile file, BattleFighterKind fighter, string path)
    {
        if (fighter.RunSteps <= fighter.Steps)
        {
            yield return (
                $"{path}.runSteps",
                $"Running is {fighter.RunSteps} steps, but going is {fighter.Steps} already. Make 'runSteps' larger, or leave it out.");
        }

        for (int index = 0; index < fighter.Actions.Count; index++)
        {
            string name = fighter.Actions[index];

            if (!file.Actions.ContainsKey(name))
            {
                yield return (
                    $"{path}.actions[{index}]", $"There is no action '{name}'. The actions are {BattleMistakes.ListNames(file.Actions.Keys)}.");
            }
            else if (fighter.Actions.Take(index).Contains(name))
            {
                yield return ($"{path}.actions[{index}]", $"The action '{name}' is in the list twice. Remove one of them.");
            }
        }
    }

    private static IEnumerable<(string Path, string Message)> FindMistakes(FightersFile file, BattleAction action, string path)
    {
        return FindMistakesOfWay(action, path)
            .Concat(FindMistakesOfEffect(action, path))
            .Concat(FindUnknownCondition(file, action.Condition, $"{path}.condition"))
            .Concat(FindUnknownCondition(file, action.ConditionAtWall, $"{path}.conditionAtWall"));
    }

    private static IEnumerable<(string Path, string Message)> FindMistakesOfWay(BattleAction action, string path)
    {
        bool goesFar = action.Way is ActionWay.Throw or ActionWay.Charge;

        if (goesFar && action.Reach is null)
        {
            yield return ($"{path}.way", "A throw and a charge need 'reach', which says how many tiles they get.");
        }

        if (!goesFar && action.Reach is not null)
        {
            yield return ($"{path}.reach", "Only 'throw' and 'charge' have a 'reach'. Remove it, or use one of these two ways.");
        }

        if (action.Way != ActionWay.Charge && action.ConditionAtWall is not null)
        {
            yield return ($"{path}.conditionAtWall", "Only a 'charge' can end at a wall. Remove this.");
        }

        if (action.Way == ActionWay.Self && action.For is not null)
        {
            yield return ($"{path}.for", "With 'self' it is always for whoever does it. Remove 'for'.");
        }

        if (action.Way == ActionWay.Self && action.PushTiles is not null)
        {
            yield return ($"{path}.pushTiles", "Nobody can push themselves. Remove this, or use another 'way'.");
        }
    }

    private static IEnumerable<(string Path, string Message)> FindMistakesOfEffect(BattleAction action, string path)
    {
        if (action.Damage is null && action.Heals is null && action.PushTiles is null && action.Condition is null)
        {
            yield return ($"{path}.way", "This action does nothing. Give it 'damage', 'heals', 'pushTiles' or 'condition'.");
        }

        if (action.Damage is not null && action.Heals is not null)
        {
            yield return ($"{path}.heals", "An action cannot take health and give it at the same time. Remove 'damage' or 'heals'.");
        }

        if (action.Damage is null && action.MoreDamageTogether is not null)
        {
            yield return ($"{path}.moreDamageTogether", "This adds to 'damage', which is missing.");
        }

        if (action.PushTiles is null && action.DamageWhenPushedAgainst is not null)
        {
            yield return ($"{path}.damageWhenPushedAgainst", "Without 'pushTiles' nobody is pushed. Add it, or remove this.");
        }
    }

    private static IEnumerable<(string Path, string Message)> FindUnknownCondition(FightersFile file, string? name, string path)
    {
        if (name is not null && file.Conditions?.ContainsKey(name) != true)
        {
            yield return (path, $"There is no condition '{name}'. The conditions are {BattleMistakes.ListNames(file.Conditions?.Keys ?? [])}.");
        }
    }

    private static IEnumerable<(string Path, string Message)> FindMistakes(BattleCondition condition, string path)
    {
        if (condition.MissesTurn != true
            && condition.CannotGo != true
            && (condition.MoreSteps ?? 0) == 0
            && (condition.MoreDamage ?? 0) == 0
            && (condition.MoreDamageTaken ?? 0) == 0)
        {
            yield return (
                $"{path}.turns",
                "This condition changes nothing. Give it 'missesTurn', 'cannotGo', 'moreSteps', 'moreDamage' or 'moreDamageTaken'.");
        }
    }
}
