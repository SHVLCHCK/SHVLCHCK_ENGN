// 261228_code
// 261228_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>What a player can change on a settings screen: the volumes and full screen.</summary>
/// <remarks>
/// These are the contents of <c>settings.json</c>. The one in the game's data has the settings of a new player. The player's own
/// one has the same format, and <see cref="SettingsKeeper"/> keeps it. Its schema is <c>schemas/settings.schema.json</c>.
/// </remarks>
public sealed record PlayerSettings
{
    /// <summary>The name of the file, in the game's data folder and among the player's files.</summary>
    public const string FileName = "settings.json";

    private const int LoudestVolume = 100;

    /// <summary>Gets the format of the file.</summary>
    public static DataFormat<PlayerSettings> Format { get; } = new(
        "settings", version: 1, "What a player can change on the settings screen.", MenusJson.Default.PlayerSettings);

    /// <summary>Gets the volume of the music, from 0 for silent to 100.</summary>
    [DataValue("The volume of the music, from 0 for silent to 100.", Minimum = 0, Maximum = 100)]
    public required int MusicVolume { get; init; }

    /// <summary>Gets the volume of all other sounds, from 0 for silent to 100.</summary>
    [DataValue("The volume of all other sounds, from 0 for silent to 100.", Minimum = 0, Maximum = 100)]
    public required int EffectsVolume { get; init; }

    /// <summary>
    /// Gets the volume of the voices, from 0 for silent to 100. It is null in a game without voices, and in files that were saved
    /// before a game had them. <see cref="SettingsKeeper"/> then takes the one of a new player.
    /// </summary>
    [DataValue("The volume of the voices, from 0 for silent to 100. A game without voices leaves it out.", Minimum = 0, Maximum = 100)]
    public int? VoicesVolume { get; init; }

    /// <summary>
    /// Gets how strongly the gamepad vibrates, from 0 for not at all to 100. It is null in a game without vibration, and in files
    /// that were saved before a game had it. <see cref="SettingsKeeper"/> then takes the one of a new player.
    /// </summary>
    [DataValue("How strongly the gamepad vibrates, from 0 for off to 100. A game without vibration leaves it out.", Minimum = 0, Maximum = 100)]
    public int? VibrationStrength { get; init; }

    /// <summary>Gets whether the game covers the whole screen.</summary>
    [DataValue("Whether the game covers the whole screen.")]
    public required bool IsFullScreen { get; init; }

    /// <summary>Gets <see cref="MusicVolume"/> in the form that the sound mixer's <c>MusicVolume</c> takes.</summary>
    [JsonIgnore]
    public float MusicLoudness => ToLoudness(MusicVolume);

    /// <summary>Gets <see cref="EffectsVolume"/> in the form that the sound mixer's <c>EffectsVolume</c> takes.</summary>
    [JsonIgnore]
    public float EffectsLoudness => ToLoudness(EffectsVolume);

    /// <summary>
    /// Gets <see cref="VoicesVolume"/> in the form that the sound mixer's <c>VoicesVolume</c> takes. Without one, it is the loudest.
    /// </summary>
    [JsonIgnore]
    public float VoicesLoudness => ToLoudness(ShownVoicesVolume);

    /// <summary>
    /// Gets <see cref="VibrationStrength"/> in the form that <see cref="GamepadVibration.PlayerStrength"/> takes. Without one, it
    /// is the strongest.
    /// </summary>
    [JsonIgnore]
    public float VibrationShare => ShownVibrationStrength / 100f;

    /// <summary>Gets the strength of the vibration that a menu shows.</summary>
    internal int ShownVibrationStrength => VibrationStrength ?? LoudestVolume;

    /// <summary>Gets the volume of the voices that a menu shows.</summary>
    internal int ShownVoicesVolume => VoicesVolume ?? LoudestVolume;

    /// <summary>Adds the settings to what a game reports about itself.</summary>
    /// <param name="state">The group for them, such as <c>state.AddGroup("settings")</c>.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Add("musicVolume", MusicVolume);
        state.Add("effectsVolume", EffectsVolume);

        if (VoicesVolume is int voicesVolume)
        {
            state.Add("voicesVolume", voicesVolume);
        }

        if (VibrationStrength is int vibrationStrength)
        {
            state.Add("vibrationStrength", vibrationStrength);
        }

        state.Add("isFullScreen", IsFullScreen);
    }

    /// <summary>Ears notice changes of quiet sounds more, so half the volume is a quarter of the loudness.</summary>
    private static float ToLoudness(int percent)
    {
        float part = percent / 100f;
        return part * part;
    }
}
