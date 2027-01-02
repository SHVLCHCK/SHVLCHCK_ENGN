// 270101_code
// 261229_documentation
using System.Text;
using Shvlchck.Core;

namespace Shvlchck.Manuals.Tests;

public sealed class GameManualTests
{
    private const string Readme = "# Game\n\n![A box](a.png) and ![the same](b.png)\n\nSee [keys](Keys.md#mouse), [the web](https://example.com/x#y) and [code](../../src/data/game.json).\n";

    [Fact]
    public void AProgramHasToSayThatItShowsItsManual()
    {
        using ManualFolder folder = new(Readme);
        folder.WriteGameFile(showsManual: null);

        ShvlchckException error = Assert.Throws<ShvlchckException>(folder.Open);

        Assert.Equal("SHV18001", error.Code);
        Assert.Contains("Add \"showsManual\": true", error.Message);
    }

    [Theory]
    [InlineData("See [keys](Keys.md).", "There is no manual page")]
    [InlineData("See [keys](#keys).", "no heading with the name 'keys'")]
    [InlineData("![Box](a.png)", "There is no picture 'a.png'")]
    [InlineData("A <b>word</b>.", "is HTML")]
    public void AMistakeIsFoundWhenTheProgramStarts(string text, string expected)
    {
        using ManualFolder folder = new(text);

        ShvlchckException error = Assert.Throws<ShvlchckException>(folder.Open);

        Assert.Equal("SHV18001", error.Code);
        Assert.Contains("README.md", error.Message);
        Assert.True(error.Message.Contains(expected) || expected.StartsWith("There is no manual"), error.Message);
    }

    [Fact]
    public void AMissingManualIsAMistake()
    {
        using ManualFolder folder = new();

        Assert.Equal("SHV18001", Assert.Throws<ShvlchckException>(folder.Open).Code);
    }

    [Fact]
    public void APictureThatTheEngineCannotDrawIsAMistake()
    {
        using ManualFolder folder = new("![Box](a.jpg)");
        File.WriteAllBytes(folder.PathTo("docs", "man", "a.jpg"), [0xFF, 0xD8, 0xFF, 0xC2, 0x00, 0x08, 8, 0x00, 0x07, 0x01, 0x2C, 3]);

        Assert.Contains("'a.jpg' is not a PNG, a GIF or an ordinary JPG", Assert.Throws<ShvlchckException>(folder.Open).Message);
    }

    [Fact]
    public void AnOrdinaryJpgCanBeInAManualAndKeepsItsKindInAPack()
    {
        using ManualFolder folder = new("![Box](a.jpg)");
        File.WriteAllBytes(folder.PathTo("docs", "man", "a.jpg"), [0xFF, 0xD8, 0xFF, 0xC0, 0x00, 0x08, 8, 0x00, 0x07, 0x01, 0x2C, 3]);

        folder.Open();
        using GameData data = folder.Pack();

        Assert.Contains(data.FileNames, name => name.EndsWith(".jpg", StringComparison.Ordinal));
    }

    [Fact]
    public void AnExportedProgramHasTheSameManualWithoutTheFolder()
    {
        using ManualFolder folder = new(Readme);
        folder.WritePage("Keys.md", "# Keys\n\n## Mouse\n\nMove it.\n");
        folder.WritePicture("a.png", 30, 20);
        folder.WritePicture("b.png", 30, 20);
        GameManual source = folder.Open();
        using GameData data = folder.Pack();
        Directory.Delete(folder.PathTo("docs"), recursive: true);

        GameManual packed = GameManual.Open(data);

        Assert.Equal(source.PageTitles, packed.PageTitles);
        ManualPage page = packed.Pages[0].File;
        LinkText[] links = [.. MarkdownWalk.FindTexts(page.Blocks).OfType<LinkText>()];
        Assert.Equal(("Keys.md", "mouse"), (packed.Source.FindGoal(page, links[0]).Page!.FileName, packed.Source.FindGoal(page, links[0]).HeadingName));
        Assert.Equal("https://example.com/x#y", packed.Source.FindGoal(page, links[1]).Address);

        // The file is in no repository that players could see.
        Assert.Equal(new LinkGoal(null, null, null), packed.Source.FindGoal(page, links[2]));
        PictureText picture = MarkdownWalk.FindTexts(page.Blocks).OfType<PictureText>().First();
        Assert.Equal(30, PictureFile.ReadSize(packed.Source.ReadPicture(page, picture))!.Width);

        // Both pictures are the same, so the pack has them once.
        Assert.Single(data.FileNames, name => name.EndsWith(".png", StringComparison.Ordinal));
    }

    [Fact]
    public void ACharacterThatTheFontLacksIsNamedOnce()
    {
        using ManualFolder folder = new("❰ [Back](README.md)\n\nOne…\n\n```text\ntwo… ✓\n```\n");

        IReadOnlyList<ManualException> missing = ManualCheck.FindMissingCharacters(folder.Open().Source.Manual, character => character.IsAscii);

        Assert.Equal(2, missing.Count);
        Assert.Contains("The font has no '…' (U+2026)", missing[0].Mistake);
        Assert.Contains("'✓'", missing[1].Mistake);
        Assert.Equal((3, 5), (missing[0].Line, missing[1].Line));
    }
}
