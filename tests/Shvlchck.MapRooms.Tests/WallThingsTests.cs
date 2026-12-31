// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.TileMaps;

namespace Shvlchck.MapRooms.Tests;

/// <summary>Things that only make a room look lived in stand and hang at its walls.</summary>
public sealed class WallThingsTests
{
    private static readonly HashSet<(int Column, int Row)> None = [];

    /// <summary>Two tiles are free beside each other, so the wide thing fits there and nowhere else.</summary>
    [Fact]
    public void AWideThingNeedsAllItsTiles()
    {
        TileShape[,] shapes = new TileShape[7, 3];

        for (int column = 0; column < 7; column++)
        {
            shapes[column, 2] = TileShape.Solid;
        }

        WallThing shelf = new() { Model = "shelf", At = WallThingPlace.BackWall, TilesWide = 2, Share = 1f };

        IReadOnlyList<PlacedWallThing> placed = WallThings.Place(
            new TileMap(shapes), new HashSet<(int, int)>(), new HashSet<(int, int)> { (0, 2), (1, 2), (4, 2), (5, 2), (6, 2) }, [shelf], chance: 1);

        PlacedWallThing only = Assert.Single(placed);
        Assert.Equal((new Vector2(3f, 2f), false), (only.Place, only.IsOnWall));
    }

    /// <summary>The row in front of the wall is open, and the one behind it is a wall too, so both kinds fit.</summary>
    [Fact]
    public void AThingAtAWallTouchesTheGroundAndOneOnAWallStandsInItsMiddle()
    {
        WallThing barrel = new() { Model = "barrel", At = WallThingPlace.BackWall, Share = 1f };
        WallThing pot = new() { Model = "pot", At = WallThingPlace.WallTop, Share = 1f };

        IReadOnlyList<PlacedWallThing> placed = WallThings.Place(CreateMapWithBackWall(columns: 1), None, None, [barrel, pot], chance: 1);

        Assert.Equal([("barrel", new Vector2(0.5f, 2f), false), ("pot", new Vector2(0.5f, 2.5f), true)], placed.Select(thing => (thing.Thing.Model, thing.Place, thing.IsOnWall)));
    }

    [Fact]
    public void OnAPillarIsOnlyWhatBelongsThere()
    {
        WallThing barrel = new() { Model = "barrel", At = WallThingPlace.BackWall, Share = 1f };
        WallThing shield = new() { Model = "shield", At = WallThingPlace.Pillar, Share = 1f };

        IReadOnlyList<PlacedWallThing> placed = WallThings.Place(
            CreateMapWithBackWall(columns: 2), new HashSet<(int, int)> { (1, 2) }, None, [barrel, shield], chance: 1);

        Assert.Equal([("barrel", 0), ("shield", 1)], placed.Select(thing => (thing.Thing.Model, thing.FirstColumn)));
    }

    [Fact]
    public void TheNumberChoosesThePlacesAndTheShareSaysHowMany()
    {
        const int Columns = 200;
        TileMap map = CreateMapWithBackWall(Columns);
        WallThing barrel = new() { Model = "barrel", At = WallThingPlace.BackWall, Share = 0.25f };

        IReadOnlyList<PlacedWallThing> first = WallThings.Place(map, None, None, [barrel], chance: 1);

        Assert.Equal(first, WallThings.Place(map, None, None, [barrel], chance: 1));
        Assert.NotEqual(first, WallThings.Place(map, None, None, [barrel], chance: 2));
        Assert.InRange(first.Count, Columns * 0.15, Columns * 0.35);
    }

    private static TileMap CreateMapWithBackWall(int columns)
    {
        TileShape[,] shapes = new TileShape[columns, 3];

        for (int column = 0; column < columns; column++)
        {
            shapes[column, 2] = TileShape.Solid;
        }

        return new TileMap(shapes);
    }
}
