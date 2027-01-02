// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CardViews.Tests;

/// <summary>Cards in rows that somebody scrolls through.</summary>
public sealed class CardGridTests
{
    private const int StepsPerSecond = 60;

    private static readonly CardGridSettings Settings = new() { Scale = 1f, ColumnWidth = 1.2f, RowHeight = 1.5f, SecondsBehind = 0.08f };

    /// <summary>10 wide gives 8 columns of 1.25, and 4.7 high shows 3 whole rows of 1.5625.</summary>
    private readonly CardGrid grid = new(Settings, StepsPerSecond);

    public CardGridTests()
    {
        grid.Arrange(new Vector3(1f, 0f, 2f), width: 10f, height: 4.7f, count: 50);
    }

    [Fact]
    public void TheColumnsFillTheWidth()
    {
        Assert.Equal((8, 7, 3, 4), (grid.Columns, grid.RowCount, grid.RowsInView, grid.LastFirstRow));
        Assert.Equal(1.25f, grid.ColumnWidth, 0.0001f);
        Assert.Equal(1.25f / 1.2f, grid.Scale, 0.0001f);
        Assert.Equal(1f - 4.375f, grid.GetPose(0).Position.X, 0.0001f);
        Assert.Equal(1f + 4.375f, grid.GetPose(7).Position.X, 0.0001f);

        // The first row begins at the upper edge of the area.
        Assert.Equal(2f - 2.35f, grid.GetPose(0).Position.Z - (grid.RowHeight / 2f), 0.0001f);
        Assert.Equal(grid.RowHeight, grid.GetPose(8).Position.Z - grid.GetPose(0).Position.Z, 0.0001f);
    }

    [Fact]
    public void AListHasOneColumnAndKeepsItsHeight()
    {
        CardGrid list = new(Settings with { MostColumns = 1 }, StepsPerSecond);
        list.Arrange(Vector3.Zero, width: 9f, height: 4.5f, count: 5);
        Assert.Equal((1, 5, 3, 1f), (list.Columns, list.RowCount, list.RowsInView, list.Scale));
        Assert.Equal(0f, list.GetPose(4).Position.X);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(23)]
    public void TheCardBelowTheMouseIsFoundWhereItIs(int index)
    {
        Assert.Equal(index, grid.Find(grid.GetPose(index).Position));
        grid.Scroll(2f);
        PlayToTheEnd();
        Assert.Equal(index + 16, grid.Find(grid.GetPose(index + 16).Position));
    }

    [Fact]
    public void OutsideOfTheAreaThereIsNoCard()
    {
        Assert.Null(grid.Find(new Vector3(6.1f, 0f, 2f)));
        Assert.Null(grid.Find(new Vector3(1f, 0f, -0.4f)));

        // The last row has only 2 cards.
        grid.TurnPage(2);
        PlayToTheEnd();
        Assert.Equal(49, grid.Find(grid.GetPose(49).Position));
        Assert.Null(grid.Find(grid.GetPose(49).Position + new Vector3(grid.ColumnWidth, 0f, 0f)));
    }

    /// <summary>Somebody who presses quickly goes on from where the cards will be, not from where they pass by.</summary>
    [Fact]
    public void TheRestingPlaceIsKnownWhileTheGridStillScrolls()
    {
        Assert.Equal(grid.GetPose(9), grid.GetRestingPose(9));
        grid.TurnPage(1);
        grid.Step();
        Pose resting = grid.GetRestingPose(24);
        Assert.NotEqual(resting, grid.GetPose(24));
        PlayToTheEnd();
        Assert.Equal(resting.Position.Z, grid.GetPose(24).Position.Z, 0.01f);
        Assert.Throws<ArgumentOutOfRangeException>(() => grid.GetRestingPose(50));
    }

    [Fact]
    public void ScrollingEndsAtTheFirstAndTheLastRow()
    {
        grid.Scroll(-3f);
        Assert.Equal(0, grid.FirstRow);
        grid.TurnPage(1);
        Assert.Equal(3, grid.FirstRow);
        grid.TurnPage(1);
        Assert.Equal(4, grid.FirstRow);
        Assert.True(grid.IsInView(49));
        Assert.False(grid.IsInView(31));
    }

