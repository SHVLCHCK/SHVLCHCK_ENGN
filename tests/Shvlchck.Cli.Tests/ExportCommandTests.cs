// 270101_code
// 261230_documentation
using System.IO.Compression;
using System.Net;
using System.Text.Json;
using Shvlchck.Cli.Export;
using Shvlchck.Cli.External;
using Shvlchck.Cli.Setup;
using Shvlchck.Cli.Videos;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

public sealed class ExportCommandTests : IDisposable
{
    private readonly TemporaryFolder folder = new();
    private readonly FakeDownloads downloads = new(HttpStatusCode.OK, []);
    private readonly StringWriter output = new();
    private readonly StringWriter errors = new();
    private readonly PretendGame game;

    /// <summary>What the fake compiler leaves in its output folder.</summary>
    private string[] compiledFiles = ["Star.exe", "Star.pdb", "Shvlchck.Core.xml"];
    private string publishAot = "true";

    private string DotNetFolder => folder.PathTo("dotnet-package");

    public ExportCommandTests()
    {
        game = new PretendGame(folder);
        File.WriteAllText(folder.PathTo("LICENSE"), "The engine's license");
        Directory.CreateDirectory(DotNetFolder);
        File.WriteAllText(Path.Combine(DotNetFolder, "LICENSE.TXT"), "The license of .NET");
        File.WriteAllText(Path.Combine(DotNetFolder, "THIRD-PARTY-NOTICES.TXT"), "The notices of .NET");
        MarkSdl3AsBuilt(ExportPlatform.Windows);
        MarkSdl3AsBuilt(ExportPlatform.MacOS);
    }

    public void Dispose()
    {
        folder.Dispose();
        downloads.Dispose();
    }

    [Fact]
    public async Task AWindowsExportIsOneProgramWithATextForPlayers()
    {
        int exitCode = await ExportAsync(ExportPlatform.Windows);

        Assert.Equal("", errors.ToString());
        Assert.Equal(ExitCode.Success, exitCode);
        string exportFolder = folder.PathTo("artifacts", "export", "win-x64", "Star");
        Assert.Equal(
            [Path.Combine(exportFolder, "README.txt"), Path.Combine(exportFolder, "Star.exe")],
            Directory.GetFileSystemEntries(exportFolder).Order(StringComparer.Ordinal));
        Assert.Contains($"Exported {exportFolder} ", output.ToString());
    }

    [Fact]
    public async Task BlocksAndPlainSoundsGiveAWarningAndNoError()
    {
        string sound = Path.Combine(SavedSchema.FindRepository(), "games/Blank/src/data/sounds/placeholder_menu-move.wav");
        File.Copy(sound, Path.Combine(game.ProgramFolder, "data", "placeholder_sword.wav"));

        Assert.Equal(ExitCode.Success, await ExportAsync(ExportPlatform.Windows));

        Assert.Contains("Exported ", output.ToString());
        Assert.Contains("Warning: the game still has 1 file that stands in for a real one", output.ToString());
    }

    [Fact]
    public async Task AFinishedGameGivesNoWarning()
    {
        Assert.Equal(ExitCode.Success, await ExportAsync(ExportPlatform.Windows));

        Assert.DoesNotContain("Warning", output.ToString());
    }

    [Fact]
    public async Task AMacExportIsOneBundle()
    {
        compiledFiles = ["Star", Path.Combine("Star.dSYM", "Contents", "Info.plist")];

        int exitCode = await ExportAsync(ExportPlatform.MacOS);

        Assert.Equal("", errors.ToString());
        Assert.Equal(ExitCode.Success, exitCode);
        string exportFolder = folder.PathTo("artifacts", "export", "osx-arm64", "Star");
        Assert.Equal(
            [Path.Combine(exportFolder, "README.txt"), Path.Combine(exportFolder, "Star.app")],
            Directory.GetFileSystemEntries(exportFolder).Order(StringComparer.Ordinal));
        Assert.True(File.Exists(Path.Combine(exportFolder, "Star.app", "Contents", "MacOS", "Star")));
    }

