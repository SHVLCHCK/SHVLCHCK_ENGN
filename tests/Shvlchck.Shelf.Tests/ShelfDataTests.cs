// 270101_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Editors.Shelf;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Shelf.Tests;

public sealed class ShelfDataTests
{
    private static readonly string Repository = SavedSchema.FindRepository();

    private static CartridgeFile Cartridges
    {
        get
        {
            using GameData data = GameData.OpenFolder(Path.Combine(Repository, "editors/Shelf/src/data"));
            return data.Read(CartridgeFile.FileName, CartridgeFile.Format);
        }
    }

    /// <summary>When the records of a data file change, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (CartridgeFile.Format.CreateSchema(), "editors/Shelf/src/schemas/cartridges.schema.json"),
            (CaseFile.Format.CreateSchema(), "editors/Shelf/src/schemas/case.schema.json"));
    }

    [Fact]
    public void TheShelfHasTheEditorsTheNewGameAndCommonGround()
    {
        IReadOnlyList<Cartridge> cartridges = Cartridges.Cartridges;

        Assert.Equal(["SFXEDTR", "IMGEDTR", "Starter", "Common Ground"], cartridges.Select(cartridge => cartridge.Name));
        Assert.Equal(
            [CartridgeAction.StartProgram, CartridgeAction.StartProgram, CartridgeAction.NewGame, CartridgeAction.StartProgram],
            cartridges.Select(cartridge => cartridge.Does));
    }

    [Fact]
    public void EveryProgramOfACartridgeExists()
    {
        Assert.All(
            Cartridges.Cartridges.Where(cartridge => cartridge.Does == CartridgeAction.StartProgram),
            cartridge => Assert.NotEmpty(Directory.GetFiles(Path.Combine(Repository, cartridge.Program!), "*.csproj")));
    }

    /// <summary>The build copies the pictures next to the program, where the shelf looks for them.</summary>
    [Fact]
    public void EveryPictureIsCopiedNextToTheProgram()
    {
        Assert.All(Cartridges.Cartridges, cartridge =>
        {
            string path = Path.Combine(AppContext.BaseDirectory, "cartridges", cartridge.Picture);
            Assert.True(File.Exists(path), $"The build did not copy {cartridge.Picture}. Check Shelf.csproj.");
            Image picture = Image.FromPng(File.ReadAllBytes(path), cartridge.Picture);
            Assert.Equal((346, 461), (picture.Width, picture.Height));
        });
    }

    [Fact]
    public void EveryPictureOfTheWoodIsCopiedNextToTheProgram()
    {
        string copied = Path.Combine(AppContext.BaseDirectory, "wood");
        string[] names = [.. Directory.GetFiles(copied, "*.png").Select(path => Path.GetFileNameWithoutExtension(path)!)];

        Assert.Equal(WoodPictures.Names.Order(), names.Order());
    }

    /// <summary>The boards and posts are painted pixel for pixel, so a picture of another height would be cut or repeated.</summary>
    [Fact]
    public void TheWoodHasTheSizesOfTheCase()
    {
        using GameData data = GameData.OpenFolder(Path.Combine(Repository, "editors/Shelf/src/data"));
        CaseFile look = data.Read(CaseFile.FileName, CaseFile.Format);
        float post = look.Frame.UprightWidth;

        Assert.Equal(look.Boards.Height, ReadWood("board-1").Height);
        Assert.Equal(look.Boards.Height, ReadWood("board-2").Height);
        Assert.Equal(look.Frame.RailHeight, ReadWood("rail").Height);
        Assert.Equal(post, ReadWood("upright-left").Width);
        Assert.Equal(post, ReadWood("upright-right").Width);
        Assert.All(["end-1", "end-2"], name => AssertSize(post, look.Boards.Height - look.Boards.TopDepth, ReadWood(name)));
        Assert.All(["end-3", "end-4"], name => AssertSize(post, look.Frame.RailHeight, ReadWood(name)));
        AssertSize(look.Cartridges.WallShadow.Width, look.Cartridges.WallShadow.Height, ReadWood("cartridge-shadow"));
        AssertSize(look.Cartridges.FootShadow.Width, look.Cartridges.FootShadow.Height, ReadWood("foot-shadow"));
    }

    [Fact]
    public void TheEngineFolderIsFoundFromAFolderInIt()
    {
        Assert.Equal(
            Path.TrimEndingDirectorySeparator(Repository),
            ShelfServices.FindEngineFolder(Path.Combine(Repository, "editors", "Shelf", "src")));
    }

    [Fact]
    public void AFolderWithoutTheEngineSaysWhatToDo()
    {
        using TemporaryFolder folder = new();

        InvalidOperationException error =
            Assert.Throws<InvalidOperationException>(() => ShelfServices.FindEngineFolder(folder.FullPath));

        Assert.Contains("start/MacOS/Shelf.command", error.Message);
    }

    private static void AssertSize(float width, float height, Image picture)
    {
        Assert.Equal((width, height), (picture.Width, picture.Height));
    }

    private static Image ReadWood(string name)
    {
        return Image.FromPng(File.ReadAllBytes(Path.Combine(Repository, "editors/Shelf/img/wood", $"{name}.png")), name);
    }
}
