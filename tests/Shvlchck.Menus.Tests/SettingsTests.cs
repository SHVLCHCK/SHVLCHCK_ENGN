// 261228_code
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
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((PlayerSettings.Format.CreateSchema(), "schemas/settings.schema.json"));
    }

    private SettingsKeeper Open(PlayerSettings? newPlayer = null)
    {
        SafePlayerFiles files = new(PlayerFiles.InFolder(folder.FullPath), warnings);
        return new SettingsKeeper(files, newPlayer ?? TestMenus.NewPlayer);
    }
}
