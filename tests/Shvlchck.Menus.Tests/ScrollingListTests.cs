// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Menus.Tests;

/// <summary>A list that can be longer than the screen.</summary>
public sealed class ScrollingListTests
{
    private static readonly ScrollingListStyle Style = new()
    {
        VisibleLines = 3,
        RowHeight = 40f,
        RowMargin = 10f,
        BarWidth = 10f,
        Text = new TextStyle { LineHeight = 30f, Color = Color.White },
        SelectedColor = Color.Black,
        SelectedRowColor = Color.White,
        BarColor = Color.White,
        BarThumbColor = Color.Black,
    };

    [Fact]
    public void TheMouseFindsTheLineBelowItAlsoInAScrolledList()
    {
        ScrollingList list = new(visibleLines: 3, count: 10);
        list.Select(5);

        int? line = list.FindLine(new Vector2(50f, 45f), width: 200f, Style);

        Assert.Equal(4, line);
        list.Select(line!.Value);
        Assert.Equal((4, 3), (list.Selected, list.FirstVisible));
    }

    [Fact]
    public void AClickOnTheBarJumpsAsFarDownTheList()
    {
        ScrollingList list = new(visibleLines: 3, count: 10);

        int? line = list.FindLine(new Vector2(195f, 90f), width: 200f, Style);

        Assert.Equal(7, line);
    }

    [Theory]
    [InlineData(-1f, 10f)]
    [InlineData(50f, -1f)]
    [InlineData(50f, 121f)]
    [InlineData(200f, 10f)]
    [InlineData(185f, 10f)]
    public void TheMouseBesideTheListFindsNothing(float x, float y)
    {
        ScrollingList list = new(visibleLines: 3, count: 10);

        Assert.Null(list.FindLine(new Vector2(x, y), width: 200f, Style));
    }

    [Fact]
    public void AShortListHasNoBarAndNoLineBelowItsLast()
    {
        ScrollingList list = new(visibleLines: 3, count: 1);

        Assert.Null(list.FindLine(new Vector2(50f, 45f), width: 200f, Style));
        Assert.Null(list.FindLine(new Vector2(195f, 10f), width: 200f, Style));
    }

    [Fact]
    public void ALineThatDoesNotExistCannotBeSelected()
    {
        ScrollingList list = new(visibleLines: 3, count: 2);

        Assert.Throws<ArgumentOutOfRangeException>(() => list.Select(2));
    }

    [Fact]
    public void AListThatFitsDoesNotScroll()
    {
        ScrollingList list = new(visibleLines: 5, count: 3);

        list.MoveBy(2);

        Assert.Equal((2, 0, 3, false, false), Look(list));
    }

    [Fact]
    public void ALongListScrollsOnlyAsFarAsTheSelectedLineNeeds()
    {
        ScrollingList list = new(visibleLines: 3, count: 10);

        list.MoveBy(2);
        Assert.Equal((2, 0, 3, false, true), Look(list));

        list.MoveBy(1);
        Assert.Equal((3, 1, 3, true, true), Look(list));

        list.MoveBy(-1);
        Assert.Equal((2, 1, 3, true, true), Look(list));

        list.MoveBy(-2);
        Assert.Equal((0, 0, 3, false, true), Look(list));
    }

    [Fact]
    public void PastTheLastLineComesTheFirstOneAgain()
    {
        ScrollingList list = new(visibleLines: 3, count: 7);

        list.MoveBy(-1);
        Assert.Equal((6, 4, 3, true, false), Look(list));

        list.MoveBy(1);
        Assert.Equal((0, 0, 3, false, true), Look(list));
    }

    [Fact]
    public void EveryLineOfALongListCanBeReachedAndIsShownWhenItIs()
    {
        ScrollingList list = new(visibleLines: 4, count: 30);

        for (int line = 0; line < list.Count; line++)
        {
            Assert.Equal(line, list.Selected);
            Assert.InRange(list.Selected, list.FirstVisible, list.FirstVisible + list.ShownCount - 1);
            list.MoveBy(1);
        }
    }

    [Fact]
    public void AListThatGetsShorterLeavesNoEmptyRoomBelow()
    {
        ScrollingList list = new(visibleLines: 3, count: 10);
        list.MoveBy(-1);

        list.SetCount(8);
        Assert.Equal((7, 5, 3, true, false), Look(list));

        list.SetCount(2);
        Assert.Equal((1, 0, 2, false, false), Look(list));
    }

    [Fact]
    public void AnEmptyListShowsNothingAndCanStillBeMoved()
    {
        ScrollingList list = new(visibleLines: 3);

        list.MoveBy(1);
        list.MoveBy(-1);

        Assert.Equal((0, 0, 0, false, false), Look(list));
    }

    private static (int Selected, int FirstVisible, int Shown, bool Above, bool Below) Look(ScrollingList list)
    {
        return (list.Selected, list.FirstVisible, list.ShownCount, list.HasMoreAbove, list.HasMoreBelow);
    }
}
