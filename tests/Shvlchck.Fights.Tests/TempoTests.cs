// 261230_code
// 261230_documentation
namespace Shvlchck.Fights.Tests;

/// <summary>A tempo makes warnings, dashes and pauses shorter, and never takes away the time that a player needs.</summary>
public sealed class TempoTests
{
    [Theory]
    [InlineData(1f, 0f, 1f, 1f)]
    [InlineData(1f, 0f, 2f, 0.5f)]
    [InlineData(1f, 0f, 4f, 0.4f)]
    [InlineData(1f, 0.6f, 4f, 0.7f)]
    [InlineData(0.3f, 0f, 4f, 0.3f)]
    [InlineData(0.6f, 0.2f, 0.5f, 1.2f)]
    public void AWarningNeverGetsTooShort(float seconds, float stopsAimingBefore, float tempo, float expected)
    {
        WarnPart warn = new() { Seconds = seconds, StopsAimingBefore = stopsAimingBefore };
        Assert.Equal(expected, warn.GetSeconds(tempo), 5);
    }

    [Fact]
    public void OnlyWhatThePlayerDoesNotNeedGetsShorter()
    {
        Assert.Equal(0.5f, new WindUpPart { Seconds = 1f }.GetSeconds(2f));
        Assert.Equal(0.5f, new DashPart { Seconds = 1f, Tiles = 3f }.GetSeconds(2f));
        Assert.Equal(0.5f, new RestPart { Seconds = 1f }.GetSeconds(2f));

        Assert.Equal(1f, new RestPart { Seconds = 1f, IsOpen = true }.GetSeconds(2f));
        Assert.Equal(1f, TestFight.Strike(1f).GetSeconds(2f));
        Assert.Equal(1f, new JumpPart { Seconds = 1f, TilesHigh = 1f }.GetSeconds(2f));
        Assert.Equal(1f, new OwnPart { Seconds = 1f, Name = "roar" }.GetSeconds(2f));
    }

    [Fact]
    public void AFasterDashGoesEquallyFar()
    {
        Fight fight = TestFight.Create();
        Fighter boar = fight.Add(
            FightSide.Enemies, TestFight.Settings, TestFight.Moves(("charge", [new DashPart { Seconds = 1f, Tiles = 6f }])), TestFight.Body, default);
        boar.SetTempo(2f);
        boar.TurnTo(TestFight.Right);
        boar.Wish("charge");
        fight.Step(5);

        Assert.Equal(6f, boar.Feet.X, 4);
        fight.Step();
        Assert.Null(boar.Move);
    }
}
