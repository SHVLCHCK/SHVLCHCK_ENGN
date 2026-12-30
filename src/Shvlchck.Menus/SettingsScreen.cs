// 261230_code
// 261229_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>What a line of the page for settings shows and changes. The page does all of it without any code of the game.</summary>
[JsonConverter(typeof(DataEnumConverter<SettingsLineKind>))]
public enum SettingsLineKind
{
    /// <summary>The volume of everything together, with a bar.</summary>
    MainVolume,

    /// <summary>The volume of all sounds that are neither music nor voices, with a bar.</summary>
    EffectsVolume,

    /// <summary>The volume of the music, with a bar.</summary>
    MusicVolume,

    /// <summary>The volume of the voices, with a bar.</summary>
    VoicesVolume,

    /// <summary>Whether nothing is heard while the player uses another program.</summary>
    SilentInBackground,

    /// <summary>How voices speak. Its choices are those of <see cref="VoicesSetting"/>.</summary>
    Voices,

    /// <summary>Whether the game covers the whole screen.</summary>
    FullScreen,

    /// <summary>Whether effects are calm.</summary>
    Calm,

    /// <summary>How large texts are. Its choices are those of <see cref="ReadingSize"/>.</summary>
    TextSize,

    /// <summary>How fast the words of a story appear. Its choices are those of <see cref="ReadingSpeed"/>.</summary>
    TextSpeed,

    /// <summary>Opens the page for keys and buttons.</summary>
    Keys,

    /// <summary>How strongly the gamepad vibrates, with a bar.</summary>
    Vibration,

    /// <summary>Shows the folder with the player's files.</summary>
    SaveFolder,

    /// <summary>Makes the game portable, and ends that again.</summary>
    Portable,

    /// <summary>Gives the player all settings of a new player, after a question.</summary>
    OriginalSettings,
}

/// <summary>One of the things that a line of the page for settings can be set to, for data files.</summary>
public sealed record SettingsChoice
{
    /// <summary>Gets the name that the game knows.</summary>
    [DataValue(
        "The name that the game knows. For \"voices\" it is wordsAndMurmurs, onlyMurmurs or silent, for \"textSize\" normal, large or "
            + "largest, and for \"textSpeed\" slow, normal, fast or atOnce.")]
    public required string Id { get; init; }

    /// <summary>Gets what players read.</summary>
    [DataValue("What players read, such as \"Hard\".")]
    public required string Text { get; init; }
}

/// <summary>A line of the page for settings, for data files. It has either a setting that the engine knows or a name of its own.</summary>
public sealed record SettingsLine
{
    /// <summary>Gets what players read.</summary>
    [DataValue("What players read, such as \"Music\".")]
    public required string Text { get; init; }

    /// <summary>Gets the setting of the engine, or null for a line that only this game has.</summary>
    [DataValue("The setting that the line shows and changes. A line has either this or 'name'.")]
    public SettingsLineKind? Setting { get; init; }

    /// <summary>Gets the name of a line that only this game has, or null.</summary>
    [DataValue(
        "The name of a line that only this game has, such as \"difficulty\". The game asks its SettingsKeeper for it, and settings.json has "
            + "what a new player gets. A line has either this or 'setting'.",
        Pattern = "^[a-z][a-zA-Z0-9]*$",
        PatternMeaning = "letters and digits with a small letter at the start, such as difficulty or gameSpeed")]
    public string? Name { get; init; }

    /// <summary>Gets what the line can be set to, or null for one without choices.</summary>
    [DataValue(
        "What the line can be set to, in their order. Only \"voices\", \"textSize\", \"textSpeed\" and lines with a 'name' have choices, and "
            + "they need at least two.")]
    public IReadOnlyList<SettingsChoice>? Choices { get; init; }

    /// <summary>Gets what the page says while the line is selected, or null.</summary>
    [DataValue("What the page says while the line is selected, such as what calm effects are. Without it, it says nothing.")]
    public string? Note { get; init; }
}

