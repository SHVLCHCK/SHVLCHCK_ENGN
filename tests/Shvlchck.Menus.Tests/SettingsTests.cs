// 261230_code
// 261226_documentation
using System.Text.Json.Nodes;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Menus.Tests;

public sealed class SettingsTests : IDisposable
{
    private static readonly PlayerSettings Changed = new() { MusicVolume = 0, EffectsVolume = 100, IsFullScreen = true };

    private readonly TemporaryFolder folder = new();
    private readonly StringWriter warnings = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void SettingsAreWrittenOnlyWhenTheyChanged()
    {
        SettingsKeeper keeper = Open();
        Assert.Equal(TestMenus.NewPlayer, keeper.Current);
        keeper.Save();
        Assert.Empty(Directory.GetFiles(folder.FullPath));

        keeper.Current = Changed;
        keeper.Save();

        Assert.Equal(Changed, Open().Current);
        Assert.Empty(warnings.ToString());
    }

    /// <summary>These files are on the computers of players, so they must stay readable.</summary>
    [Fact]
    public void AFileFromAnEarlierGameCanStillBeRead()
    {
        File.WriteAllText(
            folder.PathTo(PlayerSettings.FileName),
            """{ "formatVersion": 1, "musicVolume": 0, "effectsVolume": 100, "isFullScreen": true }""");

        Assert.Equal(Changed, Open().Current);
    }

    [Fact]
    public void AFileFromBeforeTheVoicesGetsTheVolumeOfANewPlayer()
    {
        PlayerSettings newPlayer = TestMenus.NewPlayer with { VoicesVolume = 70 };
        const string OldFile = """{ "formatVersion": 1, "musicVolume": 0, "effectsVolume": 100, "isFullScreen": true }""";
        File.WriteAllText(folder.PathTo(PlayerSettings.FileName), OldFile);

        SettingsKeeper keeper = Open(newPlayer);
        keeper.Save();

        Assert.Equal(Changed with { VoicesVolume = 70 }, keeper.Current);
        Assert.Equal(OldFile, File.ReadAllText(folder.PathTo(PlayerSettings.FileName)));

        keeper.Current = keeper.Current with { VoicesVolume = 0 };
        keeper.Save();
        Assert.Equal(0, Open(newPlayer).Current.VoicesVolume);
    }

    [Fact]
    public void AGameWithoutVoicesDoesNotWriteTheirVolume()
    {
        SettingsKeeper keeper = Open();
        keeper.Current = Changed;
        keeper.Save();

        Assert.DoesNotContain("voices", File.ReadAllText(folder.PathTo(PlayerSettings.FileName)));
        Assert.Equal(1f, Changed.VoicesLoudness);
    }

    /// <summary>A file of each version so far: with two volumes, then with voices, then with vibration, and now with everything.</summary>
    [Theory]
    [InlineData("""{ "formatVersion": 1, "musicVolume": 0, "effectsVolume": 100, "isFullScreen": true }""")]
    [InlineData("""{ "formatVersion": 1, "musicVolume": 0, "effectsVolume": 100, "voicesVolume": 70, "isFullScreen": true }""")]
    [InlineData(
        """{ "formatVersion": 1, "musicVolume": 0, "effectsVolume": 100, "voicesVolume": 70, "vibrationStrength": 40, "isFullScreen": true }""")]
    [InlineData(
        """
        {
          "formatVersion": 1, "musicVolume": 0, "effectsVolume": 100, "voicesVolume": 70, "vibrationStrength": 40, "isFullScreen": true,
          "mainVolume": 90, "isSilentInBackground": true, "voices": "onlyMurmurs", "isCalm": true, "textSize": "large",
          "textSpeed": "atOnce", "choices": { "difficulty": "hard" }
        }
        """)]
    public void AFileOfEveryVersionGetsWhatIsMissingFromANewPlayer(string file)
    {
        PlayerSettings full = Changed with
        {
            VoicesVolume = 70,
            VibrationStrength = 40,
            MainVolume = 90,
            IsSilentInBackground = true,
            Voices = VoicesSetting.OnlyMurmurs,
            IsCalm = true,
            TextSize = ReadingSize.Large,
            TextSpeed = ReadingSpeed.AtOnce,
        };
        File.WriteAllText(folder.PathTo(PlayerSettings.FileName), file);

        SettingsKeeper keeper = Open(full with { Choices = new Dictionary<string, string> { ["difficulty"] = "hard" } });

        Assert.Equal(full, keeper.Current with { Choices = null });
        Assert.Equal("hard", keeper.GetChoice("difficulty"));
        Assert.Empty(warnings.ToString());
    }

