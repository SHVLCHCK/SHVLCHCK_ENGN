// 270101_code
// 270101_documentation
using Shvlchck.Cli.Pictures;
using Shvlchck.PictureLibrary;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

public sealed class PicturesCommandTests
{
    private static readonly string Engine = SavedSchema.FindRepository();

    private readonly StringWriter output = new();
    private readonly StringWriter errors = new();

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
    [InlineData("does not know 'trees'. It has --kind, --theme, --style, --view and --reserved.", "trees")]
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

    private int List(params string[] options)
    {
        return new PicturesCommand(output, errors).List(Engine, options);
    }
}
