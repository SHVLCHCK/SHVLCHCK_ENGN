// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Fights;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Traps.Tests;

public sealed class SoftWallsTests
{
    private const string Mark = "soft";

    [Fact]
    public void AWallBreaksAfterEnoughBlowsAndOpensTheMap()
    {
        TileMap map = CreateMap();
        SoftWalls walls = new(map, Mark, healthOfEach: 3);
        HitArea blow = CreateBlow(new Vector2(2.5f, 1.5f), Vector2.UnitY);

        Assert.False(walls.Strike(blow, damage: 2));
        Assert.Equal((TileShape.Solid, 0), (map.GetShape(2, 2), walls.BrokenCount));

        walls.BeginStep();
        Assert.True(walls.Strike(blow, damage: 1));

        Assert.Equal((TileShape.Empty, 1), (map.GetShape(2, 2), walls.BrokenCount));
        SoftWallHit hit = Assert.Single(walls.Hits.ToArray());
        Assert.Equal((0, true), (hit.Tile, hit.IsBroken));
        Assert.True(walls.IsBroken(0));
    }

    [Fact]
    public void ABlowInAnotherDirectionOrThroughAWallDoesNotCount()
    {
        SoftWalls walls = new(CreateMap(), Mark, healthOfEach: 1);

        walls.Strike(CreateBlow(new Vector2(2.5f, 1.5f), -Vector2.UnitY), damage: 1);
        walls.Strike(CreateBlow(new Vector2(2.5f, 1.2f), Vector2.UnitY, tiles: 0.5f), damage: 1);

        // The second tile is behind a solid one.
        walls.Strike(CreateBlow(new Vector2(4.5f, 1.5f), Vector2.UnitY, tiles: 3f), damage: 1);

        Assert.Equal(0, walls.BrokenCount);
        Assert.Equal(0, walls.Hits.Length);
    }

    [Fact]
    public void ABlowMakesNoGarbage()
    {
        SoftWalls walls = new(CreateMap(), Mark, healthOfEach: int.MaxValue);
        HitArea blow = CreateBlow(new Vector2(2.5f, 1.5f), Vector2.UnitY);

        GarbageCheck.AssertMakesNone(() =>
        {
            walls.BeginStep();
            walls.Strike(blow, damage: 1);
        });
    }

    private static HitArea CreateBlow(Vector2 place, Vector2 direction, float tiles = 1f)
    {
        return new HitArea(HitAreaShape.Slice, place, direction, tiles, 0f, 90f);
    }

    private static TileMap CreateMap()
    {
        TileShape[,] shapes = MapDrawing.ReadShapes(
        [
            "#######",
            "#...#.#",
            "#######",
            "#.....#",
            "#######",
        ]);
        return new TileMap(shapes, [new TileMark(Mark, 2, 2), new TileMark(Mark, 4, 3)]);
    }
}
