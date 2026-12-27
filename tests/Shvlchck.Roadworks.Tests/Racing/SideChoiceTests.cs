// 261227_code
// 261227_documentation
using Shvlchck.Games.Roadworks.Racing;

namespace Shvlchck.Roadworks.Tests.Racing;

/// <summary>Where a driver goes on the road when others are there.</summary>
public sealed class SideChoiceTests
{
    private static readonly DriverHabits Habits = TestFiles.Game.Drivers.Habits;

    private static readonly DrivingSituation Alone = new(Side: -1f, ChosenSide: -1f, OwnSide: -1f, WantedSpeed: 30f, MostSide: 5f);

    [Fact]
    public void OnAFreeRoadADriverStaysOnTheOwnSide()
    {
        Assert.Equal(-1f, Choose(Alone), 0.5f);
        Assert.Equal(-1f, Choose(Alone with { ChosenSide = 3f, Side = 3f }), 0.5f);
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(-3f)]
    [InlineData(2f)]
    public void ASlowerCarIsPassedWithRoomBetween(float side)
    {
        float chosen = Choose(Alone with { OwnSide = side, ChosenSide = side, Side = side }, new SeenCar(25f, side, 15f));

        Assert.True(MathF.Abs(chosen - side) >= Habits.SideGap);
    }

    /// <summary>Not a faster one, not one that is far away, and not one behind.</summary>
    [Theory]
    [InlineData(20f, 31f)]
    [InlineData(200f, 15f)]
    [InlineData(-20f, 40f)]
    public void OtherCarsDoNotMatter(float ahead, float speed)
    {
        Assert.Equal(Choose(Alone), Choose(Alone, new SeenCar(ahead, -1f, speed)));
    }

    [Fact]
    public void ADriverPassesOnTheSideThatIsFree()
    {
        DrivingSituation inTheMiddle = Alone with { Side = 0f, ChosenSide = 0f, OwnSide = 0f };

        Assert.True(Choose(inTheMiddle, new SeenCar(20f, 0f, 10f), new SeenCar(22f, 3.5f, 10f)) < -Habits.SideGap + 0.1f);
        Assert.True(Choose(inTheMiddle, new SeenCar(20f, 0f, 10f), new SeenCar(22f, -3.5f, 10f)) > Habits.SideGap - 0.1f);
    }

    /// <summary>The own side is on the other side of the car beside this one. Going there would be a crash.</summary>
    [Fact]
    public void NobodyDrivesThroughACarBesideThem()
    {
        float chosen = Choose(Alone with { Side = 3f, ChosenSide = 3f }, new SeenCar(1f, 0f, 30f));

        Assert.InRange(chosen, Habits.SideGap - 0.1f, 5f);
    }

    private static float Choose(DrivingSituation situation, params SeenCar[] others)
    {
        return SideChoice.Choose(situation, others, Habits);
    }
}
