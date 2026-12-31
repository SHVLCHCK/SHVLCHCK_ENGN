// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;

namespace Shvlchck.ActionRoguelite.Tests;

/// <summary>The rules of swinging and changing the tool, without a picture.</summary>
public sealed class RoomVisitTests
{
    private const int StepsPerSecond = 60;

    private readonly RoomVisit visit;
    private readonly HeroineFile heroine;

    public RoomVisitTests()
    {
        using GameData data = GameData.Open(typeof(ActionRogueliteGame).Assembly);
        heroine = data.Read(HeroineFile.FileName, HeroineFile.Format);
        Room room = Room.Load(data, "rooms/first.json", data.Read(RoomLookFile.FileName, RoomLookFile.Format));
        visit = new RoomVisit(room.Map, heroine, room.Start, StepsPerSecond);
    }

    [Fact]
    public void ASwingBeginsInTheStepOfThePress()
    {
        Step(isSwinging: true);
        Assert.True(visit.HasSwung);

        Step();
        Assert.False(visit.HasSwung);
    }

    [Fact]
    public void APressDuringASwingCountsForTheNextOneButOnlyOnce()
    {
        Step(isSwinging: true);
        Step(isSwinging: true);
        Step(isSwinging: true);

        Assert.Equal(1, CountSwings(steps: 120));
    }

    [Fact]
    public void TheNextSwingWaitsAsLongAsTheToolSays()
    {
        Step(isSwinging: true);
        Step(isSwinging: true);
        int waited = 1;

        while (!visit.HasSwung)
        {
            Step();
            waited++;
        }

        Assert.InRange(waited, (heroine.Tools[0].SecondsPerSwing * StepsPerSecond) - 1f, (heroine.Tools[0].SecondsPerSwing * StepsPerSecond) + 2f);
    }

    [Fact]
    public void AKeyGoesThroughAllToolsAndBackToTheFirst()
    {
        Assert.Equal("shovel", visit.Tool.Name);
        visit.Step(Vector2.Zero, isSwinging: false, isChangingTool: true);
        Assert.Equal("pickaxe", visit.Tool.Name);
        visit.Step(Vector2.Zero, isSwinging: false, isChangingTool: true);
        Assert.Equal("shovel", visit.Tool.Name);
    }

    [Fact]
    public void SheWalksAsFastWhileSheSwings()
    {
        for (int step = 0; step < 20; step++)
        {
            visit.Step(Vector2.UnitX, isSwinging: step == 5, isChangingTool: false);
        }

        Assert.Equal(heroine.Walk.TilesPerSecond / StepsPerSecond, visit.Feet.X - visit.PreviousFeet.X, 0.001f);
    }

    private int CountSwings(int steps)
    {
        int swings = 0;

        for (int step = 0; step < steps; step++)
        {
            Step();
            swings += visit.HasSwung ? 1 : 0;
        }

        return swings;
    }

    private void Step(bool isSwinging = false)
    {
        visit.Step(Vector2.Zero, isSwinging, isChangingTool: false);
    }
}
