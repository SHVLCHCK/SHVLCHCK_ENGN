// 261231_code
// 261231_documentation
using Shvlchck.Traps;
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.TileMaps;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests.Rooms;

/// <summary>What the files of the rooms say, also mirrored, and which mistakes in them are found.</summary>
public sealed class RoomFileTests : IDisposable
{
    private readonly TestGameFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void AMirroredRoomIsTheSameWithLeftAndRightChanged()
    {
        using GameData data = TestRoom.OpenGame();

        foreach (Room room in TestRoom.LoadTunnels(data).Rooms)
        {
            AssertIsMirrored(room, room.Mirror());
        }
    }

    [Fact]
    public void AMirroredRoomThatIsMirroredAgainIsTheFirstOne()
    {
        using GameData data = TestRoom.OpenGame();
        Room room = TestRoom.Load(data);
        Room twice = room.Mirror().Mirror();

        Assert.False(twice.IsMirrored);
        Assert.Equal((room.Start, room.Name), (twice.Start, twice.Name));
        Assert.Equal(room.Exits, twice.Exits);
        Assert.Equal(room.Torches, twice.Torches);
    }

    [Fact]
    public void TwoWaysGoThroughTheOuterExitsAndOneThroughTheMiddle()
    {
        using GameData data = TestRoom.OpenGame();
        Room room = TestRoom.Load(data);

        Assert.Equal([5], room.ChooseExits(1).Select(exit => exit.Left));
        Assert.Equal([1, 9], room.ChooseExits(2).Select(exit => exit.Left));
        Assert.Equal([1, 5, 9], room.ChooseExits(3).Select(exit => exit.Left));
        Assert.Empty(room.ChooseExits(0));
    }

    /// <summary>In the shapes, whatever can change is left out. An exit without a way stays a wall.</summary>
    [Fact]
    public void TheShapesLeaveOutWhatCanChange()
    {
        using GameData data = TestRoom.OpenGame();
        Room room = TestRoom.Load(data);

        TileMap shapes = room.CreateMapForShapes(ways: 2);

        TileMark wall = room.SoftWalls.First();
        Assert.Equal(TileShape.Solid, room.CreateMap().GetShape(wall.Column, wall.Row));
        Assert.Equal(TileShape.Empty, shapes.GetShape(wall.Column, wall.Row));
        Assert.Equal(TileShape.Empty, shapes.GetShape(1, 9));
        Assert.Equal(TileShape.Solid, shapes.GetShape(5, 9));
    }

    [Theory]
    [InlineData("treasure-vault", "\"kind\": \"treasure\"", "\"kind\": \"tresure\"", "There is no kind of room 'tresure'")]
    [InlineData("treasure-vault", "\"mark\": \"treasure\"", "\"mark\": \"lost\"", "needs 1 tiles with the mark 'treasure', but there are 0")]
    [InlineData("mole-den", "\"kind\": \"visitor\"", "\"kind\": \"lost\"", "needs 1 tiles with the mark 'lost'")]
    [InlineData("rope-chamber", "\"kind\": \"rest\"", "\"kind\": \"rest\", \"waves\": [\"fight/waves/level-1-rats.json\"]", "so remove 'waves'")]
    [InlineData("rope-chamber", "\"mark\": \"torch\"", "\"mark\": \"candle\"", "Nothing is known about the mark 'candle'")]
    [InlineData("rope-chamber", "\"######==######\"", "\"######==##==##\"", "places with the mark 'way'")]
    [InlineData("rope-chamber", "\"#......H.....#\"", "\"#......H..H..#\"", "There are 2 tiles with the mark 'heroine'")]
    [InlineData("rope-chamber", "\"#............#\",\n      \"#t..........t#\"", "\"#.....t......#\",\n      \"#t..........t#\"", "has no wall behind it")]
    public void AMistakeInARoomIsNamed(string room, string old, string changed, string expected)
    {
        folder.Change($"rooms/{room}.json", old, changed);
        using GameData data = folder.Open();

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => TestRoom.LoadTunnels(data));

        Assert.Contains($"rooms/{room}.json", exception.Message);
        Assert.Contains(expected, exception.Message);
    }

    [Fact]
    public void AMistakeInThePlanIsNamedWithItsFile()
    {
        folder.Change("tunnels.json", "{ \"rest\": 1 }", "{ \"nap\": 1 }");
        using GameData data = folder.Open();

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => TestRoom.LoadTunnels(data));

        Assert.Contains("tunnels.json", exception.Message);
        Assert.Contains("Level 1, row 5: There is no kind 'nap'", exception.Message);
    }

    private static void AssertIsMirrored(Room room, Room mirrored)
    {
        (TileMap map, TileMap other) = (room.CreateMap(), mirrored.CreateMap());
        Assert.True(mirrored.IsMirrored);
        Assert.Equal((map.Columns, map.Rows, map.Marks.Count), (other.Columns, other.Rows, other.Marks.Count));

        for (int column = 0; column < map.Columns; column++)
        {
            for (int row = 0; row < map.Rows; row++)
            {
                Assert.Equal(map.GetShape(column, row), other.GetShape(map.Columns - 1 - column, row));
            }
        }

        Assert.Equal(Flip(room.Start), mirrored.Start);
        Assert.Equal(room.Hearts.Select(Flip), mirrored.Hearts);
        Assert.Equal(room.SoftWalls.Select(wall => map.Columns - 1 - wall.Column).Order(), mirrored.SoftWalls.Select(wall => wall.Column).Order());
        Assert.Equal(room.Exits.Select(exit => Flip(exit.Threshold)).Reverse(), mirrored.Exits.Select(exit => exit.Threshold));

        foreach ((Torch torch, Torch flipped) in room.Torches.Zip(mirrored.Torches))
        {
            Assert.Equal((Flip(torch.Place), -torch.AwayFromWall.X), (flipped.Place, flipped.AwayFromWall.X));

            // The wall is behind it on the other side too.
            Vector2 wall = flipped.Place - (flipped.AwayFromWall / 2f);
            Assert.Equal(TileShape.Solid, other.GetShape((int)MathF.Floor(wall.X), (int)MathF.Floor(wall.Y)));
        }

        Vector2 Flip(Vector2 place)
        {
            return place with { X = map.Columns - place.X };
        }
    }
}
