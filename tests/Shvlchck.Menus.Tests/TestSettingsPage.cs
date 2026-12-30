// 261230_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Menus.Tests;

/// <summary>A page with every line that the engine knows, and one that only this game has.</summary>
internal static class TestSettingsPage
{
    /// <summary>The settings that belong to the page.</summary>
    public static PlayerSettings NewPlayer { get; } = new()
    {
        MusicVolume = 50,
        EffectsVolume = 80,
        VoicesVolume = 70,
        IsFullScreen = false,
        Choices = new Dictionary<string, string> { ["difficulty"] = "normal" },
    };

    public static PortableTexts Portable { get; } = new()
    {
        Stop = "Stop being portable",
        StopNote = "Copies back",
        Started = "Started: {folder}",
        Stopped = "Stopped: {folder}, {archive}",
        ReplaceQuestion = "Replace?",
        Failed = "Failed",
        HiddenPlace = "Hidden",
        TemporaryPlace = "Temporary",
        CannotWrite = "Read only",
        OtherGame = "Another game",
        HasFilesAlready = "Has files",
        NotExported = "Not exported",
    };

    /// <summary>The lines are 40 high from 60 on, and 5 of them show. They are from 50 to 550.</summary>
    public static SettingsScreen Screen { get; } = new()
    {
        Heading = "Settings",
        HeadingTop = 10f,
        Parts =
        [
            new SettingsPart
            {
                Heading = "Sound",
                Lines =
                [
                    Line("All sounds", SettingsLineKind.MainVolume),
                    Line("Effects", SettingsLineKind.EffectsVolume),
                    Line("Music", SettingsLineKind.MusicVolume),
                    Line("Voices", SettingsLineKind.VoicesVolume),
                    Line("Silent in the background", SettingsLineKind.SilentInBackground),
                    Line("People speak", SettingsLineKind.Voices, "wordsAndMurmurs", "onlyMurmurs", "silent"),
                ],
            },
            new SettingsPart
            {
                Heading = "Picture",
                Lines =
                [
                    Line("Full screen", SettingsLineKind.FullScreen),
                    Line("Calm effects", SettingsLineKind.Calm) with { Note = "Nothing shakes." },
                    Line("Text size", SettingsLineKind.TextSize, "normal", "large", "largest"),
                    Line("Text speed", SettingsLineKind.TextSpeed, "slow", "normal", "fast", "atOnce"),
                ],
            },
            new SettingsPart
            {
                Heading = "Controls",
                Lines = [Line("Keys and buttons", SettingsLineKind.Keys), Line("Vibration", SettingsLineKind.Vibration)],
            },
            new SettingsPart { Heading = "Nothing", Lines = [] },
            new SettingsPart
            {
                Heading = "Game",
                Lines =
                [
                    new SettingsLine { Text = "Difficulty", Name = "difficulty", Choices = Choices("easy", "normal", "hard") },
                    Line("Open the folder", SettingsLineKind.SaveFolder),
                    Line("Make portable", SettingsLineKind.Portable),
                    Line("Original settings", SettingsLineKind.OriginalSettings),
                ],
            },
        ],
        ListTop = 60f,
        ListHeight = 200f,
        RowHeight = 40f,
        RowWidth = 500f,
        MessageTop = 300f,
        MessageHeight = 60f,
        UnavailableColor = Color.Black,
        WarningColor = Color.White,
        Texts = new SettingsTexts
        {
            Back = "Back",
            Yes = "Yes",
            No = "No",
            SaveFolder = "Files: {folder}",
            OriginalSettingsQuestion = "Everything?",
            OriginalSettingsDone = "Done",
            Portable = Portable,
        },
    };

    /// <summary>Gives the page with other lines in its only part.</summary>
    public static SettingsScreen WithLines(params SettingsLine[] lines)
    {
        return Screen with { Parts = [new SettingsPart { Heading = "Part", Lines = lines }] };
    }

    public static SettingsLine Line(string text, SettingsLineKind setting, params string[] choices)
    {
        return new SettingsLine { Text = text, Setting = setting, Choices = choices.Length == 0 ? null : Choices(choices) };
    }

    private static SettingsChoice[] Choices(params string[] names)
    {
        return [.. names.Select(name => new SettingsChoice { Id = name, Text = $"[{name}]" })];
    }
}
