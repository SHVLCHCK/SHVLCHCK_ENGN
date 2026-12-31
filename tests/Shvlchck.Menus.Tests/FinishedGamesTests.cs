// 261230_code
// 261230_documentation
using System.Text.Json.Nodes;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Core.Portable;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Menus.Tests;

/// <summary>Only new games got the pages for settings and for the manual, portable files and changed files. The games that were finished before stay as they are.</summary>
public sealed class FinishedGamesTests
{
    private static readonly string Repository = SavedSchema.FindRepository();

    /// <summary>Starter, which new games are copies of, and the games that began as a copy of it after it got the new pages.</summary>
    private static readonly string[] NewGames = ["Starter", "ActionRoguelite"];

    /// <summary>All folders with the data of a game that was finished before the new pages.</summary>
    public static TheoryData<string> DataFolders => [
        .. Directory.EnumerateFiles(Path.Combine(Repository, "games", "prototypes"), GameFile.FileName, SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(Repository, Path.GetDirectoryName(file)!).Replace('\\', '/'))
            .Where(folder => folder.EndsWith("/src/data", StringComparison.Ordinal) && !NewGames.Any(game => folder.Contains($"/{game}/"))),
    ];

    [Theory]
    [MemberData(nameof(DataFolders))]
    public void AFinishedGameKeepsItsFilesInThePlayersFolderAndHasNoNewPage(string folder)
    {
        JsonNode game = JsonNode.Parse(File.ReadAllText(Path.Combine(Repository, folder, GameFile.FileName)))!;

        Assert.Null(game["canBePortable"]);
        Assert.Null(game["showsManual"]);
        Assert.False(File.Exists(Path.Combine(Repository, folder, ManualScreen.FileName)));
        Assert.False(File.Exists(Path.Combine(Repository, folder, SettingsScreen.FileName)));
    }

    /// <summary>Folders that mean something beside a new game mean nothing beside a finished one. Nothing is read or written in them.</summary>
    [Theory]
    [MemberData(nameof(DataFolders))]
    public void AFinishedGameLooksForNoChangedFiles(string folder)
    {
        using TemporaryFolder program = new();

        foreach (string place in new[] { "mods", "data/game" })
        {
            Directory.CreateDirectory(program.PathTo(place));
            File.WriteAllText(program.PathTo(place, GameFile.FileName), "changed");
        }

        using GameData data = GameData.OpenFolder(Path.Combine(Repository, folder));
        byte[] original = data.ReadBytes(GameFile.FileName);
        PlayerFiles player = PlayerFiles.ForExportedGame(
            data.ReadGameFile(), new ProgramPlace(program.FullPath, PortableObstacle.None), data);

        Assert.Equal(PortableStart.NotPortable, player.LookBesideGame());
        player.UseChangedGameFiles();

        Assert.Equal(original, data.ReadBytes(GameFile.FileName));
        Assert.Empty(data.ChangeProblems);
        Assert.Equal(2, Directory.GetFiles(program.FullPath, "*", SearchOption.AllDirectories).Length);
    }

    /// <summary>What the player's file gets when something changes is what it always got.</summary>
    [Theory]
    [MemberData(nameof(DataFolders))]
    public void AFinishedGameWritesOnlyTheSettingsThatItAlwaysHad(string folder)
    {
        string path = Path.Combine(Repository, folder, PlayerSettings.FileName);

        if (!File.Exists(path))
        {
            return;
        }

        using TemporaryFolder player = new();
        using GameData data = GameData.OpenFolder(Path.Combine(Repository, folder));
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