/// <summary>A part of the page for settings, such as sound, for data files.</summary>
public sealed record SettingsPart
{
    /// <summary>Gets the text above the lines.</summary>
    [DataValue("The text above the lines, such as \"Sound\".")]
    public required string Heading { get; init; }

    /// <summary>Gets the lines.</summary>
    [DataValue("The lines from top to bottom. A part without lines does not show.")]
    public required IReadOnlyList<SettingsLine> Lines { get; init; }
}

/// <summary>What the page for settings says about a portable game, for data files. It is a part of <see cref="SettingsTexts"/>.</summary>
public sealed record PortableTexts
{
    /// <summary>Gets the text of the line in a game that is portable.</summary>
    [DataValue("The line in a game that is portable, such as \"Stop being portable\".")]
    public required string Stop { get; init; }

    /// <summary>Gets what the page says about that line while it is selected.</summary>
    [DataValue("What the page says about that line while it is selected, instead of the 'note' of the line. Say that the folder data becomes an archive.")]
    public required string StopNote { get; init; }

    /// <summary>Gets the message after the game became portable.</summary>
    [DataValue("The message after the game became portable. {folder} becomes the folder that it uses now.")]
    public required string Started { get; init; }

    /// <summary>Gets the message after the game stopped being portable.</summary>
    [DataValue("The message after the game stopped being portable. {folder} becomes the folder that it uses now, and {archive} the name of the archive "
        + "beside the game that has everything from the folder data.")]
    public required string Stopped { get; init; }

    /// <summary>Gets the question before files of the player are replaced.</summary>
    [DataValue("The question when the player's own folder has other files that would be replaced.")]
    public required string ReplaceQuestion { get; init; }

    /// <summary>Gets the message when copying did not work.</summary>
    [DataValue("The message when the files could not be copied. Say that nothing is lost.")]
    public required string Failed { get; init; }

    /// <summary>Gets why it is impossible on a freshly downloaded game on a Mac.</summary>
    [DataValue("Why it is impossible while macOS runs a fresh download from a hidden place. Say that the game has to be moved with Finder first.")]
    public required string HiddenPlace { get; init; }

    /// <summary>Gets why it is impossible from inside a download.</summary>
    [DataValue("Why it is impossible when the game was started from inside its download. Say that it has to be unpacked first.")]
    public required string TemporaryPlace { get; init; }

    /// <summary>Gets why it is impossible where nothing can be written.</summary>
    [DataValue("Why it is impossible where nothing can be written beside the game.")]
    public required string CannotWrite { get; init; }

    /// <summary>Gets why it is impossible beside another portable game.</summary>
    [DataValue("Why it is impossible when another game keeps its files in the same place.")]
    public required string OtherGame { get; init; }

    /// <summary>Gets why it is impossible when there are files beside the game already.</summary>
    [DataValue("Why it is impossible when there are saved games beside the game already. The game uses them after a restart.")]
    public required string HasFilesAlready { get; init; }

    /// <summary>Gets why it is impossible in a game that is still being made.</summary>
    [DataValue("Why it is impossible in a game that is not exported yet. Players never read this.")]
    public required string NotExported { get; init; }
}

/// <summary>What the page for settings says, for data files. It is a part of a <see cref="SettingsScreen"/>.</summary>
public sealed record SettingsTexts
{
    /// <summary>Gets the text of the line that leaves the page.</summary>
    [DataValue("The line that leaves the page.")]
    public required string Back { get; init; }

    /// <summary>Gets the answer yes.</summary>
    [DataValue("The answer to a question that does it.")]
    public required string Yes { get; init; }

    /// <summary>Gets the answer no.</summary>
    [DataValue("The answer to a question that changes nothing.")]
    public required string No { get; init; }

    /// <summary>Gets where the files are, or null for a page without that line.</summary>
    [DataValue("What the page says about the line \"saveFolder\", which needs it. {folder} becomes the folder.")]
    public string? SaveFolder { get; init; }

