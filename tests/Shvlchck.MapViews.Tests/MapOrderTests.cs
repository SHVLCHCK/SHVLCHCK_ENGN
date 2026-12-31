// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.MapViews.Tests;

public sealed class MapOrderTests
{
    [Fact]
    public void WhoeverStandsLowerIsDrawnLater()
    {
        MapOrder order = new();
        order.AddFigure(1, frontEdge: 2.5f);
        order.Add(new Standing(StandingKind.Wall, 7), frontEdge: 4f);
        order.AddFigure(2, frontEdge: 1f);
        order.Add(new Standing(StandingKind.Thing, 9), frontEdge: 2.5f);
        order.Sort();

        Assert.Equal(
            [new Standing(StandingKind.Wall, 7), new(StandingKind.Thing, 9), new(StandingKind.Figure, 1), new(StandingKind.Figure, 2)],
            Enumerable.Range(0, order.Count).Select(index => order[index]));

        order.Clear();
        Assert.Equal(0, order.Count);
    }

    [Fact]
    public void TwoWhoAreEquallyFarAwayNeverChangePlaces()
    {
        MapOrder order = new();
        order.AddFigure(2, frontEdge: 1f);
        order.AddFigure(1, frontEdge: 1f);
        order.Sort();

        Assert.Equal((1, 2), (order[0].Number, order[1].Number));
    }

    [Fact]
    public void SortingMakesNoGarbage()
    {
        MapOrder order = new();
        GarbageCheck.AssertMakesNone(() =>
        {
            order.Clear();

            for (int number = 0; number < 100; number++)
            {
                order.AddFigure(number, number * 37 % 11);
            }

            order.Sort();
        });
    }

    [Fact]
    public void TheTilesInViewAreThoseThatThePictureTouches()
    {
        Camera view = new() { ViewHeight = 4f, Target = new System.Numerics.Vector3(5.5f, 5f, 0f) };
        Assert.Equal(new TileRange(1, 9, 3, 6), TilesInView.Find(view, new ScreenSize(200, 100)));
    }
}
