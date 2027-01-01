// 270101_code
// 261229_documentation
using System.Text.Json;
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>Reads and changes the setting that belongs to a line of the page for settings.</summary>
internal static class SettingsValues
{
    /// <summary>Gives the number from 0 to 100 of a line with a bar, or null for every other line.</summary>
    public static int? GetNumber(SettingsLine line, PlayerSettings settings)
    {
        return line.Setting switch
        {
            SettingsLineKind.MainVolume => settings.ShownMainVolume,
            SettingsLineKind.EffectsVolume => settings.EffectsVolume,
            SettingsLineKind.MusicVolume => settings.MusicVolume,
            SettingsLineKind.VoicesVolume => settings.ShownVoicesVolume,
            SettingsLineKind.Vibration => settings.ShownVibrationStrength,
            _ => null,
        };
    }

    /// <summary>Changes the number of a line with a bar. Without a difference, the same settings come back.</summary>
    public static PlayerSettings WithNumber(SettingsLine line, PlayerSettings settings, int number)
    {
        return GetNumber(line, settings) == number ? settings : line.Setting switch
        {
            SettingsLineKind.MainVolume => settings with { MainVolume = number },
            SettingsLineKind.EffectsVolume => settings with { EffectsVolume = number },
            SettingsLineKind.MusicVolume => settings with { MusicVolume = number },
            SettingsLineKind.VoicesVolume => settings with { VoicesVolume = number },
            SettingsLineKind.Vibration => settings with { VibrationStrength = number },
            _ => settings,
        };
    }

    /// <summary>Says whether a line that is on or off is on, or gives null for every other line.</summary>
    public static bool? GetSwitch(SettingsLine line, PlayerSettings settings)
    {
        return line.Setting switch
        {
            SettingsLineKind.SilentInBackground => settings.IsSilentInBackground == true,
            SettingsLineKind.FullScreen => settings.IsFullScreen,
            SettingsLineKind.Calm => settings.IsCalm == true,
            _ => null,
        };
    }

    /// <summary>Changes a line that is on or off. Without a difference, the same settings come back.</summary>
    public static PlayerSettings WithSwitch(SettingsLine line, PlayerSettings settings, bool isOn)
    {
        return GetSwitch(line, settings) == isOn ? settings : line.Setting switch
        {
            SettingsLineKind.SilentInBackground => settings with { IsSilentInBackground = isOn },
            SettingsLineKind.FullScreen => settings with { IsFullScreen = isOn },
            SettingsLineKind.Calm => settings with { IsCalm = isOn },
            _ => settings,
        };
    }

    /// <summary>Gives the name of what is chosen in a line with choices, or null for every other line.</summary>
    public static string? GetChoice(SettingsLine line, PlayerSettings settings)
    {
        return line switch
        {
            { Name: string name } => settings.Choices?.GetValueOrDefault(name),
            { Setting: SettingsLineKind.Voices } => GetName(settings.VoicesOrFirst),
            { Setting: SettingsLineKind.TextSize } => GetName(settings.TextSize ?? ReadingSize.Normal),
            { Setting: SettingsLineKind.TextSpeed } => GetName(settings.TextSpeed ?? ReadingSpeed.Normal),
            _ => null,
        };
    }

    /// <summary>Changes a line with choices. Without a difference, the same settings come back.</summary>
    public static PlayerSettings WithChoice(SettingsLine line, PlayerSettings settings, string choice)
    {
        return GetChoice(line, settings) == choice ? settings : line switch
        {
            { Name: string name } => settings with
            {
                Choices = new Dictionary<string, string>(settings.Choices ?? new Dictionary<string, string>()) { [name] = choice },
            },
            { Setting: SettingsLineKind.Voices } => settings with { Voices = Find<VoiceMode>(choice) },
            { Setting: SettingsLineKind.TextSize } => settings with { TextSize = Find<ReadingSize>(choice) },
            { Setting: SettingsLineKind.TextSpeed } => settings with { TextSpeed = Find<ReadingSpeed>(choice) },
            _ => settings,
        };
    }

    /// <summary>Lists the names that the choices of a setting can have. A setting without choices has none.</summary>
    public static IReadOnlyList<string> GetKnownChoices(SettingsLineKind setting)
    {
        return setting switch
        {
            SettingsLineKind.Voices => GetNames<VoiceMode>(),
            SettingsLineKind.TextSize => GetNames<ReadingSize>(),
            SettingsLineKind.TextSpeed => GetNames<ReadingSpeed>(),
            _ => [],
        };
    }

    private static string[] GetNames<TChoice>()
        where TChoice : struct, Enum
    {
        return [.. Enum.GetValues<TChoice>().Select(GetName)];
    }

    private static string GetName<TChoice>(TChoice choice)
        where TChoice : struct, Enum
    {
        return JsonNamingPolicy.CamelCase.ConvertName(choice.ToString());
    }

    private static TChoice Find<TChoice>(string name)
        where TChoice : struct, Enum
    {
        return Enum.GetValues<TChoice>().First(choice => GetName(choice) == name);
    }
}