    [Fact]
    public async Task AWindowsGameIsMovedIntoAZipNextToItsSource()
    {
        string gameFolder = AddGame();

        Assert.Equal(ExitCode.Success, await ExportAsync(ExportPlatform.Windows, gameFolder));

        string zipPath = Path.Combine(gameFolder, "release", "Star.zip");
        Assert.Contains($"Exported {zipPath}", output.ToString());
        Assert.False(Directory.Exists(folder.PathTo("artifacts", "export", "win-x64", "Star")));
        Assert.Equal(["README.txt", "Star.exe"], ListZip(zipPath));
        Assert.Equal("compiled", ReadFromZip(zipPath, "Star.exe"));
    }

    [Fact]
    public async Task TheZipGoesWhereItIsWanted()
    {
        string gameFolder = AddGame();
        string wanted = folder.PathTo("artifacts", "for-players");
        ExportCommand command = CreateCommand(CreatePrograms(), () => ExportPlatform.Windows);

        Assert.Equal(ExitCode.Success, await command.RunAsync(gameFolder, wanted));

        Assert.Equal(["README.txt", "Star.exe"], ListZip(Path.Combine(wanted, "Star.zip")));
        Assert.False(Directory.Exists(Path.Combine(gameFolder, "release")));
    }

    [Fact]
    public async Task TheManualComesAlongAsOneWebPage()
    {
        string gameFolder = AddGame();
        AddManual(gameFolder, "# Star\n\nJump with [the keys](Keys.md).");
        File.WriteAllText(Path.Combine(gameFolder, "docs", "man", "Keys.md"), "# Keys");

        Assert.Equal(ExitCode.Success, await ExportAsync(ExportPlatform.Windows, gameFolder));

        string zipPath = Path.Combine(gameFolder, "release", "Star.zip");
        Assert.Equal(["README.txt", "Star.exe", "docs/manual.html"], ListZip(zipPath));
        Assert.Contains("Jump with <a href=\"#Keys\">the keys</a>", ReadFromZip(zipPath, "docs/manual.html"));
        Assert.Contains("Open docs/manual.html", ReadFromZip(zipPath, "README.txt"));
        Assert.False(Directory.Exists(Path.Combine(gameFolder, "docs", "html")));
    }

    [Fact]
    public async Task ALineInTheGameFileLeavesTheManualOut()
    {
        PretendGame other = new(folder, "games/Star/src");
        other.WriteData("game.json", File.ReadAllText(Path.Combine(other.ProgramFolder, "data", "game.json"))
            .Replace("\"title\"", "\"bringsManual\": false, \"title\""));
        AddManual(folder.PathTo("games", "Star"), "# Star");

        Assert.Equal(ExitCode.Success, await ExportAsync(ExportPlatform.Windows, folder.PathTo("games", "Star")));

        string zipPath = folder.PathTo("games", "Star", "release", "Star.zip");
        Assert.Equal(["README.txt", "Star.exe"], ListZip(zipPath));
        Assert.DoesNotContain("manual", ReadFromZip(zipPath, "README.txt"));
        Assert.DoesNotContain("manual", output.ToString());
    }

    [Fact]
    public async Task AGameWithoutAManualIsExportedWithANote()
    {
        Assert.Equal(ExitCode.Success, await ExportAsync(ExportPlatform.Windows));
        Assert.Contains("The download has no manual, because there is no ", output.ToString());
    }

    [Fact]
    public async Task AMistakeInTheManualStopsTheExportBeforeAnythingIsCompiled()
    {
        string gameFolder = AddGame();
        AddManual(gameFolder, "# Star\n\n[Keys](Keys.md)");
        FakePrograms programs = CreatePrograms();

        Assert.Equal(ExitCode.Failed, await ExportAsync(ExportPlatform.Windows, gameFolder, programs));

        Assert.Contains("docs/man/README.md, line 3: The link leads to 'Keys.md'", errors.ToString());
        Assert.Empty(programs.Commands);
    }