    /// <summary>A touchpad gives small parts of a notch.</summary>
    [Fact]
    public void PartsOfARowAddUp()
    {
        int[] rows = [.. Enumerable.Range(0, 5).Select(_ =>
        {
            grid.Scroll(0.4f);
            return grid.FirstRow;
        })];
        Assert.Equal([0, 0, 1, 1, 2], rows);

        grid.Scroll(-0.5f);
        grid.Scroll(-0.5f);
        Assert.Equal(1, grid.FirstRow);
    }

    [Fact]
    public void ACardIsShownWithAsLittleWayAsPossible()
    {
        grid.Show(20);
        Assert.Equal(0, grid.FirstRow);
        grid.Show(24);
        Assert.Equal(1, grid.FirstRow);
        grid.Show(49);
        Assert.Equal(4, grid.FirstRow);
        grid.Show(25);
        Assert.Equal(3, grid.FirstRow);
    }

    [Fact]
    public void CardsGoSoftlyAndOnlyThoseInThePictureCount()
    {
        Assert.Equal((0, 32), (grid.FirstShown, grid.ShownCount));
        grid.Scroll(2f);
        float before = grid.GetPose(16).Position.Z;
        grid.Step();
        Assert.True(grid.IsMoving);
        Assert.InRange(grid.GetPose(16).Position.Z, grid.GetPose(0).Position.Z, before);
        Assert.Equal(before, grid.GetPose(16, blend: 0f).Position.Z, 0.0001f);

        PlayToTheEnd();
        Assert.False(grid.IsMoving);
        Assert.Equal((16, 32), (grid.FirstShown, grid.ShownCount));

        grid.TurnPage(5);
        PlayToTheEnd();
        Assert.Equal((32, 18), (grid.FirstShown, grid.ShownCount));
    }

    [Fact]
    public void CalmCardsJump()
    {
        grid.IsCalm = true;
        grid.Scroll(2f);
        grid.Step();
        Assert.False(grid.IsMoving);
        Assert.Equal(grid.GetPose(16, blend: 0f), grid.GetPose(16));
    }

    [Fact]
    public void InAnotherWindowTheFirstCardsStay()
    {
        grid.Scroll(2f);
        PlayToTheEnd();
        grid.Arrange(Vector3.Zero, width: 5f, height: 4.7f, count: 50);
        Assert.Equal((4, 4), (grid.Columns, grid.FirstRow));
        Assert.Equal(16, grid.FirstShown);
        Assert.False(grid.IsMoving);
    }

    [Fact]
    public void FewerCardsNeverLeaveAnEmptyPicture()
    {
        grid.TurnPage(5);
        grid.Arrange(Vector3.Zero, width: 10f, height: 4.7f, count: 3);
        Assert.Equal((0, 0, 3), (grid.FirstRow, grid.FirstShown, grid.ShownCount));
        grid.Arrange(Vector3.Zero, width: 10f, height: 4.7f, count: 0);
        Assert.Equal((0, 0), (grid.RowCount, grid.ShownCount));
        Assert.Null(grid.Find(Vector3.Zero));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => grid.GetPose(0));
    }

    [Fact]
    public void AStepMakesNoGarbage()
    {
        GarbageCheck.AssertMakesNone(() =>
        {
            grid.Arrange(Vector3.Zero, width: 10f, height: 4.7f, count: 50);
            grid.Scroll(0.3f);
            grid.Step();

            for (int index = grid.FirstShown; index < grid.FirstShown + grid.ShownCount; index++)
            {
                _ = grid.GetPose(index, 0.5f);
            }
        });
    }

    [Fact]
    public void SettingsInCodeHaveTheLimitsOfTheSchema()
    {
        SettingsLimits.AssertSameAsInAFile(Settings, settings => _ = new CardGrid(settings, StepsPerSecond));
    }

    private void PlayToTheEnd()
    {
        for (int step = 0; step < StepsPerSecond; step++)
        {
            grid.Step();
        }
    }
}
