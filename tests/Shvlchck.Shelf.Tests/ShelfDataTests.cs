// 261228_code
// 261228_documentation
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

    /// <summary>When the records in CartridgeFile.cs change, this fails and says how to save the schema again.</summary>
    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((CartridgeFile.Format.CreateSchema(), "editors/Shelf/src/schemas/cartridges.schema.json"));
    }

    [Fact]
    public void TheShelfHasTheEditorAndTheNewGame()
    {
        IReadOnlyList<Cartridge> cartridges = Cartridges.Cartridges;

        Assert.Equal(["SFXEDTR", "Starter"], cartridges.Select(cartridge => cartridge.Name));
        Assert.Equal([CartridgeAction.StartProgram, CartridgeAction.NewGame], cartridges.Select(cartridge => cartridge.Does));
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
}
