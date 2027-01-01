// 270101_code
// 270101_documentation
using Shvlchck.Editors.IMGEDTR.Art;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.IMGEDTR.Tests;

/// <summary>The cartridge and the icon are drawn by code, so their files must be what the code draws now.</summary>
public sealed class CartridgeTests
{
    private const string DrawAgain = "Run 'dotnet run -c Release --project editors/IMGEDTR/art -- . --cartridge' to draw it again.";

    private static readonly string Repository = SavedSchema.FindRepository();

    [Fact]
    public void TheCartridgeIsAsDrawn()
    {
        AssertIsAsDrawn("editors/IMGEDTR/img/IMGEDTR-Cartridge.png", CartridgeArt.Draw(Repository));
    }

    [Fact]
    public void TheIconIsAsDrawn()
    {
        AssertIsAsDrawn("editors/IMGEDTR/src/data/art/icon.png", IconArt.Draw());
    }

    private static void AssertIsAsDrawn(string file, Image drawn)
    {
        Image saved = Image.FromPng(File.ReadAllBytes(Path.Combine(Repository, file)), file);
        string? difference = PictureComparison.DescribeDifference(saved, drawn);

        Assert.True(difference is null, $"{file}: {difference} {DrawAgain}");
    }
}