    [Fact]
    public void AChoiceThatTheGameNoLongerHasCountsAsNotMade()
    {
        File.WriteAllText(
            folder.PathTo(PlayerSettings.FileName),
            """
            {
              "formatVersion": 1, "musicVolume": 0, "effectsVolume": 100, "isFullScreen": true,
              "choices": { "difficulty": "nightmare", "weather": "rain" }
            }
            """);
        SafePlayerFiles files = new(PlayerFiles.InFolder(folder.FullPath), warnings);

        SettingsKeeper keeper = new(files, TestSettingsPage.NewPlayer, TestSettingsPage.Screen);

        Assert.Equal("normal", keeper.GetChoice("difficulty"));
        Assert.Contains("SHV6001", Assert.Throws<ShvlchckException>(() => keeper.GetChoice("weather")).Message);
    }

    [Fact]
    public void TheMainVolumeIsFullWhenTheGameDoesNotHaveIt()
    {
        Assert.Equal(1f, Changed.MainLoudness);
        Assert.Equal(0.25f, (Changed with { MainVolume = 50 }).MainLoudness);
        Assert.Equal(VoicesSetting.WordsAndMurmurs, Changed.VoicesOrFirst);
    }

    [Fact]
    public void LargerTextsMakeHigherLinesThatStayOnTheScreen()
    {
        Assert.Same(TestMenus.Style, TestMenus.Style.WithTextSize(null));
        Assert.Same(TestMenus.Style, TestMenus.Style.WithTextSize(ReadingSize.Normal));

        MenuStyle largest = TestMenus.Style.WithTextSize(ReadingSize.Largest);
        Assert.Equal((45f, 30f, 75f, 580f), (largest.Item.LineHeight, largest.Note.LineHeight, largest.RowHeight, largest.RowWidth));
        Assert.Equal(TestMenus.Style.Heading, largest.Heading);
        Assert.Equal(25f, TestMenus.Style.Note.WithTextSize(ReadingSize.Large).LineHeight);
    }

    [Fact]
    public void DamagedSettingsStartAnew()
    {
        File.WriteAllText(folder.PathTo(PlayerSettings.FileName), """{ "formatVersion": 1, "musicVolume": 900 }""");

        Assert.Equal(TestMenus.NewPlayer, Open().Current);
        Assert.Contains("SHV3006", warnings.ToString());
    }

    [Fact]
    public void AFailedWriteIsNotTriedAgainInEveryStep()
    {
        Directory.CreateDirectory(folder.PathTo(PlayerSettings.FileName));
        SettingsKeeper keeper = Open();
        keeper.Current = Changed;

        keeper.Save();
        string warningsAfterFirst = warnings.ToString();
        keeper.Save();

        Assert.NotEmpty(warningsAfterFirst);
        Assert.Equal(warningsAfterFirst, warnings.ToString());
        Assert.Equal(Changed, keeper.Current);
    }

    [Fact]
    public void HalfTheVolumeIsAQuarterOfTheLoudness()
    {
        PlayerSettings settings = Changed with { MusicVolume = 50 };

        Assert.Equal((0.25f, 1f), (settings.MusicLoudness, settings.EffectsLoudness));
        Assert.Equal(0.25f, (Changed with { VoicesVolume = 50 }).VoicesLoudness);
        Assert.Equal(0f, Changed.MusicLoudness);
    }

    [Fact]
    public void AFileFromBeforeTheVibrationGetsTheStrengthOfANewPlayer()
    {
        PlayerSettings newPlayer = TestMenus.NewPlayer with { VibrationStrength = 70 };
        File.WriteAllText(
            folder.PathTo(PlayerSettings.FileName),
            """{ "formatVersion": 1, "musicVolume": 0, "effectsVolume": 100, "isFullScreen": true }""");

        Assert.Equal(Changed with { VibrationStrength = 70 }, Open(newPlayer).Current);
    }

