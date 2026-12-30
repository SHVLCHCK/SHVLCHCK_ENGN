// 261229_code
// 261229_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>What a player can change on a page for settings. A game leaves out what it does not have.</summary>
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

    /// <summary>Gets the volume of everything together, from 0 for silent to 100, or null in a game without it.</summary>
    [DataValue("The volume of everything together, from 0 for silent to 100. It is 100 if it is left out.", Minimum = 0, Maximum = 100)]
    public int? MainVolume { get; init; }

    /// <summary>Gets whether nothing is heard while the player uses another program, or null in a game that does not ask.</summary>
    [DataValue("Whether nothing is heard while the player uses another program. false if it is left out.")]
    public bool? IsSilentInBackground { get; init; }

    /// <summary>Gets how voices speak, or null in a game without voices.</summary>
    [DataValue("Whether people say words and murmur, only murmur, or are not heard. It is wordsAndMurmurs if it is left out.")]
    public VoicesSetting? Voices { get; init; }

    /// <summary>Gets whether effects are calm, or null in a game that does not ask.</summary>
    [DataValue(
        "Whether the picture is calm: no shaking, flashing or flickering, and less that moves. false if it is left out.")]
    public bool? IsCalm { get; init; }

    /// <summary>Gets how large texts are, or null in a game that does not ask.</summary>
    [DataValue("How large texts are. It is normal if it is left out.")]
    public ReadingSize? TextSize { get; init; }

    /// <summary>Gets how fast the words of a story appear, or null in a game that does not ask.</summary>
    [DataValue("How fast the words of a story appear. It is normal if it is left out.")]
    public ReadingSpeed? TextSpeed { get; init; }

    /// <summary>
    /// Gets what the player chose in the lines that only this game has, by the names of the lines, or null in a game without them.
    /// <see cref="SettingsKeeper.GetChoice"/> reads one.
    /// </summary>
    [DataValue(
        "What is chosen in the lines that only this game has, such as \"difficulty\": \"normal\". The names are those in "
            + "settings-page.json.")]
    public IReadOnlyDictionary<string, string>? Choices { get; init; }

    /// <summary>Gets <see cref="MainVolume"/> in the form that the sound mixer's <c>MainVolume</c> takes. Without one, it is the loudest.</summary>
    [JsonIgnore]
    public float MainLoudness => ToLoudness(ShownMainVolume);

    /// <summary>
    /// Gets how many times as high as normal texts are, from <see cref="TextSize"/>: 1, 1.25 or 1.5. Multiply the line heights of the game's
    /// own texts with it. Menus take <see cref="MenuStyle.WithTextSize"/> instead.
    /// </summary>
    [JsonIgnore]
    public float TextScale => GetTextScale(TextSize);

    /// <summary>Gets <see cref="Voices"/>, or the first way to speak when the game does not ask.</summary>
    [JsonIgnore]
    public VoicesSetting VoicesOrFirst => Voices ?? VoicesSetting.WordsAndMurmurs;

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

    /// <summary>Gets the main volume that a menu shows.</summary>
    internal int ShownMainVolume => MainVolume ?? LoudestVolume;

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
        ReportOptionalSettings(state);
    }

    /// <summary>Gives how many times as high as normal texts of a size are.</summary>
    internal static float GetTextScale(ReadingSize? size)
    {
        return size switch
        {
            ReadingSize.Large => 1.25f,
            ReadingSize.Largest => 1.5f,
            _ => 1f,
        };
    }

    /// <summary>Adds only what the game has, so that the reports of games without these settings stay the same.</summary>
    private void ReportOptionalSettings(GameState state)
    {
        if (MainVolume is int mainVolume)
        {
            state.Add("mainVolume", mainVolume);
        }

        if (IsSilentInBackground is bool isSilentInBackground)
        {
            state.Add("isSilentInBackground", isSilentInBackground);
        }

        if (Voices is VoicesSetting voices)
        {
            state.Add("voices", voices);
        }

        if (IsCalm is bool isCalm)
        {
            state.Add("isCalm", isCalm);
        }

        if (TextSize is ReadingSize textSize)
        {
            state.Add("textSize", textSize);
        }

        if (TextSpeed is ReadingSpeed textSpeed)
        {
            state.Add("textSpeed", textSpeed);
        }

        foreach ((string name, string choice) in Choices ?? new Dictionary<string, string>())
        {
            state.Add(name, choice);
        }
    }

    /// <summary>Ears notice changes of quiet sounds more, so half the volume is a quarter of the loudness.</summary>
    private static float ToLoudness(int percent)
    {
        float part = percent / 100f;
        return part * part;
    }
}
