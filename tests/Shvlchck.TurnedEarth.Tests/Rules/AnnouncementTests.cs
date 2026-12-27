// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.TurnedEarth.Tests.Rules;

public sealed class AnnouncementTests
{
    private const int Steps = 3;

    private static readonly GridArea From = new(new GridPlace(5, 5), Size: 2);

    [Theory]
    [InlineData("Right", 7, 5, 9, 6)]
    [InlineData("Left", 2, 5, 4, 6)]
    [InlineData("Up", 5, 7, 6, 9)]
    [InlineData("Down", 5, 2, 6, 4)]
    public void AChargeHasTheTilesInFrontOfItInEveryDirection(string direction, int firstColumn, int firstRow, int lastColumn, int lastRow)
    {
        Announcement charge = new(AnnouncedDeed.Charge, Round: 2, From, Enum.Parse<GridDirection>(direction), Steps);
        GridPlace[] tiles = [.. Enumerable.Range(0, charge.TileCount).Select(charge.GetTile)];

        Assert.Equal(ListRectangle(firstColumn, firstRow, lastColumn, lastRow).ToHashSet(), tiles.ToHashSet());
        Assert.Equal(Steps * 2, tiles.Length);
        AssertContainsExactly(tiles, charge);

        // The first two are those that the badger gets to first.
        Assert.All(tiles[..2], tile => Assert.NotNull(From.FindSideOf(new GridArea(tile, Size: 1))));
        Assert.All(tiles[^2..], tile => Assert.True(charge.EndsAt.Contains(tile)));
    }

    [Fact]
    public void ABurstHasItsFourTilesAndNothingHasNone()
    {
        Announcement burst = new(AnnouncedDeed.Burst, Round: 2, From, Direction: default, Steps: 0);

        AssertContainsExactly([.. ListRectangle(5, 5, 6, 6)], burst);
        Assert.Equal(From, burst.EndsAt);
        AssertContainsExactly([], Announcement.Nothing);
    }

    [Fact]
    public void TheSameDeedInTheSamePlaceIsTheSameInAnyRoundAndHoweverFar()
    {
        Announcement charge = new(AnnouncedDeed.Charge, Round: 2, From, GridDirection.Up, Steps);

        Assert.True(charge.IsSameDeedAs(charge with { Round = 5, Steps = 1 }));
        Assert.False(charge.IsSameDeedAs(charge with { Direction = GridDirection.Down }));
        Assert.False(charge.IsSameDeedAs(charge with { From = From.Next(GridDirection.Up) }));
        Assert.False(charge.IsSameDeedAs(charge with { Deed = AnnouncedDeed.Burst }));
    }

    /// <summary>Asks about every tile around, also for somebody who is two tiles wide.</summary>
    private static void AssertContainsExactly(GridPlace[] tiles, Announcement announcement)
    {
        foreach (GridPlace tile in ListRectangle(0, 0, 12, 12))
        {
            GridArea large = new(tile, Size: 2);
            Assert.Equal(tiles.Contains(tile), announcement.Contains(tile));
            Assert.Equal(tiles.Any(large.Contains), announcement.Touches(large));
        }
    }

    private static IEnumerable<GridPlace> ListRectangle(int firstColumn, int firstRow, int lastColumn, int lastRow)
    {
        return from column in Enumerable.Range(firstColumn, lastColumn - firstColumn + 1)
               from row in Enumerable.Range(firstRow, lastRow - firstRow + 1)
               select new GridPlace(column, row);
    }
}
