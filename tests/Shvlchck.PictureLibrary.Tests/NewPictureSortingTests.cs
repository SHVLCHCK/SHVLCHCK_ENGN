// 270101_code
// 270101_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary.Adding;

namespace Shvlchck.PictureLibrary.Tests;

/// <summary>Pictures from outside, and what is said about new ones, in a library in a temporary folder.</summary>
public sealed class NewPictureSortingTests : IDisposable
{
    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Theory]
    [InlineData("house.png", PictureKind.House, "House", "house")]
    [InlineData("old_oak-tree.PNG", PictureKind.Plant, "Old oak tree", "old-oak-tree")]
    [InlineData("家.png", PictureKind.Thing, "My picture", "my-picture")]
    public void TheNameAndTheKindAreGuessedFromTheFile(string fileName, PictureKind kind, string title, string name)
    {
        using GameData data = Open();

        OwnPictureCard card = OwnPicture.Guess(Read(fileName), LibraryPictures.Load(data), folder.FullPath);

        Assert.Equal((kind, title, name), (card.Kind, card.Title, OwnPicture.FindName(card.Title, card.Style)));
    }

    [Fact]
    public void ATakenNameIsCountedOn()
    {
        Save("House");
        Save("House 2");
        using GameData data = Open();

        OwnPictureCard card = OwnPicture.Guess(Read("house.png"), LibraryPictures.Load(data), folder.FullPath);

        Assert.Equal("House 3", card.Title);
    }

    [Fact]
    public void AnErrorInTheMiddleOfAddingLeavesNothing()
    {
        // A folder in the place of the card stops the second file.
        Directory.CreateDirectory(folder.PathTo("pictures", "house", PictureCard.FileName));

        Assert.Throws<ShvlchckException>(() => Save("House"));

        Assert.False(File.Exists(folder.PathTo("pictures", "house", "house.png")));
    }

    [Fact]
    public void WordsForTheNextDrawingAreShortenedAndEmptyOnesTakeThemAway()
    {
        Save("House");

        Change(data => NewPictureSorting.AskToRedo(data, "house", $"  roof\n {new string('a', 200)}"));
        Assert.Equal(NewPictureSorting.LongestWish, Card("house").Redo!.Length);
        Assert.StartsWith("roof a", Card("house").Redo);
        Change(data => NewPictureSorting.AskToRedo(data, "house", " "));

        Assert.Null(Card("house").Redo);
        Assert.True(Card("house").IsNew);
    }

    [Fact]
    public void APictureThatIsNotNewIsNeverRemoved()
    {
        Save("House");
        Change(data => NewPictureSorting.Keep(data, "house"));
        Dictionary<string, string> before = ReadFiles();
        using GameData data = Open();

        ShvlchckException refused = Assert.Throws<ShvlchckException>(() => NewPictureSorting.Remove(data, "house"));

        Assert.Contains("not marked as new", refused.Message);
        Assert.Equal(before, ReadFiles());
    }

    [Fact]
    public void ARemovedPictureComesBackWithAllItsFolders()
    {
        Save("House");
        Directory.CreateDirectory(folder.PathTo("pictures", "house", LibraryPictures.RecipeFolder));
        File.WriteAllText(folder.PathTo("pictures", "house", LibraryPictures.RecipeFolder, "note.txt"), "kept");
        Save("Other");
        Dictionary<string, string> before = ReadFiles();
        using GameData data = Open();

        RemovedPicture removed = NewPictureSorting.Remove(data, "house");
        Assert.False(Directory.Exists(folder.PathTo("pictures", "house")));
        Assert.True(File.Exists(folder.PathTo("pictures", "other", PictureCard.FileName)));
        NewPictureSorting.Restore(data, removed);

        Assert.Equal(before, ReadFiles());
    }

    [Fact]
    public void AFileThatCannotBeDeletedStopsTheRemovingAndNothingIsGone()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows refuses to delete a file that another program has open.");
        Save("House");
        Dictionary<string, string> before = ReadFiles();
        using GameData data = Open();

        using (FileStream held = new(folder.PathTo("pictures", "house", "house.png"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.Throws<ShvlchckException>(() => NewPictureSorting.Remove(data, "house"));
        }

        Assert.Equal(before, ReadFiles());
    }

    [Fact]
    public void ARemovedPictureDoesNotReplaceAnotherOne()
    {
        Save("House");
        using GameData data = Open();
        RemovedPicture removed = NewPictureSorting.Remove(data, "house");
        Save("House");
        Dictionary<string, string> before = ReadFiles();

        Assert.Throws<ShvlchckException>(() => NewPictureSorting.Restore(data, removed));

        Assert.Equal(before, ReadFiles());
    }

    /// <summary>Every file with its contents. A file that was put back has a new time, so times do not count.</summary>
    private Dictionary<string, string> ReadFiles()
    {
        return Directory.GetFiles(folder.FullPath, "*", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .ToDictionary(path => Path.GetRelativePath(folder.FullPath, path), path => Convert.ToHexString(File.ReadAllBytes(path)));
    }

    private static IncomingPicture Read(string fileName)
    {
        Image image = new(4, 4);
        image.SetPixel(1, 1, new Color(1f, 0f, 0f));
        return IncomingPicture.Read(fileName, image.ToPng());
    }

    private void Save(string title)
    {
        OwnPictureCard card = new()
        {
            Title = title,
            Kind = PictureKind.Thing,
            Style = PictureStyle.PixelArt,
            View = PictureView.FromAbove,
            Themes = [PictureTheme.Village],
        };
        OwnPicture.Save(folder.FullPath, card, Read($"{title}.png"));
    }

    private void Change(Action<GameData> change)
    {
        using GameData data = Open();
        change(data);
    }

    private PictureCard Card(string name)
    {
        using GameData data = Open();
        return LibraryPictures.Load(data).FindByName(name)!.Card;
    }

    private GameData Open()
    {
        Directory.CreateDirectory(folder.PathTo("pictures"));
        return GameData.OpenFolder(folder.FullPath);
    }
}
