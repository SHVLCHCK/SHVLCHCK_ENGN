// 261230_code
// 261229_documentation
using Shvlchck.Cli.Data;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Manuals;
using Shvlchck.Menus;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

/// <summary>The manual that a program shows inside itself is checked, and goes into its pack.</summary>
public sealed class ManualInProgramTests : IDisposable
{
    private const string GoodManual = "# Star\n\nJump.\n\n## Controls\n\n![A box](img/box.png)\n";

    private readonly TemporaryFolder folder = new();
    private readonly StringWriter output = new();
    private readonly StringWriter errors = new();
    private readonly PretendGame game;

    public ManualInProgramTests()
    {
        game = new PretendGame(folder, "games/Star/src");
        WriteGameFile(PretendGame.GoodGameFile.Replace("\"title\"", "\"showsManual\": true, \"title\""));
        WriteManual(GoodManual);
        string pictures = Path.Combine(ManualFolder, "img");
        Directory.CreateDirectory(pictures);
        File.WriteAllBytes(Path.Combine(pictures, "box.png"), new Image(30, 20).ToPng());
    }

    private string ManualFolder => folder.PathTo("games", "Star", "docs", "man");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void ThePackHoldsTheManualWithoutTheFolderBesideIt()
    {
        Assert.Equal(ExitCode.Success, new PackCommand(output, errors).Run(game.ProgramFolder));
        Directory.Delete(ManualFolder, recursive: true);

        using GameData data = GameData.OpenPack(game.PackPath);
        Assert.Equal(["game.json", "manual/index.json", "manual/page-1.md", "manual/picture-1.png"], data.FileNames);
        Assert.Equal(["Star", "Controls"], GameManual.Open(data).PageTitles);
    }

    /// <summary>The finished games have a manual too, and their packs must not grow.</summary>
    [Fact]
    public void AGameThatDoesNotShowItsManualIsPackedAsBefore()
    {
        WriteGameFile(PretendGame.GoodGameFile);
        WriteManual("<video>\n");

        Assert.Equal(ExitCode.Success, new PackCommand(output, errors).Run(game.ProgramFolder));

        using GameData data = GameData.OpenPack(game.PackPath);
        Assert.Equal(["game.json"], data.FileNames);
    }

    [Theory]
    [InlineData("# Star\n\n![A box](img/ball.png)\n", "README.md, line 3: ")]
    [InlineData("# Star\n\n[Keys](#keys)\n", "README.md, line 3: ")]
    [InlineData("# Star\n\n<video>\n", "README.md, line 3: ")]
    public void AMistakeInTheManualIsAProblemWithItsPlace(string manual, string expected)
    {
        WriteManual(manual);

        Assert.Equal(ExitCode.Failed, Check());
        Assert.Contains("Found 1 problem in 1 file:", errors.ToString());
        Assert.Contains(expected, errors.ToString());
    }

    [Fact]
    public void AMissingManualIsAProblem()
    {
        Directory.Delete(ManualFolder, recursive: true);

        Assert.Equal(ExitCode.Failed, Check());
        Assert.Contains("There is no manual", errors.ToString());
    }

    [Fact]
    public void ACharacterThatTheFontOfThePageLacksIsAProblem()
    {
        WritePage();
        Assert.Equal(ExitCode.Success, Check());

        WriteManual(GoodManual + "\nWait… ☃\n");

        Assert.Equal(ExitCode.Failed, Check());
        Assert.Contains("README.md, line 9: The font has no '☃' (U+2603).", errors.ToString());
    }

    [Fact]
    public void AKeysHeadingThatTheManualDoesNotHaveIsAProblem()
    {
        WritePage(page => page.Replace("\"heading\":", "\"keysHeading\": \"keys\", \"heading\":"));

        Assert.Equal(ExitCode.Failed, Check());
        Assert.Contains("the manual has no such heading", errors.ToString());
    }

    /// <summary>A copy of game.json that was kept beside it must not say what the game shows.</summary>
    [Fact]
    public void ACopyOfTheGameFileDoesNotTurnOffTheChecksOfTheManual()
    {
        Directory.Delete(ManualFolder, recursive: true);
        Assert.NotEmpty(DataFolderChecker.Check(Path.Combine(game.ProgramFolder, "data")).Problems);

        game.WriteData("old-game.json", PretendGame.GoodGameFile.Replace("../../../schemas", "../../../../schemas"));

        Assert.NotEmpty(DataFolderChecker.Check(Path.Combine(game.ProgramFolder, "data")).Problems);
    }

    [Fact]
    public void APageWithoutTheLineInTheGameFileIsAProblem()
    {
        WriteGameFile(PretendGame.GoodGameFile);
        WritePage();

        Assert.Equal(ExitCode.Failed, Check());
        Assert.Contains("Add \"showsManual\": true to game.json", errors.ToString());
    }

    [Fact]
    public void DataCannotHaveTheFolderOfThePackedManual()
    {
        game.WriteData("manual/notes.txt", "Hello");

        Assert.Equal(ExitCode.Failed, Check());
        Assert.Contains("so the data cannot have one with this name", errors.ToString());
    }

    /// <summary>The pretended game is one folder deeper than the one that the file is written for.</summary>
    private void WriteGameFile(string contents)
    {
        game.WriteData(GameFile.FileName, contents.Replace("../../../schemas", "../../../../schemas"));
    }

    private void WriteManual(string contents)
    {
        Directory.CreateDirectory(ManualFolder);
        File.WriteAllText(Path.Combine(ManualFolder, "README.md"), contents);
    }

    /// <summary>Copies the page of Starter with its font.</summary>
    private void WritePage(Func<string, string>? change = null)
    {
        string repository = SavedSchema.FindRepository();
        string data = Path.Combine(repository, "games/prototypes/Starter/src/data");

        foreach (string name in new[] { "font", "manual-page" })
        {
            File.Copy(Path.Combine(repository, "schemas", $"{name}.schema.json"), folder.PathTo("schemas", $"{name}.schema.json"));
        }

        string page = File.ReadAllText(Path.Combine(data, ManualScreen.FileName));
        game.WriteData(ManualScreen.FileName, MoveSchema(change?.Invoke(page) ?? page));
        string font = File.ReadAllText(Path.Combine(data, "fonts/plain.json"));
        game.WriteData("fonts/plain.json", MoveSchema(font));
        File.Copy(Path.Combine(data, "fonts/plain.png"), Path.Combine(game.ProgramFolder, "data/fonts/plain.png"));
    }

    /// <summary>The pretended game is one folder less deep than Starter.</summary>
    private static string MoveSchema(string file)
    {
        return file.Replace("../../../../../", "../../../../");
    }

    private int Check()
    {
        return new CheckCommand(output, errors).Run(game.ProgramFolder);
    }
}
