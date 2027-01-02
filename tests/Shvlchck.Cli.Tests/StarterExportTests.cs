// 270101_code
// 270101_documentation
using Shvlchck.Cli.Data;
using Shvlchck.Cli.Export;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

/// <summary>Packs the real Starter into a temporary folder, and exports a copy of it with a mistake.</summary>
/// <remarks>
/// Compiling takes minutes, so <c>.github/workflows/build.yml</c> does that after each push. It also starts the exported game
/// where the data folder is out of reach.
/// </remarks>
public sealed class StarterExportTests : IDisposable
{
    private readonly TemporaryFolder folder = new();

    public StarterExportTests()
    {
        File.WriteAllText(folder.PathTo("Shvlchck.slnx"), "");
        Copy("schemas");
        Copy("games/Starter/src/schemas");
        Copy("games/Starter/src/data");
        File.WriteAllText(folder.PathTo("games", "Starter", "src", "Starter.csproj"), "");
    }

    private static string RealDataFolder => Path.Combine(SavedSchema.FindRepository(), "games", "Starter", "src", "data");

    private string DataFolder => folder.PathTo("games", "Starter", "src", "data");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void ThePackHoldsExactlyTheDataOfTheGameAndItsManual()
    {
        using GameData pack = GameData.OpenPack(GamePacker.Pack(folder.FullPath, RealDataFolder));
        using GameData loose = GameData.OpenFolder(RealDataFolder);

        Assert.NotEmpty(pack.FileNames.Except(loose.FileNames));
        Assert.All(pack.FileNames.Except(loose.FileNames), name => Assert.StartsWith("manual/", name));
        Assert.All(loose.FileNames, name => Assert.Equal(loose.ReadBytes(name), pack.ReadBytes(name)));
    }

    [Fact]
    public void PlayersSeeTheDetailsOfTheGame()
    {
        GameDetails game = GameDetails.Read(GamePacker.Pack(folder.FullPath, RealDataFolder));

        Assert.Equal(("Starter", "Starter", "Shovelchick"), (game.Title, game.FileName, game.Publisher));
        Assert.Null(game.Icon);
    }

    /// <summary>Starter has no icon, so this needs a larger game.</summary>
    [Fact]
    public void PlayersSeeTheIconOfAGameThatHasOne()
    {
        string data = Path.Combine(SavedSchema.FindRepository(), "games", "prototypes", "ActionRoguelite", "src", "data");

        GameDetails game = GameDetails.Read(GamePacker.Pack(folder.FullPath, data));

        Assert.NotNull(game.Icon);
    }

    [Fact]
    public async Task AProblemThatCheckFindsStopsTheExport()
    {
        string rulesPath = Path.Combine(DataFolder, "rules.json");
        File.WriteAllText(rulesPath, File.ReadAllText(rulesPath).Replace("\"playerSpeed\"", "\"playrSpeed\""));
        FakePrograms programs = new((_, _) => throw new InvalidOperationException("Nothing may be compiled."));
        StringWriter errors = new();
        ExportCommand export = new(sdl3Builder: null!, decoderInstaller: null!, programs, () => ExportPlatform.Windows, TextWriter.Null, errors);

        int exitCode = await export.RunAsync(folder.PathTo("games", "Starter"));

        Assert.Equal(ExitCode.Failed, exitCode);
        Assert.Contains("Did you mean \"playerSpeed\"?", errors.ToString());
        Assert.Empty(programs.Commands);
        Assert.False(Directory.Exists(folder.PathTo("artifacts", "export")));
    }

    private void Copy(string path)
    {
        string source = Path.Combine(SavedSchema.FindRepository(), path);

        foreach (string sourceFile in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            string target = Path.Combine(folder.FullPath, path, Path.GetRelativePath(source, sourceFile));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(sourceFile, target);
        }
    }
}