    [Fact]
    public void TheStrengthOfTheVibrationIsAShareFromNoneToAll()
    {
        Assert.Equal(1f, Changed.VibrationShare);
        Assert.Equal(0.3f, (Changed with { VibrationStrength = 30 }).VibrationShare, 0.0001f);
        Assert.Equal(0f, (Changed with { VibrationStrength = 0 }).VibrationShare);

        GameState state = new();
        (Changed with { VibrationStrength = 30 }).ReportState(state);
        Assert.Equal(30, (int?)JsonNode.Parse(state.ToJson())!["vibrationStrength"]);
    }

    [Fact]
    public void TheStateHasAllSettings()
    {
        GameState state = new();
        Changed.ReportState(state);

        Assert.True(JsonNode.DeepEquals(
            JsonNode.Parse("""{ "musicVolume": 0, "effectsVolume": 100, "isFullScreen": true }"""), JsonNode.Parse(state.ToJson())));

        GameState withVoices = new();
        (Changed with { VoicesVolume = 30 }).ReportState(withVoices);
        Assert.Equal(30, (int?)JsonNode.Parse(withVoices.ToJson())!["voicesVolume"]);

        GameState withMore = new();
        (TestSettingsPage.NewPlayer with { IsCalm = true, TextSize = ReadingSize.Large }).ReportState(withMore);
        JsonNode more = JsonNode.Parse(withMore.ToJson())!;
        Assert.Equal((true, "large", "normal"), ((bool?)more["isCalm"], (string?)more["textSize"], (string?)more["difficulty"]));
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (PlayerSettings.Format.CreateSchema(), "schemas/settings.schema.json"),
            (SettingsScreen.Format.CreateSchema(), "schemas/settings-page.schema.json"),
            (ManualScreen.Format.CreateSchema(), "schemas/manual-page.schema.json"));
    }

    [Fact]
    public void ASizeSpeedOrWayToSpeakThatThePageNoLongerHasBecomesThatOfANewPlayer()
    {
        PlayerSettings newPlayer = TestSettingsPage.NewPlayer with { TextSize = ReadingSize.Large };
        PlayerSettings saved = newPlayer with
        {
            TextSize = ReadingSize.Largest,
            TextSpeed = ReadingSpeed.AtOnce,
            Voices = VoicesSetting.Silent,
        };
        SettingsScreen page = TestSettingsPage.WithLines(
            TestSettingsPage.Line("Text size", SettingsLineKind.TextSize, "normal", "large"),
            TestSettingsPage.Line("Text speed", SettingsLineKind.TextSpeed, "slow", "normal"),
            TestSettingsPage.Line("People speak", SettingsLineKind.Voices, "wordsAndMurmurs", "onlyMurmurs"));

        SettingsKeeper keeper = Keep(saved, newPlayer, page);

        Assert.Equal(
            (ReadingSize.Large, ReadingSpeed.Normal, VoicesSetting.WordsAndMurmurs),
            (keeper.Current.TextSize, keeper.Current.TextSpeed!.Value, keeper.Current.Voices!.Value));
    }

    [Fact]
    public void ASettingWithoutALineOnThePageStaysAsItWasSaved()
    {
        PlayerSettings saved = TestSettingsPage.NewPlayer with { TextSize = ReadingSize.Largest };
        SettingsScreen page = TestSettingsPage.WithLines(TestSettingsPage.Line("Full screen", SettingsLineKind.FullScreen));

        Assert.Equal(ReadingSize.Largest, Keep(saved, TestSettingsPage.NewPlayer, page).Current.TextSize);
    }

    private static SettingsKeeper Keep(PlayerSettings saved, PlayerSettings newPlayer, SettingsScreen page)
    {
        PlayerFiles player = PlayerFiles.InMemory();
        player.Write(PlayerSettings.FileName, saved, PlayerSettings.Format);
        return new SettingsKeeper(new SafePlayerFiles(player, TextWriter.Null), newPlayer, page);
    }

    private SettingsKeeper Open(PlayerSettings? newPlayer = null)
    {
        SafePlayerFiles files = new(PlayerFiles.InFolder(folder.FullPath), warnings);
        return new SettingsKeeper(files, newPlayer ?? TestMenus.NewPlayer);
    }
}