    [Fact]
    public async Task AMacGameIsPackedByTheSystemUnderItsOwnName()
    {
        string gameFolder = AddGame();
        string windowsZipPath = Path.Combine(gameFolder, "release", "Star.zip");
        await ExportAsync(ExportPlatform.Windows, gameFolder);
        byte[] windowsZip = File.ReadAllBytes(windowsZipPath);
        compiledFiles = ["Star"];
        FakePrograms programs = CreatePrograms();

        Assert.Equal(ExitCode.Success, await ExportAsync(ExportPlatform.MacOS, gameFolder, programs));

        string exportFolder = folder.PathTo("artifacts", "export", "osx-arm64", "Star");
        Assert.Contains(
            $"ditto -c -k {exportFolder} {Path.Combine(Path.GetDirectoryName(exportFolder)!, "Star-macOS.zip")}", programs.Commands);
        Assert.True(File.Exists(Path.Combine(gameFolder, "release", "Star-macOS.zip")));
        Assert.Equal(windowsZip, File.ReadAllBytes(windowsZipPath));
    }

    [Fact]
    public async Task ANewExportReplacesTheZipAndAFailedOneDoesNot()
    {
        string gameFolder = AddGame();
        string zipPath = Path.Combine(gameFolder, "release", "Star.zip");
        Directory.CreateDirectory(Path.GetDirectoryName(zipPath)!);
        File.WriteAllText(zipPath, "old");

        compiledFiles = ["Star.exe", "SDL3.dll"];
        Assert.Equal(ExitCode.Failed, await ExportAsync(ExportPlatform.Windows, gameFolder));
        Assert.Equal("old", File.ReadAllText(zipPath));

        compiledFiles = ["Star.exe"];
        Assert.Equal(ExitCode.Success, await ExportAsync(ExportPlatform.Windows, gameFolder));
        Assert.NotEqual("old", File.ReadAllText(zipPath));
        Assert.Equal([zipPath], Directory.GetFileSystemEntries(Path.GetDirectoryName(zipPath)!));
    }

    [Fact]
    public async Task FilesFromAnEarlierExportAreRemoved()
    {
        string oldFile = folder.PathTo("artifacts", "export", "win-x64", "Star", "old.dll");
        Directory.CreateDirectory(Path.GetDirectoryName(oldFile)!);
        File.WriteAllText(oldFile, "");

        await ExportAsync(ExportPlatform.Windows);

        Assert.False(File.Exists(oldFile));
    }

    [Fact]
    public async Task AProgramThatNeedsAnotherFileIsNotExported()
    {
        compiledFiles = ["Star.exe", "SDL3.dll"];

        int exitCode = await ExportAsync(ExportPlatform.Windows);

        Assert.Equal(ExitCode.Failed, exitCode);
        Assert.Contains("SDL3.dll", errors.ToString());
        Assert.False(Directory.Exists(folder.PathTo("artifacts", "export")));
    }

    [Fact]
    public async Task TheDataIsPackedAndGivenToTheCompiler()
    {
        FakePrograms programs = CreatePrograms();

        await ExportAsync(ExportPlatform.Windows, programs: programs);

        Assert.True(File.Exists(game.PackPath));
        Assert.Contains(programs.Commands, command => command.Contains(BuildProperty.Set("ShvlchckDataPack", game.PackPath)));
    }

    [Theory]
    [InlineData("win-x64", "dxil")]
    [InlineData("osx-arm64", "msl")]
    public async Task TheCompilerIsToldWhichShadersTheSystemReads(string runtimeIdentifier, string shaderFormat)
    {
        ExportPlatform platform = runtimeIdentifier == "win-x64" ? ExportPlatform.Windows : ExportPlatform.MacOS;
        compiledFiles = platform == ExportPlatform.Windows ? ["Star.exe"] : ["Star"];
        FakePrograms programs = CreatePrograms();

        await ExportAsync(platform, programs: programs);

        Assert.Contains(programs.Commands, command => command.Contains($"-p:ShvlchckShaderFormat={shaderFormat}"));
    }