    /// <summary>Gets the question before all settings are reset, or null for a page without that line.</summary>
    [DataValue("The question before everything on the page is as for a new player, which the line \"originalSettings\" needs.")]
    public string? OriginalSettingsQuestion { get; init; }

    /// <summary>Gets the message after all settings were reset, or null for a page without that line.</summary>
    [DataValue("The message after that, which the line \"originalSettings\" needs too.")]
    public string? OriginalSettingsDone { get; init; }

    /// <summary>Gets the texts about a portable game, or null for a page without that line.</summary>
    [DataValue("What the line \"portable\" needs.")]
    public PortableTexts? Portable { get; init; }
}

/// <summary>The page on which players change their settings: the contents of <c>settings-page.json</c>.</summary>
/// <remarks>
/// Give it to a <see cref="SettingsMenu"/>. Text sizes and most colors come from the <see cref="MenuStyle"/>, and all places are in its unit.
/// Its schema is <c>schemas/settings-page.schema.json</c>.
/// </remarks>
public sealed record SettingsScreen
{
    /// <summary>The name of the file in the game's data folder.</summary>
    public const string FileName = "settings-page.json";

    /// <summary>Gets the format of the file.</summary>
    public static DataFormat<SettingsScreen> Format { get; } = new(
        "settings-page", version: 1, "The page on which players change their settings.", MenusJson.Default.SettingsScreen);

    /// <summary>Gets the large text.</summary>
    [DataValue("The large text.")]
    public required string Heading { get; init; }

    /// <summary>Gets where the top of the heading is.</summary>
    [DataValue("Where the top of the heading is.", Minimum = 0, Maximum = 10000)]
    public required float HeadingTop { get; init; }

    /// <summary>Gets the parts of the page.</summary>
    [DataValue("The parts of the page from top to bottom. Leave out every line that the game does not need.")]
    public required IReadOnlyList<SettingsPart> Parts { get; init; }

    /// <summary>Gets where the top of the first line is.</summary>
    [DataValue("Where the top of the first line is.", Minimum = 0, Maximum = 10000)]
    public required float ListTop { get; init; }

    /// <summary>Gets the height of all lines that show at once.</summary>
    [DataValue(
        "The height of all lines that show at once. When there are more, the list scrolls. Fewer lines fit when the player chose larger texts.",
        Minimum = 1,
        Maximum = 10000)]
    public required float ListHeight { get; init; }

    /// <summary>Gets the height of a line.</summary>
    [DataValue("The height of a line with texts of normal size.", Minimum = 1, Maximum = 1000)]
    public required float RowHeight { get; init; }

    /// <summary>Gets the width of a line.</summary>
    [DataValue("The width of a line.", Minimum = 10, Maximum = 10000)]
    public required float RowWidth { get; init; }

    /// <summary>Gets where the top of the message is.</summary>
    [DataValue("Where the top of the message is, which explains the selected line. A long one gets several lines.", Minimum = 0, Maximum = 10000)]
    public required float MessageTop { get; init; }

    /// <summary>Gets the height that the message can have.</summary>
    [DataValue(
        "The height that the message can have. One that needs more is written smaller. Three lines of texts of normal size are a good height.",
        Minimum = 1,
        Maximum = 10000)]
    public required float MessageHeight { get; init; }

    /// <summary>Gets the color of a line that cannot be used now.</summary>
    [DataValue("The color of a line that cannot be used now.")]
    public required Color UnavailableColor { get; init; }

    /// <summary>Gets the color of a message that the player should notice.</summary>
    [DataValue("The color of a message that the player should notice, such as why a line cannot be used.")]
    public required Color WarningColor { get; init; }

    /// <summary>Gets the texts that belong to no line.</summary>
    [DataValue("The texts that belong to no line.")]
    public required SettingsTexts Texts { get; init; }

    /// <summary>Gets all lines of all parts.</summary>
    [JsonIgnore]
    internal IEnumerable<SettingsLine> Lines => Parts.SelectMany(part => part.Lines);
}
