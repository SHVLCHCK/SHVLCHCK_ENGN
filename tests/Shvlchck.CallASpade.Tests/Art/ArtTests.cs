// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.CallASpade;
using Shvlchck.Games.CallASpade.Art;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CallASpade.Tests.Art;

/// <summary>The pictures come from code, so a change by hand would be lost the next time.</summary>
public sealed class ArtTests
{
    [Fact]
    public void ThePicturesMatchTheCodeThatDrawsThem()
    {
        using GameData data = GameData.Open(typeof(CallASpadeGame).Assembly);
        string?[] differences =
        [
            PictureComparison.DescribeDifference(Image.Load(data, "art/cards.png"), CardArt.Draw()),
            PictureComparison.DescribeDifference(Image.Load(data, "art/signs.png"), SignArt.Draw()),
        ];

        Assert.All(differences, difference => Assert.True(
            difference is null,
            $"{difference} Run this from the repository folder:\ndotnet run --project games/CallASpade/art -- games/CallASpade/src/data/art"));
    }

    /// <summary>The engine draws a picture with clear pixels in another way, without shadows.</summary>
    [Fact]
    public void TheCardsHaveNoClearPixels()
    {
        Image cards = CardArt.Draw();

        for (int y = 0; y < cards.Height; y++)
        {
            for (int x = 0; x < cards.Width; x++)
            {
                Assert.Equal(1f, cards.GetPixel(x, y).Alpha);
            }
        }
    }
}
