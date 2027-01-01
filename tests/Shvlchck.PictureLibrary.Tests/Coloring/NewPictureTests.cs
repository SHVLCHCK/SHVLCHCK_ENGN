// 270101_code
// 270101_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.PictureLibrary.Coloring;
using Shvlchck.PictureLibrary.Drawing;

namespace Shvlchck.PictureLibrary.Tests.Coloring;

public sealed class NewPictureTests : IDisposable
{
    private static readonly Color Blue = Core.DataColorConverter.Read("#3366b3")!.Value;

    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Theory]
    [InlineData("red-house", "Blue house", "blue-house")]
    [InlineData("red-house", "  Café, by the Sea! ", "cafe-by-the-sea")]
    [InlineData("red-house", "Miller's house 2", "millers-house-2")]
    [InlineData("red-house", "Cartoon house", "house")]
    [InlineData("red-house", "家", "")]
    [InlineData("cartoon-baker", "Green baker", "cartoon-green-baker")]
    [InlineData("cartoon-baker", "Cartoon green baker", "cartoon-green-baker")]
    [InlineData("side-bee", "Blue bee from the side", "side-blue-bee")]
    [InlineData("side-bee", "Blue bee", "side-blue-bee")]
    public void TheFolderIsNamedLikeTheOthersOfItsStyle(string first, string title, string name)
    {
        using GameData data = Copy(first);

        Assert.Equal(name, new NewPicture(data, Find(data, first)).FindName(title));
    }

    [Fact]
    public void ANameThatDoesNotWorkGetsAMessage()
    {
        using GameData data = Copy("red-house", "bush");
        Directory.CreateDirectory(folder.PathTo("pictures", "green-house"));
        NewPicture saving = new(data, Find(data, "red-house"));
        LibraryPictures shelf = LibraryPictures.Load(data);

        Assert.Null(saving.FindMistake("Blue house", shelf));
        Assert.Contains("Write a name", saving.FindMistake("  ", shelf));
        Assert.Contains("There is a picture called Red house already", saving.FindMistake("red HOUSE", shelf));
        Assert.Contains("There is a picture called Bush already", saving.FindMistake("bush!", shelf));
        Assert.Contains("has a folder green-house already", saving.FindMistake("Green house", shelf));
        Assert.Contains("cannot be a folder", saving.FindMistake("家", shelf));
        Assert.Contains("cannot be a folder", saving.FindMistake("Blue | house", shelf));
        Assert.Contains("cannot be a folder", saving.FindMistake("con", shelf));
        Assert.Contains("40 or shorter", saving.FindMistake(new string('a', 41), shelf));
    }

    [Theory]
    [InlineData("red-house")]
    [InlineData("cartoon-clod")]
    [InlineData("side-frog")]
    public void TheNewPictureIsOneOfTheLibraryAndTheFirstOneStaysAsItWas(string first)
    {
        using GameData data = Copy(first);
        Dictionary<string, byte[]> before = data.FileNames.ToDictionary(name => name, data.ReadBytes);

        string name = Save(data, first, "Blue one", "A blue one");

        using GameData after = GameData.OpenFolder(folder.FullPath);
        LibraryPictures shelf = LibraryPictures.Load(after);
        LibraryPicture old = shelf.FindByName(first)!;
        LibraryPicture added = shelf.FindByName("blue ONE")!;
        Assert.Empty(shelf.DescribeProblems());
        Assert.Equal(name, added.Name);
        Assert.Equal(old.Card with { Name = "Blue one", About = "A blue one.", RecoloredFrom = first, IsNew = true }, added.Card with { Themes = old.Card.Themes, ShowsWith = old.Card.ShowsWith });
        Assert.Equal(old.Card.Themes, added.Card.Themes);
        Assert.Equal(old.FileNames.Count, added.FileNames.Count);
        Assert.All(before, file => Assert.Equal(file.Value, after.ReadBytes(file.Key)));
        AssertDrawsItself(after, added);
    }

    [Fact]
    public void AMainCharacterStaysReservedAndNobodyElseBecomesOne()
    {
        using GameData data = Copy("heroine-in-battle", "red-house");
        Save(data, "red-house", "Blue house", "");
        string path = folder.PathTo("pictures", "blue-house", PictureCard.FileName);
        string card = File.ReadAllText(path);
        using GameData after = GameData.OpenFolder(folder.FullPath);

        Assert.False(Find(after, "blue-house").IsReserved);
        Assert.Equal(Find(after, "red-house").Card.About, Find(after, "blue-house").Card.About);

        // Somebody could still write it into the card by hand.
        File.WriteAllText(path, card.Replace("\"recipe\"", "\"isReserved\": true,\n  \"recipe\""));
        Assert.Contains("everybody may use", Assert.Single(LibraryPictures.Load(after).DescribeProblems()));
        File.WriteAllText(path, card.Replace("\"red-house\"", "\"heroine-in-battle\""));
        Assert.Contains("'isReserved' must be true", Assert.Single(LibraryPictures.Load(after).DescribeProblems()));
    }

    [Fact]
    public void AnErrorInTheMiddleLeavesTheLibraryAsItWas()
    {
        using GameData data = Copy("red-house");

        // The card is written last, and a folder with its name is in the way.
        Directory.CreateDirectory(folder.PathTo("pictures", "blue-house", PictureCard.FileName));
        string[] before = FindAll();

        Assert.Throws<ShvlchckException>(() => Save(data, "red-house", "Blue house", ""));

        Assert.Equal(before, FindAll());
    }

    private static void AssertDrawsItself(GameData data, LibraryPicture picture)
    {
        Drawing.DrawnPicture drawn = RecipeDrawing.Draw(data.Folder!, picture)!;

        Assert.Equal(picture.Card.Size, drawn.Size);
        Assert.All(
            drawn.Sheets,
            sheet => Assert.Equal(data.ReadBytes(LibraryPictures.GetPath(picture.Name, $"{picture.Name}{sheet.Key}.png")), sheet.Value.ToPng()));
        Assert.All(
            drawn.Texts,
            text => Assert.Equal(File.ReadAllText(Path.Combine(data.Folder!, LibraryPictures.GetPath(picture.Name, $"{picture.Name}{text.Key}.json"))), text.Value));
    }

    private static string Save(GameData data, string first, string title, string about)
    {
        LibraryPicture picture = Find(data, first);
        PictureRecolor recolor = PictureRecolor.Read(data, picture);
        RecipeColors colors = recolor.ReadColors();
        return new NewPicture(data, picture).Save(recolor, colors.With(colors.Groups[0].WithColor(Blue)), title, about);
    }

    private static LibraryPicture Find(GameData data, string name)
    {
        return LibraryPictures.Load(data).FindByName(name)!;
    }

    private string[] FindAll()
    {
        return [.. Directory.EnumerateFileSystemEntries(folder.FullPath, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)];
    }

    /// <summary>Copies some pictures with their recipes, so that nothing is written into the real library.</summary>
    private GameData Copy(params string[] names)
    {
        foreach (string name in names)
        {
            string source = Path.Combine(RealLibrary.Folder, LibraryPictures.Folder, name);

            foreach (string path in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            {
                string target = folder.PathTo(LibraryPictures.Folder, name, Path.GetRelativePath(source, path));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(path, target);
            }
        }

        return GameData.OpenFolder(folder.FullPath);
    }
}
