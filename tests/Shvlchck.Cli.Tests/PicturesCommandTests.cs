// 270101_code
// 270101_documentation
using Shvlchck.Cli.Data;
using Shvlchck.Cli.Pictures;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.PictureLibrary;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

public sealed class PicturesCommandTests : IDisposable
{
    private static readonly string Engine = SavedSchema.FindRepository();

    private readonly TemporaryGames games = new();
    private readonly StringWriter output = new();
    private readonly StringWriter errors = new();

    public void Dispose()
    {
        games.Dispose();
    }

    [Fact]
    public void EveryPictureIsListedWithItsSentence()
    {
        Assert.Equal(ExitCode.Success, List());

        Assert.Equal("", errors.ToString());
        Assert.Contains("Ground and walls", output.ToString());
        Assert.Matches(@"(?m)^  apple-tree +A small tree full of red apples\. \(pixel art, from above, 64 x 78\)\r?$", output.ToString());
        Assert.Matches(@"(?m)^  cartoon-tree +.*\(cartoon, from the side, 128 x 128\)\r?$", output.ToString());
    }

    [Fact]
    public void OurMainCharactersAreListedOnlyWhenAskedFor()
    {
        List();
        Assert.DoesNotContain("honey-badger", output.ToString());
        Assert.Contains("--reserved lists only those", output.ToString());

        output.GetStringBuilder().Clear();
        Assert.Equal(ExitCode.Success, List("--reserved"));
        Assert.Contains("honey-badger", output.ToString());
        Assert.DoesNotContain("apple-tree", output.ToString());
        Assert.Contains("6 pictures.", output.ToString());
    }

    [Fact]
    public void OptionsWorkTogether()
    {
        Assert.Equal(ExitCode.Success, List("--kind", "plant", "--style", "pixel-art", "--view", "from-the-side", "--theme", "meadow"));

        Assert.Contains("side-tree", output.ToString());
        Assert.DoesNotContain("cartoon-", output.ToString());
        Assert.DoesNotContain("  tree ", output.ToString());
        Assert.DoesNotContain("side-bee", output.ToString());
    }

    [Fact]
    public void ItSaysWhenNothingFits()
    {
        Assert.Equal(ExitCode.Success, List("--style", "realistic"));

        Assert.Contains("The library has no picture like that.", output.ToString());
    }

    [Theory]
    [InlineData("--view cannot be 'side'. Use one of these: from-above, from-the-side, in-3d.", "--view", "side")]
    [InlineData("--style needs a word after it. Use one of these: pixel-art, cartoon, realistic.", "--style")]
    [InlineData("does not know 'trees'. It has --kind, --theme, --style, --view and --reserved. To copy a picture into a game, write its name", "trees")]
    public void AWrongOptionIsExplained(string expected, params string[] options)
    {
        Assert.Equal(ExitCode.WrongUsage, List(options));

        Assert.Contains(expected, errors.ToString());
    }

    /// <summary>The help names each word, and a new kind or theme has to be added there.</summary>
    [Fact]
    public async Task TheHelpAndTheManualHaveEveryWord()
    {
        using FakeDownloads downloads = new(System.Net.HttpStatusCode.OK, []);
        await CommandLineTests.CreateCommandLine(downloads, output, errors).RunAsync(["help"]);
        string help = output.ToString();
        string page = File.ReadAllText(Path.Combine(Engine, "docs/man/Command-Line.md"));
        IEnumerable<Enum> values =
        [
            .. Enum.GetValues<PictureKind>().Cast<Enum>(),
            .. Enum.GetValues<PictureTheme>().Cast<Enum>(),
            .. Enum.GetValues<PictureStyle>().Cast<Enum>(),
            .. Enum.GetValues<PictureView>().Cast<Enum>(),
        ];

        Assert.All(values.Select(PictureWords.GetCommandWord), word =>
        {
            Assert.Contains(word, help);
            Assert.Contains($"`{word}`", page);
        });
    }

    /// <summary>Also our main characters, so that no picture is left out.</summary>
    [Fact]
    public void AGameWithEveryPictureIsGoodData()
    {
        string game = games.AddGame("First");
        TemporaryGames.NameSchema(game);
        using GameData library = GameData.OpenFolder(Path.Combine(Engine, LibraryPictures.DataFolder));
        LibraryPictures shelf = LibraryPictures.Load(library);
        PictureCopies copies = new(library, GameFolder.Open(game));

        Assert.All(shelf.Pictures, picture => Assert.Empty(copies.Copy(picture, canReplace: false)));

        Assert.Empty(DataFolderChecker.Check(Path.Combine(game, "src/data")).Problems);
    }

