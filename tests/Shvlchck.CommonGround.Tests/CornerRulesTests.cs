// 261230_code
// 261230_documentation
using Shvlchck.Engine;
using Shvlchck.Games.CommonGround.Shared;

namespace Shvlchck.CommonGround.Tests;

/// <summary>
/// The rules that keep the game easy to extend and its corners easy to copy. Every new corner has to follow them, and a corner in
/// <see cref="CornerList"/> is tested without a change here.
/// </summary>
public sealed class CornerRulesTests
{
    /// <summary>A corner with more code than this has something in it that belongs in the engine.</summary>
    private const int MostLinesOfCode = 700;

    internal static readonly string SourceFolder = FindSourceFolder();

    public static TheoryData<string> Corners => [.. CornerList.All.Select(corner => corner.Name)];

    [Theory]
    [MemberData(nameof(Corners))]
    public void ACornerCanBeStartedAlone(string name)
    {
        using HeadlessGame<CommonGroundGame> game = HeadlessGame.Start(start => new CommonGroundGame(start, CornerList.Find(name)));
        game.Play("wait 30 steps");

        Assert.Equal((GameScreen.Playing, name), (game.Game.Flow.Screen, game.Game.Flow.Corner!.Name));
        Assert.Contains($"\"{name}\": {{", game.GetState().ToJson(), StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Corners))]
    public void TheTitleScreenLeadsToEveryCorner(string name)
    {
        using HeadlessGame<CommonGroundGame> game = HeadlessGame.Start(start => new CommonGroundGame(start));
        MenuAction action = CornerList.Find(name)!.Action;

        for (int line = 0; line < 30 && game.Game.Flow.Menu!.Screen.Items[game.Game.Flow.Menu.SelectedIndex].Action != action; line++)
        {
            game.Play("press menu-down");
        }

        game.Play("press menu-select\nwait 1 step");
        Assert.Equal(name, game.Game.Flow.Corner?.Name);
    }

    [Theory]
    [MemberData(nameof(Corners))]
    public void ACornerHasItsOwnFolderWithAReadmeAndIsSmall(string name)
    {
        string folder = FindFolder(name);
        int lines = Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories).Sum(file => File.ReadLines(file).Count());

        Assert.True(File.Exists(Path.Combine(folder, "README.md")), $"The corner '{name}' has no README.md.");
        Assert.True(Directory.Exists(Path.Combine(SourceFolder, "data", name)), $"The corner '{name}' has no folder for its data.");
        Assert.InRange(lines, 1, MostLinesOfCode);
    }

    [Fact]
    public void NoCornerUsesAnotherOneAndTheSharedPartOnlyListsThem()
    {
        string[] folders = [.. CornerList.All.Select(corner => FindFolder(corner.Name)), Path.Combine(SourceFolder, "Shared")];

        IEnumerable<string> mistakes =
            from folder in folders
            from other in folders.SkipLast(1)
            where folder != other
            from file in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories)
            where Path.GetFileName(file) != "CornerList.cs"
                && File.ReadAllText(file).Contains($"CommonGround.{Path.GetFileName(other)}", StringComparison.Ordinal)
            select $"{file} uses {Path.GetFileName(other)}.";

        Assert.Empty(mistakes);
    }

    private static string FindFolder(string corner)
    {
        return Directory.GetDirectories(SourceFolder).Single(folder => string.Equals(
            Path.GetFileName(folder), corner.Replace("-", string.Empty, StringComparison.Ordinal), StringComparison.OrdinalIgnoreCase));
    }

    private static string FindSourceFolder()
    {
        string? folder = AppContext.BaseDirectory;

        while (folder is not null && !File.Exists(Path.Combine(folder, "Shvlchck.slnx")))
        {
            folder = Path.GetDirectoryName(folder);
        }

        return Path.Combine(folder ?? throw new InvalidOperationException("The repository was not found."), "games", "CommonGround", "src");
    }
}
