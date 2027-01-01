// 270101_code
// 270101_documentation
using Shvlchck.Editors.IMGEDTR;
using Shvlchck.PictureLibrary;
using Shvlchck.Tests.Shared;

namespace Shvlchck.IMGEDTR.Tests;

/// <summary>Finding pictures with words, kinds and filters, alone and together.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class SearchTests : IDisposable
{
    private readonly TestEditor editor = new();

    public void Dispose()
    {
        editor.Dispose();
    }

    [Fact]
    public void ItBeginsWithEveryPictureThatIsNotReserved()
    {
        Assert.Equal(EditorPage.All, editor.Editor.Page);
        Assert.Equal(
            editor.Editor.Library.Pictures.Where(picture => !picture.IsReserved).Select(picture => picture.Name).Order(),
            editor.Found.Order());
    }

    [Fact]
    public void TypingFenceFindsTheFenceFirst()
    {
        editor.Search("fence");

        Assert.Equal("wooden-fence", editor.Found[0]);
        Assert.True(editor.Found.Count < 10);
    }

    [Theory]
    [InlineData("rolling pin", "baker")]
    [InlineData("WOODEN", "wooden-fence")]
    [InlineData("from the side meadow", "side-tree")]
    [InlineData("red-house", "red-house")]
    public void WordsAreFoundInNamesSentencesAndTags(string words, string expected)
    {
        editor.Search(words);

        Assert.Contains(expected, editor.Found);
    }

    [Fact]
    public void EveryWordMustFit()
    {
        editor.Search("red house");

        Assert.Contains("red-house", editor.Found);
        Assert.DoesNotContain("blue-house", editor.Found);
    }

    [Fact]
    public void AKindTheFiltersAndWordsWorkTogether()
    {
        ChooseKind(PictureKind.Plant);
        AssertAll(card => card.Kind == PictureKind.Plant);

        ChooseNext("Style", PictureWords.Describe(PictureStyle.PixelArt));
        AssertAll(card => card is { Kind: PictureKind.Plant, Style: PictureStyle.PixelArt });

        ChooseNext("Seen", PictureWords.Describe(PictureView.FromTheSide));
        AssertAll(card => card is { Kind: PictureKind.Plant, Style: PictureStyle.PixelArt, View: PictureView.FromTheSide });

        ChooseNext("Fits into", PictureWords.GetCommandWord(PictureTheme.Meadow));
        AssertAll(card => card is { Kind: PictureKind.Plant, Style: PictureStyle.PixelArt, View: PictureView.FromTheSide }
            && card.Themes.Contains(PictureTheme.Meadow));

        editor.Search("tree");
        Assert.Equal("side-tree", editor.Found[0]);
    }

    [Theory]
    [InlineData("Style")]
    [InlineData("Seen")]
    [InlineData("Fits into")]
    public void EachFilterWorksAlone(string filter)
    {
        int all = editor.Found.Count;
        editor.GiveKeyboardTo(filter);
        editor.PressKeys("enter", "down", "enter");

        Assert.InRange(editor.Found.Count, 1, all - 1);
        Assert.True(editor.Page.Search.IsNarrow);
    }

    [Fact]
    public void TheKindsSayHowManyPicturesFit()
    {
        editor.Search("tree");
        string found = $"Everything ({editor.Found.Count})";

        Assert.Contains(found, editor.Report);
    }

    [Theory]
    [InlineData("Take the filters away")]
    [InlineData("Take the filters away##cards")]
    public void WhenNothingFitsItSaysSoAndOffersAWayBack(string button)
    {
        int all = editor.Found.Count;
        editor.Search("spaceship");

        Assert.Empty(editor.Found);
        Assert.Contains("No picture fits. Take away a word or a filter.", editor.Report);

        editor.Click(button);
        Assert.Equal(all, editor.Found.Count);
        Assert.False(editor.Page.Search.IsNarrow);
        Assert.Equal("", editor.Page.Search.Words);
    }

    [Fact]
    public void AReservedPictureIsOnlyInItsOwnTab()
    {
        LibraryPicture[] reserved = [.. editor.Editor.Library.Pictures.Where(picture => picture.IsReserved)];
        Assert.NotEmpty(reserved);

        foreach (LibraryPicture picture in reserved)
        {
            editor.Search(picture.Name);
            Assert.DoesNotContain(picture.Name, editor.Found);

            if (editor.Found.Count == 0)
            {
                Assert.Contains("one in the tab Reserved does", editor.Report);
            }

            editor.Click("Take the filters away");
        }

        editor.OpenTab(EditorPage.Reserved);
        Assert.Equal(reserved.Select(picture => picture.Name).Order(), editor.Found.Order());
        Assert.Equal(editor.Found[0], editor.Editor.Chosen.Picture!.Name);
        Assert.EndsWith(" --reserved", editor.Editor.ChosenPanel.Command, StringComparison.Ordinal);
    }

    [Fact]
    public void EachTabKeepsItsSearchAndItsChosenPicture()
    {
        editor.Search("fence");
        editor.Choose(editor.Editor.Library.FindByName("wooden-fence")!);
        editor.OpenTab(EditorPage.Reserved);
        Assert.NotEqual("wooden-fence", editor.Editor.Chosen.Picture!.Name);

        editor.OpenTab(EditorPage.All);
        Assert.Equal("wooden-fence", editor.Editor.Chosen.Picture!.Name);
        Assert.Equal("fence", editor.Page.Search.Words);
    }

    [Fact]
    public void NewIsEmptyAndSaysWhatWillBeThere()
    {
        editor.OpenTab(EditorPage.New);

        Assert.Equal(EditorPage.New, editor.Editor.Page);
        Assert.Null(editor.Editor.OpenPage);
    }

    private void ChooseKind(PictureKind kind)
    {
        editor.GiveKeyboardTo("kinds");
        editor.PressKeys([.. Enumerable.Repeat("down", Array.IndexOf(Enum.GetValues<PictureKind>(), kind) + 1)]);
    }

    /// <summary>Goes down in a choice until the page has what is wanted.</summary>
    private void ChooseNext(string filter, string wanted)
    {
        for (int tries = 0; tries < 20; tries++)
        {
            editor.GiveKeyboardTo(filter);
            editor.PressKeys("enter", "down", "enter");

            if (editor.Found.Count > 0 && editor.Page.Found.All(picture => PictureSearch.DescribeTags(picture.Card).Contains(wanted, StringComparison.Ordinal)))
            {
                return;
            }
        }

        Assert.Fail($"'{filter}' has no '{wanted}'.");
    }

    private void AssertAll(Predicate<PictureCard> fits)
    {
        Assert.NotEmpty(editor.Found);
        Assert.Equal(
            editor.Editor.Library.Pictures.Where(picture => !picture.IsReserved && fits(picture.Card)).Select(picture => picture.Name).Order(),
            editor.Found.Order());
    }
}