    [Theory]
    [InlineData("wooden-fence", "\"pieces\": { \"fence\": { \"file\": \"pictures/wooden-fence/wooden-fence.json\", \"joins\": [] } }", "Pictures from the library", "MapViews")]
    [InlineData("red-house", "It covers 5 x 3 tiles.", "Pictures from the library", "MapViews")]
    [InlineData("village-ground", "Its other grounds are marks of the map: path, soft-ground, water.", "Pictures from the library", "MapViews")]
    [InlineData("cartoon-cottage", "The same file needs \"pixelsPerTile\": 96, \"isSmooth\": true", "Pictures from the library", "MapViews")]
    [InlineData("cartoon-hedge", "\"joins\": []", "Pictures from the library", "MapViews")]
    [InlineData("cartoon-village-ground", "\"pixelsPerTile\": 96, \"isSmooth\": true, \"groundPieces\"", "Pictures from the library", "MapViews")]
    [InlineData("chest", "\"piece\": \"shut\"", "Pictures from the library", "MapViews")]
    [InlineData("side-tree", "For a map with SideGround", "Pictures from the library", "MapViews")]
    [InlineData("far-hills", "FarPicture", "Pictures from the library", "MapViews")]
    [InlineData("cartoon-chest", "PicturePieces draws each by its name", "Pictures from the library", null)]
    [InlineData("child", "pictures/child/child.json has its movements", "An animation", "Animation")]
    [InlineData("smith", "WalkingPicture is shorter", "An animation", "Animation")]
    [InlineData("cartoon-bee", "TextureFilter.Smooth as its last value", "An animation", "Animation")]
    [InlineData("cartoon-baker", "pictures/cartoon-baker/movements.json its movements", "Somebody with joints", "JointedFigures")]
    [InlineData("cartoon-tree", "pictures/cartoon-tree/cartoon-tree.png is one whole picture", "Draw", null)]
    [InlineData("cartoon-boards", "covers surfaces of a 3D world", "A room from a map", null)]
    public void ACopySaysHowTheGameShowsIt(string name, string advice, string section, string? library)
    {
        string game = games.AddGame("First");

        Assert.Equal(ExitCode.Success, Copy(name, game));

        Assert.Equal("", errors.ToString());
        Assert.True(File.Exists(Path.Combine(game, $"src/data/pictures/{name}/{name}.png")));
        Assert.False(File.Exists(Path.Combine(game, $"src/data/pictures/{name}/card.json")));
        Assert.Contains(advice, output.ToString());
        Assert.Contains($"\"{section}\" in docs/man/AI-Guide.md", output.ToString());
        Assert.Contains($"\n### {section}\n".Replace("### Draw\n", "## Draw\n"), File.ReadAllText(Path.Combine(Engine, "docs/man/AI-Guide.md")).ReplaceLineEndings("\n"));
        Assert.Equal(library is not null, output.ToString().Contains($"does not use Shvlchck.{library} yet"));
    }

    [Fact]
    public void OurMainCharactersAreCopiedOnlyWhenAskedFor()
    {
        string game = games.AddGame("First");

        Assert.Equal(ExitCode.Failed, Copy("honey-badger", game));
        Assert.Contains("one of our main characters", errors.ToString());
        Assert.False(Directory.Exists(Path.Combine(game, "src/data/pictures")));

        Assert.Equal(ExitCode.Success, Copy("honey-badger", game, "--reserved"));
        Assert.True(File.Exists(Path.Combine(game, "src/data/pictures/honey-badger/honey-badger.png")));
    }

    [Fact]
    public void AnotherFileIsReplacedOnlyWhenAsked()
    {
        string game = games.AddGame("First");
        string path = Path.Combine(game, "src", "data", "pictures", "well", "well.json");
        Copy("well", game);
        string good = File.ReadAllText(path);
        Assert.Equal(ExitCode.Success, Copy("well", game));
        File.WriteAllText(path, "{}");

        Assert.Equal(ExitCode.Failed, Copy("well", game));
        Assert.Contains($"First has other files with these names: {path}. Add --replace", errors.ToString());
        Assert.Equal("{}", File.ReadAllText(path));

        Assert.Equal(ExitCode.Success, Copy("well", game, "--replace"));
        Assert.Equal(good, File.ReadAllText(path));
    }

    [Fact]
    public void AnUnknownPictureGameOrOptionIsExplained()
    {
        string game = games.AddGame("First");
        Assert.Equal(ExitCode.Failed, Copy("house", game));
        Assert.Contains("There is no picture 'house'. Did you mean blue-house, ", errors.ToString());

        Assert.Equal(ExitCode.Failed, Copy("well", games.Folder));
        Assert.Contains("There is no game in", errors.ToString());

        Assert.Equal(ExitCode.WrongUsage, Copy("well", game, "--reserve"));
        Assert.Contains("does not know '--reserve'. After the folder of the game it has --reserved and --replace.", errors.ToString());
    }

    [Fact]
    public async Task TheCommandLineTellsCopyingFromListing()
    {
        string game = games.AddGame("First");
        using FakeDownloads downloads = new(System.Net.HttpStatusCode.OK, []);
        CommandLine commandLine = CommandLineTests.CreateCommandLine(downloads, output, errors);

        Assert.Equal(ExitCode.Success, await commandLine.RunAsync(["pictures", "well", game, "--replace"]));
        Assert.Contains("Copied well to", output.ToString());

        Assert.Equal(ExitCode.Success, await commandLine.RunAsync(["pictures", "--kind", "house"]));
        Assert.Contains("red-house", output.ToString());
    }

    private int Copy(string name, string game, params string[] options)
    {
        return new PicturesCommand(output, errors).Copy(Engine, name, game, options);
    }

    private int List(params string[] options)
    {
        return new PicturesCommand(output, errors).List(Engine, options);
    }
}
