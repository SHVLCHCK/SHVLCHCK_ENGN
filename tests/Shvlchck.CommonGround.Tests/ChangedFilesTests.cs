// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.CommonGround.Shared;

namespace Shvlchck.CommonGround.Tests;

/// <summary>Players can change every file of the game, and a mistake must never stop it.</summary>
public sealed class ChangedFilesTests : IDisposable
{
    private readonly ModsFolder mods = new();

    public void Dispose()
    {
        mods.Dispose();
    }

    /// <summary>
    /// Every file is nonsense, and the player can go everywhere. When this ends with an error about a file, put the code that reads the file
    /// into <see cref="GameData.ReadChecked"/>.
    /// </summary>
    [Fact]
    public void NoBrokenFileStopsTheGame()
    {
        string[] names = ModsFolder.FindNames();
        Array.ForEach(names, name => mods.Write(name, "This is broken."));
        using GameData data = mods.OpenData();

        foreach (string corner in CornerList.All.Select(entry => entry.Name))
        {
            using HeadlessGame<CommonGroundGame> game = ModsFolder.Start(corner, data);
            game.Play("wait 10 steps");
            Assert.Equal(corner, game.Game.Flow.Corner!.Name);
        }

        Assert.NotEmpty(data.ChangeProblems);

        // Only in Common Ground.
        string[] told = [.. names.Where(name => data.ChangeProblems.Any(problem => problem.Contains($"/{name}", StringComparison.Ordinal)))];
        Assert.Equal(["icon.png"], names.Except(told));
        Assert.Equal(told.Length, data.ChangeProblems.Count);
    }
}
