// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Files;

namespace Shvlchck.ActionRoguelite.Tests;

/// <summary>The rules of walking, swinging and changing the tool, without a picture.</summary>
public sealed class RoomVisitTests
{
    private readonly RoomVisit visit = TestRoom.BeginAlone();

    [Fact]
    public void ASwingBeginsInTheStepOfThePress()
    {
        visit.Step(new RoomWish(default, IsSwinging: true));

        Assert.Equal("shovel-swing", visit.Heroine.Move);
        Assert.Equal(1, visit.Fight.Count(FightEventKind.MoveBegan, visit.Heroine));
    }

    [Fact]
    public void APressJustBeforeTheEndOfASwingCountsForTheNextOneButOnlyOnce()
    {
        visit.Step(new RoomWish(default, IsSwinging: true));
        visit.WaitUntil(() => visit.Heroine.Part is RestPart);
        visit.Step(new RoomWish(default, IsSwinging: true));
        visit.Step(new RoomWish(default, IsSwinging: true));
        int swings = 0;

        for (int step = 0; step < 120; step++)
        {
            visit.Step(default);
            swings += visit.Fight.Count(FightEventKind.MoveBegan, visit.Heroine);
        }

        Assert.Equal(1, swings);
    }

    [Fact]
    public void AKeyGoesThroughAllToolsAndBackToTheFirst()
    {
        Assert.Equal("shovel", visit.Tool.Name);
        visit.Step(new RoomWish(default, IsChangingTool: true));
        Assert.Equal("pickaxe", visit.Tool.Name);
        visit.Step(new RoomWish(default, IsChangingTool: true));
        Assert.Equal("trowels", visit.Tool.Name);
        visit.Step(new RoomWish(default, IsChangingTool: true));
        Assert.Equal("shovel", visit.Tool.Name);
    }

    [Fact]
    public void SheGoesOnMoreSlowlyWhileSheSwings()
    {
        for (int step = 0; step < 20; step++)
        {
            visit.Step(new RoomWish(Vector2.UnitX, IsSwinging: step == 15));
        }

        using GameData data = TestRoom.OpenGame();
        float usual = data.Read(HeroineFile.FileName, HeroineFile.Format).Walk.TilesPerSecond / TestRoom.StepsPerSecond;
        Assert.InRange(visit.Feet.X - visit.PreviousFeet.X, usual * 0.3f, usual * 0.8f);
    }
}
