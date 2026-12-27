// 261226_code
// 261226_documentation
using Shvlchck.DeepSett.Tests.Fighting;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Drawing;
using Shvlchck.Games.DeepSett.Traveling;
using Shvlchck.TileMaps;

namespace Shvlchck.DeepSett.Tests.Drawing;

public sealed class GroundLayoutTests
{
    private static readonly TileQuarter UpperRight = new(IsRight: true, IsUpper: true);

    [Theory]
    [InlineData(true, true, true, nameof(QuarterCase.Inside))]
    [InlineData(true, true, false, nameof(QuarterCase.InnerCorner))]
    [InlineData(true, false, true, nameof(QuarterCase.LevelEdge))]
    [InlineData(false, true, true, nameof(QuarterCase.UprightEdge))]
    [InlineData(false, false, true, nameof(QuarterCase.OuterCorner))]
    public void TheNeighborsOfAQuarterDecideItsEdges(bool goesOnAtSide, bool goesOnAtEnd, bool goesOnAtCorner, string expected)
    {
        Assert.Equal(expected, TileQuarter.FindCase(goesOnAtSide, goesOnAtEnd, goesOnAtCorner).ToString());
    }

    [Fact]
    public void WaterEndsAtGroundAndGoesOnBelowAWall()
    {
        GroundLayout layout = CreateLayout(
            "S....",
            ".~~#.",
            ".~~..");

        // The tile at the lower left of the water, and the one below the wall's left neighbor.
        Assert.Equal(QuarterCase.Inside, layout.FindCaseOfGround("water", 1, 0, UpperRight));
        Assert.Equal(QuarterCase.UprightEdge, layout.FindCaseOfGround("water", 1, 1, new TileQuarter(IsRight: false, IsUpper: false)));
        Assert.Equal(QuarterCase.OuterCorner, layout.FindCaseOfGround("water", 1, 1, new TileQuarter(IsRight: false, IsUpper: true)));
        Assert.Equal(QuarterCase.LevelEdge, layout.FindCaseOfGround("water", 2, 1, UpperRight));

        // Below the area everything is wall, so the water has no edge there.
        Assert.Equal(QuarterCase.UprightEdge, layout.FindCaseOfGround("water", 1, 0, new TileQuarter(IsRight: false, IsUpper: false)));
    }

    [Fact]
    public void OutsideOfTheAreaEverythingIsWall()
    {
        GroundLayout layout = CreateLayout("#S");

        Assert.Equal((true, false, true), (layout.IsWall(0, 0), layout.IsWall(1, 0), layout.IsWall(2, 0)));
        Assert.Equal(QuarterCase.LevelEdge, layout.FindCaseOfWall(1, 1, new TileQuarter(IsRight: false, IsUpper: false)));
    }

    /// <summary>A wall below the lowest row would be drawn over it and hide an exit there.</summary>
    [Fact]
    public void BehindAnExitAtTheEdgeIsNoWallAndThePathGoesOn()
    {
        TileMark[] marks = [new("path", 1, 1), new("path", 1, 2), new("way-out", 1, 0), new("start", 2, 2)];
        TileShape[,] shapes = new TileShape[3, 3];
        (shapes[0, 0], shapes[2, 0]) = (TileShape.Solid, TileShape.Solid);
        Area area = new("Test", "forest", new TileMap(shapes, marks), new(2.5f, 2f))
        {
            Exits = new Dictionary<string, AreaExit> { ["way-out"] = new() { LeadsTo = "areas/other.json", Place = "start" } },
        };
        GroundLayout layout = new(area, ["path"]);

        Assert.Equal((true, false, true), (layout.IsWall(0, -1), layout.IsWall(1, -1), layout.IsWall(2, -1)));
        Assert.Equal("path", layout.GetGround(1, 0));
        Assert.Equal(QuarterCase.Inside, layout.FindCaseOfGround("path", 1, 0, new TileQuarter(IsRight: false, IsUpper: false)));
    }

    /// <summary>A tile has one mark, so the ground below an enemy comes from its neighbors. Soft ground never does, or nobody could dig there.</summary>
    [Fact]
    public void WhatStandsBetweenTheSameGroundStandsOnIt()
    {
        string[] rows = ["S......", ".:r:...", "...:.~.", ",b,..t.", ".....~."];
        Dictionary<char, string> marks = new() { [':'] = "path", ['~'] = "water", [','] = "soft-ground", ['r'] = "rat", ['b'] = "boar", ['t'] = "toad", ['S'] = "start" };
        TileShape[,] shapes = new TileShape[7, 5];
        TileMark[] tiles = [.. from row in Enumerable.Range(0, 5)
            from column in Enumerable.Range(0, 7)
            where marks.ContainsKey(rows[4 - row][column])
            select new TileMark(marks[rows[4 - row][column]], column, row)];
        GroundLayout layout = new(new Area("Test", "forest", new TileMap(shapes, tiles), new(0.5f, 4f)), ["path", "water", "soft-ground"]);

        Assert.Equal(("path", null, "water"), (layout.GetGround(2, 3), layout.GetGround(1, 1), layout.GetGround(5, 1)));
        Assert.Equal((null, null), (layout.GetGround(0, 4), layout.GetGround(-1, 3)));
    }

    private static GroundLayout CreateLayout(params string[] rows)
    {
        return new GroundLayout(Arena.Draw(rows), ["water"]);
    }
}
