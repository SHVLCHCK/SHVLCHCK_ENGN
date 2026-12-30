// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>Keeps the player's settings, so that they are still there after a restart.</summary>
/// <remarks>Give it to a <see cref="Menu{TAction}"/>, which then changes and saves the settings by itself.</remarks>
public sealed class SettingsKeeper
{
    private readonly SafePlayerFiles files;
    private readonly PlayerSettings newPlayerSettings;
    private PlayerSettings saved;

    /// <summary>Reads the player's settings.</summary>
    /// <param name="files">Where the settings are kept. A damaged file counts as none.</param>
    /// <param name="newPlayerSettings">The settings of someone who never changed them, from the game's data.</param>
    /// <param name="page">
    /// The page on which the player changes them, or null. With it, a choice that this version of the game no longer has counts as not made.
    /// </param>
    public SettingsKeeper(SafePlayerFiles files, PlayerSettings newPlayerSettings, SettingsScreen? page = null)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(newPlayerSettings);
        this.files = files;
        this.newPlayerSettings = newPlayerSettings;
        PlayerSettings kept = files.Read(PlayerSettings.FileName, PlayerSettings.Format) ?? newPlayerSettings;

        // An older version of the game may have saved the file, before it had all of these.
        saved = ReplaceRemovedChoices(page, newPlayerSettings, kept with
        {
            VoicesVolume = kept.VoicesVolume ?? newPlayerSettings.VoicesVolume,
            VibrationStrength = kept.VibrationStrength ?? newPlayerSettings.VibrationStrength,
            MainVolume = kept.MainVolume ?? newPlayerSettings.MainVolume,
            IsSilentInBackground = kept.IsSilentInBackground ?? newPlayerSettings.IsSilentInBackground,
            Voices = kept.Voices ?? newPlayerSettings.Voices,
            IsCalm = kept.IsCalm ?? newPlayerSettings.IsCalm,
            TextSize = kept.TextSize ?? newPlayerSettings.TextSize,
            TextSpeed = kept.TextSpeed ?? newPlayerSettings.TextSpeed,
            Choices = MergeChoices(kept.Choices, newPlayerSettings.Choices, page),
        });
        Current = saved;
    }

    /// <summary>Gets or sets the settings. A change counts at once, and <see cref="Save"/> keeps it.</summary>
    public PlayerSettings Current { get; set; }

    /// <summary>Gets what is chosen in a line that only this game has.</summary>
    /// <param name="name">The name of the line in <c>settings-page.json</c>, such as "difficulty".</param>
    /// <returns>The name of the choice, such as "normal".</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the game's own <c>settings.json</c> does not say what a new player has.
    /// </exception>
    public string GetChoice(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Current.Choices?.GetValueOrDefault(name) ?? throw new ShvlchckException(
            MenuErrorCodes.MistakeInMenu,
            $"There is no choice '{name}'. Add it to 'choices' in the game's {PlayerSettings.FileName}, with what a new player has.");
    }

    /// <summary>Gives the player the settings of someone who never changed them. <see cref="Save"/> keeps that.</summary>
    public void ResetAll()
    {
        Current = newPlayerSettings;
    }

    /// <summary>Writes the settings to the player's files if they changed.</summary>
    /// <remarks>
    /// A menu calls this in every step, except while the mouse drags a volume. Call it too when your game leaves a menu.
    /// </remarks>
    public void Save()
    {
        if (Current != saved)
        {
            // Also after a failure, so that the game does not try again in every step.
            saved = Current;
            files.Write(PlayerSettings.FileName, Current, PlayerSettings.Format);
        }
    }

    /// <summary>
    /// Takes what a new player has for a setting of the engine, such as the size of the texts, when the page no longer offers what was
    /// saved. A setting without a line on the page stays as it is.
    /// </summary>
    private static PlayerSettings ReplaceRemovedChoices(SettingsScreen? page, PlayerSettings ofNewPlayer, PlayerSettings settings)
    {
        foreach (SettingsLine line in page?.Lines.Where(line => line.Name is null && line.Choices is not null) ?? [])
        {
            string? chosen = SettingsValues.GetChoice(line, settings);

            if (line.Choices!.All(choice => choice.Id != chosen) && SettingsValues.GetChoice(line, ofNewPlayer) is string first)
            {
                settings = SettingsValues.WithChoice(line, settings, first);
            }
        }

        return settings;
    }

    /// <summary>Takes only lines that the game still has, and those that are new from the settings of a new player.</summary>
    private static IReadOnlyDictionary<string, string>? MergeChoices(
        IReadOnlyDictionary<string, string>? kept, IReadOnlyDictionary<string, string>? ofNewPlayer, SettingsScreen? page)
    {
        return ofNewPlayer?.ToDictionary(
            line => line.Key,
            line => kept?.GetValueOrDefault(line.Key) is string choice && IsOnPage(page, line.Key, choice) ? choice : line.Value);
    }

    private static bool IsOnPage(SettingsScreen? page, string name, string choice)
    {
        SettingsLine? line = page?.Lines.FirstOrDefault(line => line.Name == name);
        return line?.Choices is null || line.Choices.Any(known => known.Id == choice);
    }
}