    [Fact]
    public async Task TheDetailsComeFromTheGameFile()
    {
        game.WriteData("game.json", PretendGame.GoodGameFile
            .Replace("\"title\": \"Star\"", "\"title\": \"Star: Again, 100%\"")
            .Replace("0.1.0", "2.5.1"));
        FakePrograms programs = CreatePrograms();

        await ExportAsync(ExportPlatform.Windows, programs: programs);

        Assert.Equal("", errors.ToString());
        Assert.True(File.Exists(folder.PathTo("artifacts", "export", "win-x64", "Star", "Star Again, 100%.exe")));
        string publish = Assert.Single(programs.Commands, command => command.Contains(" publish "));
        Assert.Contains("-p:ShvlchckGameTitle=Star%3A Again%2C 100%25 ", publish);
        Assert.Contains("-p:ShvlchckGamePublisher=Shovelchick ", publish);
        Assert.Contains("-p:ShvlchckGameVersion=2.5.1 ", publish);
    }

    [Fact]
    public async Task TheIconIsMadeForTheSystem()
    {
        game.WriteData("game.json", PretendGame.GoodGameFile.Replace("\"title\"", "\"icon\": \"icon.png\", \"title\""));
        File.WriteAllBytes(
            Path.Combine(game.ProgramFolder, "data", "icon.png"), new Image(GameIcon.PictureSize, GameIcon.PictureSize).ToPng());
        FakePrograms programs = CreatePrograms();
        string iconPath = Path.ChangeExtension(game.PackPath, ".ico");

        await ExportAsync(ExportPlatform.Windows, programs: programs);
        compiledFiles = ["Star"];
        await ExportAsync(ExportPlatform.MacOS, programs: programs);

        Assert.Equal("", errors.ToString());
        Assert.True(File.Exists(iconPath));
        Assert.Contains(programs.Commands, command => command.Contains(BuildProperty.Set("ShvlchckGameIcon", iconPath)));
        Assert.True(File.Exists(folder.PathTo(
            "artifacts", "export", "osx-arm64", "Star", "Star.app", "Contents", "Resources", "Icon.icns")));
        Assert.DoesNotContain("no icon", output.ToString());
    }

    [Fact]
    public async Task AGameWithoutAnIconIsExportedWithANote()
    {
        Assert.Equal(ExitCode.Success, await ExportAsync(ExportPlatform.Windows));
        Assert.Contains("no icon of its own", output.ToString());
    }

    [Fact]
    public async Task AllLicensesAreGivenToTheCompiler()
    {
        game.WriteData("fonts/roboto-license.txt", "The license of the font");
        FakePrograms programs = CreatePrograms();
        string licensesPath = Path.ChangeExtension(game.PackPath, ".licenses.txt");

        await ExportAsync(ExportPlatform.Windows, programs: programs);

        Assert.Contains(programs.Commands, command => command.Contains(BuildProperty.Set("ShvlchckLicenses", licensesPath)));
        string licenses = File.ReadAllText(licensesPath);
        Assert.StartsWith("Star contains the software below.", licenses);
        Assert.Contains("The engine's license", licenses);
        Assert.Contains("The license of SDL", licenses);
        Assert.Contains("The license of .NET", licenses);
        Assert.Contains("The notices of .NET", licenses);
        Assert.Contains("\nRoboto\n", licenses);
        Assert.Contains("The license of the font", licenses);
    }

    [Theory]
    [InlineData("full", "SHVLCHCK_ENGN-Intro-Full.mp4")]
    [InlineData("short", "SHVLCHCK_ENGN-Intro-Short.mp4")]
    public async Task TheIntroComesWithItsDecodersAndTheirLicenses(string intro, string fileName)
    {
        string decoderFolder = AddIntro(intro, fileName);
        FakePrograms programs = CreatePrograms();

        await ExportAsync(ExportPlatform.Windows, programs: programs);

        Assert.Equal("", errors.ToString());
        string publish = Assert.Single(programs.Commands, command => command.Contains(" publish "));
        Assert.Contains(
            BuildProperty.Set("ShvlchckIntroVideo", folder.PathTo("media", "EngineIntroVideo", fileName)) + " ", publish);
        Assert.Contains(BuildProperty.Set("ShvlchckVideoDecodersFolder", decoderFolder) + " ", publish);
        string licenses = File.ReadAllText(Path.ChangeExtension(game.PackPath, ".licenses.txt"));
        Assert.Contains("\ndav1d\n", licenses);
        Assert.Contains("\nOpus\n", licenses);
        Assert.Contains($"content of {VideoDecoderPackage.OpusLicenseFileName}", licenses);
    }

