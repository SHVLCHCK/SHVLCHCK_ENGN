// 261229_code
// 261229_documentation
using System.Text.Json;

namespace Shvlchck.Menus;

/// <summary>Finds mistakes on a page for settings that its schema cannot describe. The check command and the page itself use it.</summary>
internal static class SettingsScreenCheck
{
    private const int FewestChoices = 2;

    /// <summary>Lists what is wrong with the page itself. Each text fits after the name of the page.</summary>
    public static IEnumerable<string> FindMistakes(SettingsScreen screen)
    {
        if (!screen.Lines.Any())
        {
            return ["has no lines, so there is nothing to change. Add one to a part."];
        }

        return screen.Lines.SelectMany(line => FindMistakes(line, screen.Texts)).Concat(FindDoubles(screen));
    }

    /// <summary>Lists what does not fit the settings that a new player of the game gets.</summary>
    public static IEnumerable<string> FindMistakes(SettingsScreen screen, PlayerSettings ofNewPlayer)
    {
        foreach (SettingsLine line in screen.Lines)
        {
            if (line.Name is string name && ofNewPlayer.Choices?.ContainsKey(name) != true)
            {
                yield return $"has the line \"{line.Text}\" with the name '{name}', but 'choices' in {PlayerSettings.FileName} does not say "
                    + $"what a new player gets. Add \"{name}\" there.";
            }
            else if (HasChoices(line) && SettingsValues.GetChoice(line, ofNewPlayer) is string first
                && line.Choices?.Any(choice => choice.Id == first) == false)
            {
                yield return $"has the line \"{line.Text}\", but a new player gets '{first}' from {PlayerSettings.FileName}, which is not one of "
                    + "its choices. Correct one of the two files.";
            }
        }
    }

    /// <summary>Gives the name of a setting as it is in files.</summary>
    public static string GetNameInFiles(SettingsLineKind setting)
    {
        return JsonNamingPolicy.CamelCase.ConvertName(setting.ToString());
    }

    private static IEnumerable<string> FindMistakes(SettingsLine line, SettingsTexts texts)
    {
        string start = $"has the line \"{line.Text}\", which";

        if (line.Setting is null == line.Name is null)
        {
            yield return $"{start} needs either a 'setting' or a 'name'. Give it one of them, and not both.";
            yield break;
        }

        if (FindChoiceMistake(line) is string choiceMistake)
        {
            yield return $"{start} {choiceMistake}";
        }

        if (FindMissingText(line.Setting, texts) is string missing)
        {
            yield return $"{start} needs {missing} in 'texts'. Add it, or remove the line.";
        }
    }

    private static string? FindChoiceMistake(SettingsLine line)
    {
        if (!HasChoices(line))
        {
            return line.Choices is null ? null : "cannot have 'choices'. Remove them.";
        }

        if (line.Choices is null || line.Choices.Count < FewestChoices)
        {
            return $"needs at least {FewestChoices} 'choices'.";
        }

        if (line.Choices.GroupBy(choice => choice.Id).FirstOrDefault(group => group.Count() > 1) is IGrouping<string, SettingsChoice> twice)
        {
            return $"has the choice '{twice.Key}' twice. Remove one of them.";
        }

        if (line.Setting is not SettingsLineKind setting)
        {
            return null;
        }

        IReadOnlyList<string> known = SettingsValues.GetKnownChoices(setting);
        return line.Choices.FirstOrDefault(choice => !known.Contains(choice.Id)) is SettingsChoice unknown
            ? $"has the choice '{unknown.Id}', which does not exist. It can have {string.Join(", ", known)}."
            : null;
    }

    private static string? FindMissingText(SettingsLineKind? setting, SettingsTexts texts)
    {
        return setting switch
        {
            SettingsLineKind.SaveFolder when texts.SaveFolder is null => "'saveFolder'",
            SettingsLineKind.Portable when texts.Portable is null => "'portable'",
            SettingsLineKind.OriginalSettings when texts.OriginalSettingsQuestion is null => "'originalSettingsQuestion'",
            SettingsLineKind.OriginalSettings when texts.OriginalSettingsDone is null => "'originalSettingsDone'",
            _ => null,
        };
    }

    private static IEnumerable<string> FindDoubles(SettingsScreen screen)
    {
        return screen.Lines
            .Select(line => line.Name ?? (line.Setting is SettingsLineKind setting ? GetNameInFiles(setting) : null))
            .OfType<string>()
            .GroupBy(name => name)
            .Where(group => group.Count() > 1)
            .Select(group => $"has the line '{group.Key}' more than once. Remove all but one.");
    }

    private static bool HasChoices(SettingsLine line)
    {
        return line.Name is not null || line.Setting is SettingsLineKind.Voices or SettingsLineKind.TextSize or SettingsLineKind.TextSpeed;
    }
}
