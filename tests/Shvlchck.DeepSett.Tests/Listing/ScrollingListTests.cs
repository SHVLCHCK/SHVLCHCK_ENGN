// 261226_code
// 261226_documentation
using Shvlchck.Games.DeepSett.Listing;

namespace Shvlchck.DeepSett.Tests.Listing;

/// <summary>A list that can be longer than the screen.</summary>
public sealed class ScrollingListTests
{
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
