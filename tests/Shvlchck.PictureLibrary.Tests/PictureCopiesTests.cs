// 270101_code
// 270101_documentation
using Shvlchck.Animation;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.PictureLibrary.Tests;

public sealed class PictureCopiesTests : IDisposable
{
    private readonly TemporaryGames games = new();
    private readonly GameData library = GameData.OpenFolder(RealLibrary.Folder);

    public void Dispose()
    {
        library.Dispose();
        games.Dispose();
    }

    [Fact]
    public void EveryPictureCanBeCopiedAndItsFilesCanBeRead()
    {
        string folder = games.AddGame("First");
        PictureCopies copies = new(library, GameFolder.Open(folder));
        Assert.All(RealLibrary.Shelf.Pictures, picture => Assert.Empty(copies.Copy(picture, canReplace: false)));

        using GameData game = GameData.OpenFolder(Path.Combine(folder, "src/data"));
        Assert.DoesNotContain(game.FileNames, name => name.EndsWith(PictureCard.FileName) || name.Contains("/recipe/"));

        foreach (LibraryPicture picture in RealLibrary.Shelf.Pictures)
        {
            string[] files = [.. picture.FileNames.Where(name => name.EndsWith(".json"))];
            Assert.All(files, name => AssertNamesItsSchema(Path.Combine(folder, "src/data", name)));

            switch (new PictureFiles(library).FindParts(picture))
            {
                case PictureParts.Pieces:
                    PicturePiecesFile pieces = game.Read(Assert.Single(files), PicturePiecesFile.Format);
                    Assert.Contains(pieces.Picture, game.FileNames);
                    break;

                case PictureParts.Movements:
                    Assert.All(files, name => Assert.NotEmpty(AnimationSheet.Load(game, name).Names));
                    break;

                case PictureParts.Joints:
                    Assert.Equal([$"pictures/{picture.Name}/{picture.Name}.json", $"pictures/{picture.Name}/movements.json"], files.Order());
                    break;

                default:
                    Assert.Empty(files);
                    break;
            }
        }
    }

    [Theory]
    [InlineData("far-hills", "None")]
    [InlineData("wooden-fence", "Pieces")]
    [InlineData("child", "Movements")]
    [InlineData("cartoon-bee", "Movements")]
    [InlineData("cartoon-baker", "Joints")]
    public void WhatIsBesideAPictureIsFound(string name, string parts)
    {
        PictureCopies copies = new(library, GameFolder.Open(games.AddGame("First")));

        Assert.Equal(parts, new PictureFiles(library).FindParts(Find(name)).ToString());
    }

    [Fact]
    public void AGameWithAFolderOfItsOwnFindsItsOwnSchemas()
    {
        string folder = games.AddGameOutside("Far");

        Assert.Empty(new PictureCopies(library, GameFolder.Open(folder)).Copy(Find("well"), canReplace: false));

        Assert.Contains(
            "\"../../../../engine/schemas/picture-pieces.schema.json\"", File.ReadAllText(Path.Combine(folder, "src/data/pictures/well/well.json")));
    }

    [Fact]
    public void TheSamePictureAgainIsNoMistakeAndAnotherOneStays()
    {
        string folder = games.AddGame("First");
        PictureCopies copies = new(library, GameFolder.Open(folder));
        string path = Path.Combine(folder, "src", "data", "pictures", "well", "well.png");
        copies.Copy(Find("well"), canReplace: false);
        byte[] good = File.ReadAllBytes(path);
        Assert.Empty(copies.Copy(Find("well"), canReplace: false));

        File.WriteAllBytes(path, [1, 2, 3]);
        Assert.Equal([path], copies.Copy(Find("well"), canReplace: false));
        Assert.Equal([1, 2, 3], File.ReadAllBytes(path));

        Assert.Empty(copies.Copy(Find("well"), canReplace: true));
        Assert.Equal(good, File.ReadAllBytes(path));
    }

    /// <summary>A folder with the name of the picture cannot be replaced by a file.</summary>
    [Fact]
    public void ACopyThatFailsLeavesNothingBehind()
    {
        string folder = games.AddGame("First");
        string blocked = Path.Combine(folder, "src/data/pictures/well/well.png");
        Directory.CreateDirectory(blocked);

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(
            () => new PictureCopies(library, GameFolder.Open(folder)).Copy(Find("well"), canReplace: false));

        Assert.Contains("SHV3007", mistake.Message);
        Assert.Equal([Path.GetFullPath(blocked)], Directory.EnumerateFileSystemEntries(Path.GetDirectoryName(Path.GetFullPath(blocked))!));
    }

    [Fact]
    public void AnOldEngineIsExplained()
    {
        string folder = games.AddGame("First");
        File.Delete(Path.Combine(games.Folder, "schemas/picture-pieces.schema.json"));

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(
            () => new PictureCopies(library, GameFolder.Open(folder)).Copy(Find("well"), canReplace: false));

        Assert.Contains("has no picture-pieces.schema.json, so its engine is too old", mistake.Message);
        Assert.False(Directory.Exists(Path.Combine(folder, "src/data/pictures")));
    }

    [Fact]
    public void AWrongNameLeadsToTheNearestOnes()
    {
        Assert.Equal("wooden-fence", RealLibrary.Shelf.FindByName("Wooden fence")?.Name);
        Assert.Equal(["blue-house", "cartoon-round-house", "cartoon-tall-house", "red-house", "tall-house"], RealLibrary.Shelf.FindSimilarNames("house").Order());
        Assert.Equal("barrel", RealLibrary.Shelf.FindSimilarNames("barel")[0]);
        Assert.DoesNotContain("honey-badger", RealLibrary.Shelf.FindSimilarNames("honey-bager"));
        Assert.Empty(RealLibrary.Shelf.FindSimilarNames("spaceship"));
    }

    private static LibraryPicture Find(string name)
    {
        return RealLibrary.Shelf.FindByName(name)!;
    }

    private static void AssertNamesItsSchema(string path)
    {
        string way = JsonTextPatch.Find(File.ReadAllText(path), "$schema")!.Trim('"');
        Assert.True(File.Exists(Path.Combine(Path.GetDirectoryName(path)!, way)), $"{path} names {way}, which is not there.");
    }
}
