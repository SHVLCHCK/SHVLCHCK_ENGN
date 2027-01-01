// 270101_code
// 270101_documentation
using System.Text.Json.Nodes;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Core.Portable;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Menus.Tests;

/// <summary>A game file from before the pages for settings and for the manual, portable files and changed files says nothing about them. Such a game gets none of it from a newer engine.</summary>
public sealed class OlderGameFileTests
{
    private const string OlderGame = """
        {
          "formatVersion": 1,
          "id": "older-game",
          "title": "Older game",
          "publisher": "Shovelchick",
          "version": "0.1.0",
          "window": { "width": 1280, "height": 720 },
          "stepsPerSecond": 60
        }
        """;

    /// <summary>Folders that mean something beside a new game mean nothing beside an older one. Nothing is read or written in them.</summary>
    [Fact]
    public void AnOlderGameLooksForNoChangedFiles()
    {
        using TemporaryFolder program = new();
        using TemporaryFolder game = new();
        File.WriteAllText(game.PathTo(GameFile.FileName), OlderGame);

        foreach (string place in new[] { "mods", "data/game" })
        {
            Directory.CreateDirectory(program.PathTo(place));
            File.WriteAllText(program.PathTo(place, GameFile.FileName), "changed");
        }

        using GameData data = GameData.OpenFolder(game.FullPath);
        byte[] original = data.ReadBytes(GameFile.FileName);
        PlayerFiles player = PlayerFiles.ForExportedGame(
            data.ReadGameFile(), new ProgramPlace(program.FullPath, PortableObstacle.None), data);

        Assert.Equal(PortableStart.NotPortable, player.LookBesideGame());
        player.UseChangedGameFiles();

        Assert.Equal(original, data.ReadBytes(GameFile.FileName));
        Assert.Empty(data.ChangeProblems);
        Assert.Equal(2, Directory.GetFiles(program.FullPath, "*", SearchOption.AllDirectories).Length);
    }

    /// <summary>The player's file gets only the settings that the game's own file names, and none that came later.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("\"vibrationStrength\": 100,")]
    [InlineData("\"voicesVolume\": 80,")]
    public void AnOlderGameWritesOnlyTheSettingsThatItAlwaysHad(string extraSetting)
    {
        using TemporaryFolder game = new();
        using TemporaryFolder player = new();
        string path = game.PathTo(PlayerSettings.FileName);
        File.WriteAllText(
            path, $$"""{ "formatVersion": 1, "musicVolume": 60, "effectsVolume": 80, {{extraSetting}} "isFullScreen": false }""");

        using GameData data = GameData.OpenFolder(game.FullPath);
        PlayerSettings ofNewPlayer = data.Read(PlayerSettings.FileName, PlayerSettings.Format);
        SettingsKeeper keeper = new(new SafePlayerFiles(PlayerFiles.InFolder(player.FullPath)), ofNewPlayer);
        keeper.Current = keeper.Current with { IsFullScreen = !keeper.Current.IsFullScreen };
        keeper.Save();

        Assert.Equal(ReadNames(path), ReadNames(player.PathTo(PlayerSettings.FileName)));
    }

    private static IEnumerable<string> ReadNames(string path)
    {
        return JsonNode.Parse(File.ReadAllText(path))!.AsObject().Select(value => value.Key).Where(name => name != "$schema").Order();
    }
}