    [Fact]
    public async Task WithoutTheIntroNothingAboutItIsGivenToTheCompiler()
    {
        FakePrograms programs = CreatePrograms();

        await ExportAsync(ExportPlatform.Windows, programs: programs);

        string publish = Assert.Single(programs.Commands, command => command.Contains(" publish "));
        Assert.Contains("-p:ShvlchckIntroVideo= -p:ShvlchckVideoDecodersFolder= ", publish);
        Assert.DoesNotContain("dav1d", File.ReadAllText(Path.ChangeExtension(game.PackPath, ".licenses.txt")));
        Assert.Empty(downloads.RequestedUrls);
    }

    [Fact]
    public async Task AnIntroWithoutItsVideoStopsTheExport()
    {
        AddIntro("full", "another.mp4");

        Assert.Equal(ExitCode.Failed, await ExportAsync(ExportPlatform.Windows));
        Assert.Contains("SHVLCHCK_ENGN-Intro-Full.mp4", errors.ToString());
    }

    [Fact]
    public async Task DecodersThatCannotBeHadStopTheExportWithAdvice()
    {
        game.WriteData("game.json", PretendGame.GoodGameFile.Replace("\"title\"", "\"engineIntro\": \"full\", \"title\""));

        Assert.Equal(ExitCode.Failed, await ExportAsync(ExportPlatform.Windows));
        Assert.Contains("decoders --build", errors.ToString());
    }

    [Fact]
    public async Task AGameIsNotExportedWithoutALicenseItNeeds()
    {
        File.Delete(Path.Combine(DotNetFolder, "THIRD-PARTY-NOTICES.TXT"));

        Assert.Equal(ExitCode.Failed, await ExportAsync(ExportPlatform.Windows));
        Assert.Contains("must contain the license of Software inside .NET", errors.ToString());
    }

    [Fact]
    public async Task AProgramWhoseDataHasAProblemIsNotCompiled()
    {
        game.WriteData("game.json", PretendGame.GoodGameFile.Replace("60", "0"));
        FakePrograms programs = CreatePrograms();

        int exitCode = await ExportAsync(ExportPlatform.Windows, programs: programs);

        Assert.Equal(ExitCode.Failed, exitCode);
        Assert.Contains("'stepsPerSecond' is 0.", errors.ToString());
        Assert.DoesNotContain(programs.Commands, command => command.Contains("publish"));
    }

    [Fact]
    public async Task AProjectThatCannotBeExportedIsExplained()
    {
        publishAot = "";

        int exitCode = await ExportAsync(ExportPlatform.Windows);

        Assert.Equal(ExitCode.Failed, exitCode);
        Assert.Contains("build/Shvlchck.Game.props", errors.ToString());
    }

    [Fact]
    public async Task AFolderWithoutAProjectIsExplained()
    {
        int exitCode = await ExportAsync(ExportPlatform.Windows, folder.PathTo("programs"));

        Assert.Equal(ExitCode.Failed, exitCode);
        Assert.Contains("games/Starter", errors.ToString());
    }

    [Fact]
    public async Task ACompilerFailureIsShown()
    {
        FakePrograms programs = new((_, arguments) => arguments[0] == "publish"
            ? throw new ProgramFailedException("error CS1002")
            : DescribeProject());

        int exitCode = await ExportAsync(ExportPlatform.Windows, programs: programs);

        Assert.Equal(ExitCode.Failed, exitCode);
        Assert.Contains("error CS1002", errors.ToString());
    }

    [Fact]
    public async Task AnUnsupportedComputerIsExplained()
    {
        FakePrograms programs = CreatePrograms();
        ExportCommand command = CreateCommand(programs, () => throw new SetupException("Not supported."));

        int exitCode = await command.RunAsync(folder.PathTo("programs", "Star"));

        Assert.Equal(ExitCode.Failed, exitCode);
        Assert.Contains("Not supported.", errors.ToString());
        Assert.Empty(programs.Commands);
    }

