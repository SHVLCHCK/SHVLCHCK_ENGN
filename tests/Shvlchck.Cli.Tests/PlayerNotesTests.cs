// 261230_code
// 261230_documentation
using Shvlchck.Cli.Data;
using Shvlchck.Cli.Export;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

/// <summary>The text beside an exported game, which has to be right for each system.</summary>
public sealed class PlayerNotesTests : IDisposable
{
    /// <summary>Windows Notepad does not break long lines by itself.</summary>
    private const int LongestLine = 130;

    private static readonly GameDetails Game = new("star", "Star: Again", "Star Again", "Shovelchick", "2.5.1", Icon: null);

    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void APlayerOnWindowsLearnsHowToStartAndWhereTheFilesAre()
    {
        string text = PlayerNotes.Create(Game, ExportPlatform.Windows, hasManual: true);

        Assert.StartsWith("Star: Again\r\nVersion 2.5.1, by Shovelchick\r\n", text);
        Assert.Contains("Start Star Again.exe.", text);
        Assert.Contains(@"    %APPDATA%\Shovelchick\star", text);
        Assert.Contains("Open docs/manual.html.", text);
        Assert.DoesNotContain("TAKE IT WITH YOU", text);
        Assert.DoesNotContain("macOS", text);
        AssertThatLinesAreShort(text);
    }

    [Fact]
    public void APlayerOnAMacLearnsTheSame()
    {
        string text = PlayerNotes.Create(Game with { CanBePortable = true }, ExportPlatform.MacOS, hasManual: false);

        Assert.DoesNotContain("\r", text);
        Assert.Contains("move Star Again.app to a folder of your own with Finder", text);
        Assert.Contains("macOS 14 or newer", text);
        Assert.Contains("    ~/Library/Application Support/Shovelchick/star\n", text);
        Assert.Contains("in the folder data beside Star Again.app", text);
        Assert.DoesNotContain("manual", text);
        Assert.DoesNotContain("Windows", text);
        AssertThatLinesAreShort(text);
    }

    [Fact]
    public void APortableGameNamesTheLineOfItsSettings()
    {
        GameDetails portable = Game with { CanBePortable = true };

        Assert.Contains(
            "- Choose \"Take along\" on the page with the settings",
            PlayerNotes.Create(portable with { PortableLine = "Take along" }, ExportPlatform.Windows, hasManual: false));
        Assert.Contains(
            "- Make an empty folder with the name data beside Star Again.exe",
            PlayerNotes.Create(portable, ExportPlatform.Windows, hasManual: false));
    }

    /// <summary>Only a game that can be portable looks for changed files, so the others must not promise it.</summary>
    [Fact]
    public void APlayerLearnsHowToChangeAGameThatAllowsIt()
    {
        GameDetails portable = Game with { CanBePortable = true, PortableLine = "Take along" };

        string text = PlayerNotes.Create(portable, ExportPlatform.Windows, hasManual: false);
        Assert.Contains("CHANGE THE GAME", text);
        Assert.Contains("All its files are then in data/game beside Star Again.exe.", text);
        Assert.Contains("with the name mods beside Star Again.exe", text);
        Assert.Contains("is packed into a zip beside Star Again.exe.", text.ReplaceLineEndings(" ").Replace("   ", " ").Replace("  ", " "));
        AssertThatLinesAreShort(text);

        Assert.DoesNotContain("CHANGE THE GAME", PlayerNotes.Create(Game, ExportPlatform.Windows, hasManual: false));
        Assert.DoesNotContain("choose the same line again", PlayerNotes.Create(portable with { PortableLine = null }, ExportPlatform.Windows, hasManual: false));
    }

    [Fact]
    public void WhatTheTextNeedsComesFromTheGame()
    {
        PretendGame game = new(folder);
        Assert.Equal((true, false, null), Read(game));

        string gameFile = File.ReadAllText(Path.Combine(game.ProgramFolder, "data", "game.json"));
        game.WriteData("game.json", gameFile
            .Replace("\"title\"", "\"canBePortable\": true, \"bringsManual\": false, \"title\""));
        Assert.Equal((false, true, null), Read(game));
    }

    [Fact]
    public void ANewGameNamesTheLineOnItsOwnPage()
    {
        string data = Path.Combine(SavedSchema.FindRepository(), "games", "prototypes", "Starter", "src", "data");

        GameDetails details = GameDetails.Read(GamePacker.Pack(folder.FullPath, data));

        Assert.Equal((true, true, "Make portable"), (details.BringsManual, details.CanBePortable, details.PortableLine));
    }

    private (bool BringsManual, bool CanBePortable, string? PortableLine) Read(PretendGame game)
    {
        GameDetails details = GameDetails.Read(GamePacker.Pack(folder.FullPath, Path.Combine(game.ProgramFolder, "data")));
        return (details.BringsManual, details.CanBePortable, details.PortableLine);
    }

    private static void AssertThatLinesAreShort(string text)
    {
        Assert.All(text.Split('\n'), line => Assert.InRange(line.Length, 0, LongestLine));
    }
}
