// 270101_code
// 270101_documentation
using Shvlchck.CartoonArt;
using Shvlchck.Core;
using Shvlchck.PictureLibrary.Drawing;

namespace Shvlchck.PictureLibrary.Tests;

public sealed class LibraryWriterTests
{
    [Fact]
    public void AnUnknownPictureIsNamedBeforeAnythingIsDrawn()
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => LibraryWriter.Save(RealLibrary.Engine, ["no-such-tree"]));

        Assert.Equal(LibraryPictures.ErrorCode, exception.Code);
        Assert.Contains("There is no picture 'no-such-tree'", exception.Message);
    }

    [Fact]
    public void AFigureCannotWearWhatItDoesNotHave()
    {
        using GameData recipe = GameData.OpenFolder(Path.Combine(RealLibrary.Folder, LibraryPictures.GetPath("cartoon-clod", LibraryPictures.RecipeFolder)));
        CartoonColorsFile colors = recipe.Read(CartoonColorsFile.FileName, CartoonColorsFile.Format);
        CartoonFigureFile figure = recipe.Read("figure.json", CartoonFigureFile.Format);

        Assert.Contains("has 'crown'", Assert.Throws<ShvlchckException>(() => StandingFigure.Draw(figure, colors, ["crown"])).Message);
    }

    [Fact]
    public void OnlyMethodsThatExistDraw()
    {
        Assert.Contains("No method draws 'cartoon-palace'", Assert.Throws<ShvlchckException>(() => Cartoons.DrawByCode("cartoon-palace")).Message);
    }
}
