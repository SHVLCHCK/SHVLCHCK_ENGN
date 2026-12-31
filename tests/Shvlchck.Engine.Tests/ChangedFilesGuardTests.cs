// 261230_code
// 261230_documentation
using System.Text;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;

namespace Shvlchck.Engine.Tests;

/// <summary>A game with files that a player changed goes on whatever is wrong with them, and says so.</summary>
public sealed class ChangedFilesGuardTests : IDisposable
{
    private readonly TestGameData game = new();
    private readonly TemporaryFolder mods = new();
    private readonly List<string> notices = [];

    public ChangedFilesGuardTests()
    {
        game.WriteFile("moves.txt", "original");
        game.WriteFile("weapons.txt", "original");
    }

    public void Dispose()
    {
        mods.Dispose();
        game.Dispose();
    }

    [Fact]
    public void WithoutAProblemNothingIsSaid()
    {
        using GameData data = OpenWithMod("moves.txt", "mod");
        ChangedFilesGuard guard = CreateGuard(data);

        guard.Run(() =>
        {
            data.ReadBytes("moves.txt");
            guard.TellProblems();
        });

        Assert.Empty(notices);
    }

    /// <summary>The changed file is right by itself, and makes the game's own one wrong.</summary>
    [Fact]
    public void TheGameBeginsAgainWithoutTheFileThatEndedIt()
    {
        using GameData data = OpenWithMod("moves.txt", "mod");
        List<string> starts = [];

        CreateGuard(data).Run(() =>
        {
            string moves = Encoding.UTF8.GetString(data.ReadBytes("moves.txt"));
            starts.Add(moves);
            data.ReadBytes("weapons.txt");

            if (moves != "original")
            {
                throw new ShvlchckException("SHV9999", "weapons.txt, line 3: There is no move 'swing'.");
            }
        });

        Assert.Equal(["mod", "original"], starts);
        string notice = Assert.Single(notices);
        Assert.StartsWith("Something is wrong with changed files of Test. It uses its own files instead of these:", notice);
        Assert.Contains("/moves.txt: weapons.txt, line 3: There is no move 'swing'.", notice);
        Assert.Contains("Then start Test again.", notice);
        Assert.DoesNotContain("SHV9999", notice);
    }

    [Fact]
    public void AMistakeOfTheGameItselfIsNotHidden()
    {
        using GameData data = OpenWithMod("moves.txt", "mod");
        int starts = 0;

        Assert.Throws<InvalidOperationException>(() => CreateGuard(data).Run(() =>
        {
            starts++;
            data.ReadBytes("moves.txt");
            throw new InvalidOperationException("Always wrong.");
        }));

        // Once with the changed file, and once without it.
        Assert.Equal(2, starts);
    }

    [Fact]
    public void AComputerWithoutAGraphicsCardIsNotTheFaultOfTheFiles()
    {
        using GameData data = OpenWithMod("moves.txt", "mod");
        int starts = 0;

        Assert.Throws<ShvlchckException>(() => CreateGuard(data).Run(() =>
        {
            starts++;
            data.ReadBytes("moves.txt");
            throw new ShvlchckException("SHV2001", "There is none.");
        }));

        Assert.Equal(1, starts);
        Assert.Empty(notices);
    }

    [Fact]
    public void EachProblemIsToldOnce()
    {
        using GameData data = OpenWithMod("input.json", "{");
        ChangedFilesGuard guard = CreateGuard(data);

        guard.TellProblems();
        Assert.Empty(notices);

        Assert.NotNull(data.ReadInputFile());
        guard.TellProblems();
        guard.TellProblems();
        Assert.Contains("/input.json", Assert.Single(notices));
    }

    /// <summary>A message with hundreds of lines would not fit on the screen.</summary>
    [Fact]
    public void ManyProblemsFitIntoOneMessage()
    {
        foreach (int number in Enumerable.Range(1, 9))
        {
            game.WriteFile($"file-{number}.txt", "original");
            File.WriteAllText(mods.PathTo($"FILE-{number}.txt"), "mod");
        }

        using GameData data = OpenWithMod("moves.txt", "mod");
        CreateGuard(data).TellProblems();

        string notice = Assert.Single(notices);
        Assert.Contains("'file-5.txt'", notice);
        Assert.DoesNotContain("'file-6.txt'", notice);
        Assert.Contains("There are 4 more like this.", notice);
    }

    private GameData OpenWithMod(string name, string contents)
    {
        File.WriteAllText(mods.PathTo(name), contents);
        GameData data = GameData.OpenFolder(game.Folder.FullPath);
        data.UseChangedFiles(mods.FullPath);
        return data;
    }

    private ChangedFilesGuard CreateGuard(GameData data)
    {
        return new ChangedFilesGuard(data, "Test", (title, message) =>
        {
            Assert.Equal("Test", title);
            notices.Add(message);
            return true;
        });
    }
}
