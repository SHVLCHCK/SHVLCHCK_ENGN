// 261230_code
// 261230_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Engine.Intro;
using Shvlchck.Menus;

namespace Shvlchck.Engine.Tests.Intro;

public sealed class IntroSettingsTests : IDisposable
{
    private readonly TestGameData game = new();
    private readonly PlayerFiles files = PlayerFiles.InMemory();

    public void Dispose()
    {
        game.Dispose();
    }

    [Fact]
    public void WithoutAnyFileItIsLoudAndInAWindow()
    {
        Assert.Equal(new IntroSettings(100, 100, false, false), Read());
    }

    [Fact]
    public void ANewPlayerGetsTheSettingsOfTheGame()
    {
        game.WriteFile("settings.json", """{ "formatVersion": 1, "musicVolume": 70, "mainVolume": 90, "isFullScreen": true, "isSilentInBackground": true }""");
        Assert.Equal(new IntroSettings(90, 70, true, true), Read());
    }

    [Fact]
    public void ThePlayersOwnSettingsCountFirstAndEachForItself()
    {
        game.WriteFile("settings.json", """{ "formatVersion": 1, "musicVolume": 70, "mainVolume": 90, "isFullScreen": true, "isSilentInBackground": true }""");
        WriteOfPlayer("""{ "formatVersion": 1, "musicVolume": 0, "isFullScreen": false }""");
        Assert.Equal(new IntroSettings(90, 0, false, true), Read());
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ \"musicVolume\": ")]
    [InlineData("[1, 2]")]
    [InlineData("{ \"musicVolume\": \"loud\", \"isFullScreen\": 1, \"mainVolume\": 0.5 }")]
    public void ADamagedFileCountsAsNone(string text)
    {
        WriteOfPlayer(text);
        Assert.Equal(new IntroSettings(100, 100, false, false), Read());
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(500, 100)]
    public void AnImpossibleVolumeIsMovedIntoTheRange(int written, int expected)
    {
        WriteOfPlayer($$"""{ "mainVolume": {{written}} }""");
        Assert.Equal(expected, Read().MainVolume);
    }

    [Fact]
    public void AMenuSavesWhatTheIntroReads()
    {
        PlayerSettings saved = new()
        {
            MusicVolume = 40,
            MainVolume = 60,
            EffectsVolume = 10,
            IsFullScreen = true,
            IsSilentInBackground = true,
        };
        files.Write(PlayerSettings.FileName, saved, PlayerSettings.Format);
        IntroSettings read = Read();

        Assert.Equal(PlayerSettings.FileName, IntroSettings.FileName);
        Assert.Equal(new IntroSettings(60, 40, true, true), read);
        Assert.Equal((saved.MainLoudness, saved.MusicLoudness), (read.MainLoudness, read.MusicLoudness));
    }

    private void WriteOfPlayer(string text)
    {
        files.WriteBytes(IntroSettings.FileName, Encoding.UTF8.GetBytes(text));
    }

    private IntroSettings Read()
    {
        // The files of a game are listed once, when its data is opened.
        using GameData data = GameData.OpenFolder(game.Folder.FullPath);
        return IntroSettings.Read(files, data);
    }
}
