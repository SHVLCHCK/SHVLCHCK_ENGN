// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Fights;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about traps, and about warnings on the ground in 3D.</summary>
public sealed class MineTrapsTests
{
    private const int StepsPerSecond = 60;

    [Fact]
    public void AWallBreaksAfterEnoughBlowsAndTheWayIsFree()
    {
        TileMap map = CreateMap();
        MineTraps traps = new(map, StepsPerSecond);
        Fight fight = new(StepsPerSecond);
        HitArea blow = new(HitAreaShape.Slice, new Vector2(4.5f, 2.5f), Vector2.UnitX, 1.2f, 0f, 90f);

        for (int count = 0; count < 3; count++)
        {
            fight.BeginStep();
            traps.Step([]);
            traps.Strike(blow, damage: 1, boss: null);
            fight.EndStep();
        }

        Assert.Equal(1, traps.BrokenWalls);
        Assert.Equal(TileShape.Empty, map.GetShape(5, 2));
        Assert.False(traps.HasBellDazed);
    }

    [Fact]
    public void AWallThatClosesInPushesTheHeroInFrontOfIt()
    {
        TileMap map = CreateMap();
        MineTraps traps = new(map, StepsPerSecond);
        Vector2 hero = new(1.4f, 1.5f);
        traps.CloseIn();

        for (int step = 0; step < 3 * StepsPerSecond; step++)
        {
            traps.Step([]);
            hero.X += traps.Push(hero, halfWidth: 0.3f, hasRoom: true);
        }

        Assert.InRange(hero.X, 3.3f, 3.35f);
    }

    [Fact]
    public void AWarningOfABoarIsDrawnOnTheGround()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");
        using GuideGameData folder = new("meadow-game");

        try
        {
            using HeadlessGame<SignsGame> game = HeadlessGame.Start(start => new SignsGame(start), canTakeScreenshots: true, data: folder.Data);
            game.Play("wait 180 steps");
            Image picture = game.TakeScreenshot();
            ChestGameTests.SaveForEyes(picture, "signs-game.png");

            Assert.True(game.Game.HasWarned);
            Assert.True(ChestGameTests.Count(picture, color => color.Red > 0.2f && color.Red > color.Blue * 1.5f) > 500, "The warning is missing.");
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
        }
    }

    private static TileMap CreateMap()
    {
        TileShape[,] shapes = new TileShape[9, 5];

        for (int column = 0; column < 9; column++)
        {
            for (int row = 0; row < 5; row++)
            {
                shapes[column, row] = column is 0 or 8 || row is 0 or 4 ? TileShape.Solid : TileShape.Empty;
            }
        }

        shapes[5, 2] = TileShape.Solid;
        return new TileMap(shapes, [new TileMark("soft", 5, 2), new TileMark("bell", 6, 3)]) { IsSolidAboveAndBelow = true };
    }
}
