// 270101_code
// 270101_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;

namespace Shvlchck.PictureLibrary.Tests;

public sealed class PictureShelfTests : IDisposable
{
    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void AFolderWithoutACardIsAMistake()
    {
        Add("lost", "lost.png", "");

        Assert.Equal(["pictures/lost has no card.json. Write one, or remove the folder."], Read().DescribeProblems());
    }

    [Fact]
    public void ACardWithoutAPictureIsAMistake()
    {
        AddCard("oak", "Oak");

        Assert.Contains("There is no picture oak.png beside it", Assert.Single(Read().DescribeProblems()));
    }

    [Fact]
    public void TwoPicturesCannotHaveTheSameName()
    {
        AddPicture("oak", "Oak");
        AddPicture("old-oak", "Oak");

        Assert.Contains("oak and old-oak are both called 'Oak'", Assert.Single(Read().DescribeProblems()));
    }

    [Fact]
    public void ACardNeedsASentenceAndDifferentThemes()
    {
        AddPicture("oak", "Oak", about: "An oak", themes: """["forest", "forest"]""");

        Assert.Equal(2, Read().DescribeProblems().Count);
    }

    [Fact]
    public void AGameGetsEverythingButTheCardAndTheRecipe()
    {
        AddPicture("oak", "Oak");
        Add("oak", "oak.json", "{}");
        Add("oak", "recipe/things.json", "{}");

        Assert.Equal(["pictures/oak/oak.json", "pictures/oak/oak.png"], Assert.Single(Read().Pictures).FileNames.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void OptionsWorkTogether()
    {
        AddPicture("oak", "Oak");
        AddPicture("hero", "Hero", more: """, "isReserved": true""");
        LibraryPictures shelf = Read();

        Assert.Equal("oak", Assert.Single(shelf.Find(new PictureFilter())).Name);
        Assert.Equal("hero", Assert.Single(shelf.Find(new PictureFilter { IsForReserved = true })).Name);
        Assert.Single(shelf.Find(new PictureFilter { Kind = PictureKind.Plant, Theme = PictureTheme.Forest, Style = PictureStyle.PixelArt, View = PictureView.FromAbove }));
        Assert.Empty(shelf.Find(new PictureFilter { Kind = PictureKind.Plant, Style = PictureStyle.Cartoon }));
        Assert.Empty(shelf.Find(new PictureFilter { Theme = PictureTheme.Cellar }));
        Assert.Empty(shelf.Find(new PictureFilter { View = PictureView.In3D }));
    }

    private LibraryPictures Read()
    {
        using GameData data = GameData.OpenFolder(folder.FullPath);
        return LibraryPictures.Load(data);
    }

    private void AddPicture(string name, string title, string about = "An oak.", string themes = """["forest"]""", string more = "")
    {
        AddCard(name, title, about, themes, more);
        Add(name, $"{name}.png", "");
    }

    private void AddCard(string name, string title, string about = "An oak.", string themes = """["forest"]""", string more = "")
    {
        Add(name, "card.json", $$"""
            {
              "$schema": "../picture-card.schema.json", "formatVersion": 1, "name": "{{title}}", "about": "{{about}}", "kind": "plant",
              "themes": {{themes}}, "style": "pixelArt", "view": "fromAbove", "size": { "width": 1, "height": 1 }, "game": "DeepSett"{{more}}
            }
            """);
    }

    private void Add(string picture, string fileName, string contents)
    {
        string path = Path.Combine(folder.FullPath, LibraryPictures.Folder, picture, fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, contents);
    }
}