    private Task<int> ExportAsync(ExportPlatform platform, string? programPath = null, FakePrograms? programs = null)
    {
        return CreateCommand(programs ?? CreatePrograms(), () => platform)
            .RunAsync(programPath ?? folder.PathTo("programs", "Star"));
    }

    /// <summary>Lets the game show the intro, with a pretend video and pretend decoders in the engine's folder.</summary>
    /// <returns>The folder of the decoders.</returns>
    private string AddIntro(string intro, string videoFileName)
    {
        game.WriteData("game.json", PretendGame.GoodGameFile.Replace("\"title\"", $"\"engineIntro\": \"{intro}\", \"title\""));
        Directory.CreateDirectory(folder.PathTo("media", "EngineIntroVideo"));
        File.WriteAllText(folder.PathTo("media", "EngineIntroVideo", videoFileName), "video");
        return PretendDecoders.Install(folder.FullPath, VideoDecoderPackage.Windows);
    }

    /// <summary>Adds a game with its source in games/Star/src, and returns games/Star.</summary>
    private string AddGame()
    {
        _ = new PretendGame(folder, "games/Star/src");
        return folder.PathTo("games", "Star");
    }

    private static void AddManual(string gameFolder, string text)
    {
        Directory.CreateDirectory(Path.Combine(gameFolder, "docs", "man"));
        File.WriteAllText(Path.Combine(gameFolder, "docs", "man", "README.md"), text);
    }

    private static string[] ListZip(string path)
    {
        using ZipArchive zip = ZipFile.OpenRead(path);
        return [.. zip.Entries.Select(entry => entry.FullName).Order(StringComparer.Ordinal)];
    }

    private static string ReadFromZip(string path, string name)
    {
        using ZipArchive zip = ZipFile.OpenRead(path);
        using StreamReader reader = new(zip.GetEntry(name)!.Open());
        return reader.ReadToEnd();
    }

    private ExportCommand CreateCommand(FakePrograms programs, Func<ExportPlatform> findPlatform)
    {
        VerifiedDownloader downloader = new(new HttpClient(downloads));
        Sdl3StaticBuilder sdl3Builder = new(downloader, new CMakeFinder(programs, null), programs, output);
        return new ExportCommand(sdl3Builder, new VideoDecoderInstaller(downloader, output), programs, findPlatform, output, errors);
    }

    private FakePrograms CreatePrograms()
    {
        return new FakePrograms((_, arguments) => arguments[0] switch
        {
            "msbuild" => DescribeProject(),
            "publish" => Compile(arguments),
            "-c" => MakeMacZip(arguments),
            _ => "",
        });
    }

    private string DescribeProject()
    {
        return $$"""
            {
              "Properties": { "AssemblyName": "Star", "PublishAot": "{{publishAot}}" },
              "Items": {
                "ResolvedRuntimePack": [
                  { "FrameworkName": "Another.Package", "PackageDirectory": "nowhere" },
                  { "FrameworkName": "Microsoft.NETCore.App", "PackageDirectory": {{JsonSerializer.Serialize(DotNetFolder)}} }
                ]
              }
            }
            """;
    }

    private string Compile(IReadOnlyList<string> arguments)
    {
        string outputFolder = arguments[arguments.ToList().IndexOf("--output") + 1];

        foreach (string fileName in compiledFiles)
        {
            string path = Path.Combine(outputFolder, fileName);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "compiled");
        }

        return "";
    }

    /// <summary>Stands in for ditto, which only a Mac has.</summary>
    private static string MakeMacZip(IReadOnlyList<string> arguments)
    {
        File.WriteAllText(arguments[^1], "zip");
        return "";
    }

    private void MarkSdl3AsBuilt(ExportPlatform platform)
    {
        string libraryFolder = Sdl3StaticBuilder.GetLibraryFolder(folder.FullPath, platform);
        Directory.CreateDirectory(libraryFolder);
        File.WriteAllText(Path.Combine(libraryFolder, Sdl3StaticBuilder.LicenseFileName), "The license of SDL");
        File.WriteAllText(
            Path.Combine(libraryFolder, Sdl3StaticBuilder.ReceiptFileName),
            Sdl3StaticBuilder.DescribeBuild(Sdl3Source.Pinned, platform));
    }
}
