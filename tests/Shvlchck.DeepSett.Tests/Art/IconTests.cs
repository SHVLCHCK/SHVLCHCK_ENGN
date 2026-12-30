// 261228_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Art;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.DeepSett.Tests.Art;

/// <summary>The icon comes from code, so a change by hand would be lost the next time.</summary>
public sealed class IconTests
{
    [Fact]
    public void TheIconMatchesTheCodeThatDrawsIt()
    {
        using GameData data = GameData.Open(typeof(DeepSettGame).Assembly);
        string? difference = PictureComparison.DescribeDifference(Image.Load(data, "art/icon.png"), IconArt.Draw());

        Assert.True(
            difference is null,
            $"{difference} Run this from the repository folder:\ndotnet run --project games/prototypes/DeepSett/art -- games/prototypes/DeepSett");
    }

    [Fact]
    public void TheGameHasTheIcon()
    {
        using GameData data = GameData.Open(typeof(DeepSettGame).Assembly);

        Assert.Equal("art/icon.png", data.ReadGameFile().Icon);
    }
}
