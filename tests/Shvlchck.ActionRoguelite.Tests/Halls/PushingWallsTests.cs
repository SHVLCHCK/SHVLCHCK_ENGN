// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Games.ActionRoguelite.Halls;
using Shvlchck.TileMaps;

namespace Shvlchck.ActionRoguelite.Tests.Halls;

/// <summary>The walls alone, in a plain room of 16 by 6 tiles.</summary>
public sealed class PushingWallsTests
{
    private const float SecondsPerStep = 1f / 60f;

    private static readonly PushingWallSettings Settings = new() { WarnSeconds = 0.5f, Tiles = 3, TilesPerSecond = 2f, StaysSeconds = 1f, TilesPerSecondBack = 3f };

    [Fact]
    public void AWallWarnsComesStaysAndGoesBack()
    {
        PushingWalls walls = new(Settings, CreateMap(), SecondsPerStep);
        Assert.True(walls.Begin(walls.Left));
        Assert.False(walls.Begin(walls.Left));

        Dictionary<PushingWallPhase, float> seconds = [];

        for (int step = 0; step < 600; step++)
        {
            seconds[walls.Left.Phase] = seconds.GetValueOrDefault(walls.Left.Phase) + SecondsPerStep;
            Assert.True(walls.Left.Phase != PushingWallPhase.Warns || walls.Left.Front == 0f, "A wall moved while it still warned.");
            walls.Step();
            walls.Settle(hasRoom: true);
        }

        Assert.Equal(0.5f, seconds[PushingWallPhase.Warns], 0.05f);
        Assert.Equal(1.5f, seconds[PushingWallPhase.Comes], 0.05f);
        Assert.Equal(1f, seconds[PushingWallPhase.Stays], 0.05f);
        Assert.Equal(1f, seconds[PushingWallPhase.GoesBack], 0.05f);
        Assert.Equal((0f, PushingWallPhase.Rests), (walls.Right.Front, walls.Right.Phase));
        Assert.Equal((0f, PushingWallPhase.Rests), (walls.Left.Front, walls.Left.Phase));
    }

    [Fact]
    public void TheMapClosesOnlyWhatAWallCoversAndOpensItAgain()
    {
        TileMap map = CreateMap();
        PushingWalls walls = new(Settings, map, SecondsPerStep);
        walls.Begin(walls.Right);

        for (int step = 0; step < 600; step++)
        {
            walls.Step();
            walls.Settle(hasRoom: true);
            int covered = (int)MathF.Floor(walls.Right.Front);

            for (int column = 1; column < map.Columns - 1; column++)
            {
                TileShape expected = column >= map.Columns - 1 - covered ? TileShape.Solid : TileShape.Empty;
                Assert.Equal(expected, map.GetShape(column, 3));
            }
        }
    }

    [Fact]
    public void WhoeverIsInTheWayIsPushedInFrontOfTheWall()
    {
        PushingWalls walls = new(Settings, CreateMap(), SecondsPerStep);
        walls.Begin(walls.Left);
        walls.Begin(walls.Right);
        float left = 1.4f;
        float right = 14.6f;

        for (int step = 0; step < 120; step++)
        {
            walls.Step();
            left += walls.FindPush(left, 0.3f);
            right += walls.FindPush(right, 0.3f);
            walls.Settle(hasRoom: true);
            Assert.True(left - 0.3f >= walls.LeftEdge && right + 0.3f <= walls.RightEdge);
        }

        Assert.InRange(left, 4.3f, 4.34f);
        Assert.InRange(right, 11.66f, 11.7f);
        Assert.Equal(0f, walls.FindPush(8f, 0.3f));
    }

    [Fact]
    public void AWallWaitsWhileSomebodyHasNoRoom()
    {
        PushingWalls walls = new(Settings, CreateMap(), SecondsPerStep);
        walls.Begin(walls.Left);

        for (int step = 0; step < 300; step++)
        {
            walls.Step();
            walls.Settle(hasRoom: walls.Left.Front < 1f);
        }

        Assert.InRange(walls.Left.Front, 0.9f, 1f);
    }

    [Fact]
    public void NobodySeesThroughAWall()
    {
        PushingWalls walls = new(Settings, CreateMap(), SecondsPerStep);
        Assert.True(walls.IsLineFree(new Vector2(1.2f, 2f), new Vector2(9f, 2f)));
        walls.Begin(walls.Left);

        for (int step = 0; step < 50; step++)
        {
            walls.Step();
            walls.Settle(hasRoom: true);
        }

        Assert.InRange(walls.LeftEdge, 1.3f, 1.9f);
        Assert.False(walls.IsLineFree(new Vector2(1.2f, 2f), new Vector2(9f, 2f)));
    }

    [Fact]
    public void AFightThatEndsSendsTheWallsBack()
    {
        PushingWalls walls = new(Settings, CreateMap(), SecondsPerStep);
        walls.Begin(walls.Left);

        for (int step = 0; step < 90; step++)
        {
            walls.Step();
            walls.Settle(hasRoom: true);
        }

        walls.GoBack();
        Assert.Equal((PushingWallPhase.GoesBack, PushingWallPhase.Rests), (walls.Left.Phase, walls.Right.Phase));
    }

    [Fact]
    public void ARoomThatDoesNotFitIsNamed()
    {
        Assert.Null(PushingWalls.FindMistake(CreateMap(), 3));
        Assert.Contains("columns", PushingWalls.FindMistake(CreateMap(), 7));
        Assert.Contains("column 4 and row 2", PushingWalls.FindMistake(CreateMap((4, 2)), 3));
        Assert.Contains("column 11 and row 1", PushingWalls.FindMistake(CreateMap((11, 1)), 3));
        TileMap withMark = new(CreateShapes(), [new TileMark("chest", 2, 3)]);
        Assert.Contains("'chest'", PushingWalls.FindMistake(withMark, 3));
    }

    private static TileMap CreateMap(params (int Column, int Row)[] pillars)
    {
        return new TileMap(CreateShapes(pillars));
    }

    private static TileShape[,] CreateShapes(params (int Column, int Row)[] pillars)
    {
        TileShape[,] shapes = new TileShape[16, 6];

        for (int column = 0; column < 16; column++)
        {
            for (int row = 0; row < 6; row++)
            {
                bool isWall = column is 0 or 15 || row is 0 or 5 || pillars.Contains((column, row));
                shapes[column, row] = isWall ? TileShape.Solid : TileShape.Empty;
            }
        }

        return shapes;
    }
}
