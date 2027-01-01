// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Walk.Results;

namespace Shvlchck.Walk.Tests;

public sealed class SmallPictureTests
{
    [Fact]
    public void EachSmallPixelIsTheAverageOfItsPlace()
    {
        Image picture = TestVisits.CreatePicture(8, 4, Color.Black);

        // Half of the 4 by 4 pixels at the left are white.
        TestVisits.Fill(picture, 0, 0, 4, 2, Color.White);
        Image small = SmallPicture.Shrink(picture, 2);

        Assert.Equal((2, 1), (small.Width, small.Height));
        Assert.Equal(0.5f, small.GetPixel(0, 0).Red, 0.01f);
        Assert.Equal(0f, small.GetPixel(1, 0).Red);
    }

    [Fact]
    public void ASmallPictureStaysAsItIs()
    {
        Image picture = new(100, 50);

        Assert.Same(picture, SmallPicture.Shrink(picture, 320));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(10, false)]
    public void OnlyAnAreaThatSomebodyCanSeeCounts(int size, bool isSame)
    {
        Image good = TestVisits.CreatePicture(100, 100, Color.Black);
        Image now = TestVisits.CreatePicture(100, 100, Color.Black);
        TestVisits.Fill(now, 20, 20, size, size, Color.White);

        Assert.Equal(isSame, SmallPicture.DescribeDifference(good, now) is null);
    }

    [Fact]
    public void ColorsThatAreAlmostTheSameCountAsTheSame()
    {
        Image good = TestVisits.CreatePicture(10, 10, new Color(0.5f, 0.5f, 0.5f));
        Image now = TestVisits.CreatePicture(10, 10, new Color(0.52f, 0.5f, 0.5f));

        Assert.Null(SmallPicture.DescribeDifference(good, now));
    }

    [Fact]
    public void AnotherSizeIsADifference()
    {
        Assert.Equal(
            "The picture is 5 by 4 pixels instead of 4 by 4.", SmallPicture.DescribeDifference(new Image(4, 4), new Image(5, 4)));
    }

    [Fact]
    public void AStackGivesItsPicturesBack()
    {
        Image black = TestVisits.CreatePicture(4, 2, Color.Black);
        Image white = TestVisits.CreatePicture(4, 2, Color.White);

        Image stack = SmallPicture.Stack([black, white]);

        Assert.Equal(4, stack.Height);
        Assert.Equal(black.Pixels, SmallPicture.TakeFrom(stack, 0, 2).Pixels);
        Assert.Equal(white.Pixels, SmallPicture.TakeFrom(stack, 1, 2).Pixels);
    }

    [Fact]
    public void WhatIsCoveredDoesNotCount()
    {
        CoveredPart bottom = new(0f, 0.5f, 1f, 1f);
        Image good = TestVisits.CreatePicture(10, 10, Color.Black);
        Image now = TestVisits.CreatePicture(10, 10, Color.Black);
        TestVisits.Fill(now, 0, 5, 10, 5, Color.White);

        Assert.NotNull(SmallPicture.DescribeDifference(good, now));
        Assert.Null(SmallPicture.DescribeDifference(SmallPicture.Cover(good, bottom), SmallPicture.Cover(now, bottom)));
    }
}
