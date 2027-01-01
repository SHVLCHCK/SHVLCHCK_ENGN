// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary.Drawing;
using Shvlchck.PictureLibrary.Pages;

namespace Shvlchck.PictureLibrary.Tests;

public sealed class ImagesTests
{
    private static readonly Color Red = new(1f, 0f, 0f, 1f);

    [Fact]
    public void ASinglePictureStaysAsItIs()
    {
        (Image sheet, IReadOnlyList<ImageArea> areas) = Images.Lay([Fill(30, 20)]);

        Assert.Equal((30, 20), (sheet.Width, sheet.Height));
        Assert.Equal(new ImageArea(0, 0, 30, 20), Assert.Single(areas));
    }

    [Fact]
    public void AFullRowIsFollowedByAnotherOne()
    {
        (Image sheet, IReadOnlyList<ImageArea> areas) = Images.Lay([Fill(30, 20), Fill(30, 10), Fill(30, 10)], width: 70);

        Assert.Equal([new ImageArea(0, 0, 30, 20), new ImageArea(34, 0, 30, 10), new ImageArea(0, 24, 30, 10)], areas);
        Assert.Equal((64, 34), (sheet.Width, sheet.Height));
        Assert.Equal(Red, sheet.GetPixel(34, 9));
        Assert.Equal(0f, sheet.GetPixel(31, 0).Alpha);
    }

    /// <summary>A game that makes a picture larger mixes it with what is beside it, and a wrong color would show there.</summary>
    [Fact]
    public void TheColorOfWhatIsEmptyStays()
    {
        Color hidden = Red with { Alpha = 0f };
        Image picture = Fill(2, 1);
        picture.SetPixel(1, 0, hidden);

        Assert.Equal(hidden, Images.Lay([picture, Fill(2, 1)]).Sheet.GetPixel(1, 0));
    }

    /// <summary>A smaller copy of a sheet mixes what is beside each other, so around each picture there has to be more of its own edge.</summary>
    [Fact]
    public void TheEdgeOfASmoothPictureThatJoinsOthersGoesOnAroundIt()
    {
        Color green = new(0f, 1f, 0f, 1f);
        Image other = new(20, 20);

        for (int index = 0; index < 400; index++)
        {
            other.SetPixel(index % 20, index / 20, green);
        }

        (Image sheet, IReadOnlyList<ImageArea> areas) = Images.LaySmooth([Fill(30, 20), other], joinOthers: true);

        Assert.Equal([new ImageArea(8, 8, 30, 20), new ImageArea(54, 8, 20, 20)], areas);
        Assert.Equal((82, 36), (sheet.Width, sheet.Height));
        Assert.Equal([Red, Red, green, green], new[] { (0, 0), (45, 35), (46, 0), (81, 35) }.Select(place => sheet.GetPixel(place.Item1, place.Item2)));
        Assert.Equal(0f, Images.LaySmooth([Fill(30, 20)], joinOthers: false).Sheet.GetPixel(0, 0).Alpha);
    }

    [Fact]
    public void PatternsThatAreSetApartHaveTheirOwnEdgeBetweenThem()
    {
        Color green = new(0f, 1f, 0f, 1f);
        Image patterns = Fill(20, 1);

        for (int x = 10; x < 20; x++)
        {
            patterns.SetPixel(x, 0, green);
        }

        Image apart = Images.SetApart(patterns, columns: 2);

        Assert.Equal(36, apart.Width);
        Assert.Equal([Red, Red, green, green], new[] { 0, 17, 18, 35 }.Select(x => apart.GetPixel(x, 0)));
    }

    [Fact]
    public void APictureThatIsPartlySeeThroughIsMixedWithWhatItCovers()
    {
        Image below = Fill(1, 1);
        Image shadow = new(1, 1);
        shadow.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.5f));

        Images.Cover(below, shadow, 0, 0);

        Color mixed = below.GetPixel(0, 0);
        Assert.Equal(1f, mixed.Alpha, tolerance: 0.01f);
        Assert.Equal(0.5f, mixed.Red, tolerance: 0.01f);
    }

    [Fact]
    public void TrimmingTakesAwayWhatIsEmpty()
    {
        Image image = new(10, 10);
        image.SetPixel(3, 4, Red);
        image.SetPixel(5, 8, Red);

        Image trimmed = Images.Trim(image);

        Assert.Equal((3, 5), (trimmed.Width, trimmed.Height));
        Assert.Equal(Red, trimmed.GetPixel(0, 0));
    }

    [Fact]
    public void ASmallerPictureMixesOnlyWhatCanBeSeen()
    {
        Image image = new(2, 2);
        image.SetPixel(0, 0, Red);

        Color mixed = Images.Shrink(image, 2).GetPixel(0, 0);

        Assert.Equal(Red, mixed with { Alpha = 1f });
        Assert.Equal(0.25f, mixed.Alpha, tolerance: 0.01f);
    }

    [Theory]
    [InlineData(20, PictureStyle.PixelArt, 80)]
    [InlineData(70, PictureStyle.PixelArt, 140)]
    [InlineData(70, PictureStyle.Cartoon, 70)]
    [InlineData(200, PictureStyle.Cartoon, 200)]
    [InlineData(500, PictureStyle.PixelArt, 167)]
    public void SmallImagesFitOnThePage(int width, PictureStyle style, int expected)
    {
        Assert.Equal(expected, PreviewImage.Create(Fill(width, 10), style).Width);
    }

    private static Image Fill(int width, int height)
    {
        Image image = new(width, height);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                image.SetPixel(x, y, Red);
            }
        }

        return image;
    }
}
