// 261231_code
// 261231_documentation
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Racing.Driving;

namespace Shvlchck.Spaces.Tests.Racing;

/// <summary>Drives the car of the space Racing with its real data.</summary>
public sealed class DrivingTests
{
    [Fact]
    public void TheCarDrivesAlongTheRoadAndBrakes()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("racing/driving");
        DrivingSpace space = game.Get<DrivingSpace>();
        game.Play("hold move-up for 180 steps");
        float fast = space.Car.ForwardSpeed;

        Assert.True(fast > 10f, $"The car is only {fast} fast.");
        Assert.True(space.PlaceOnRoad.IsOnRoad);
        Assert.InRange(space.PlaceOnRoad.Place.Distance, 10f, 100f);

        game.Play("hold move-down for 60 steps");
        Assert.InRange(space.Car.ForwardSpeed, -5f, fast * 0.7f);
    }

    [Theory]
    [InlineData("move-right", 1f)]
    [InlineData("move-left", -1f)]
    public void TheCarTurnsToTheSideOfTheKey(string key, float side)
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("racing/driving");
        DrivingSpace space = game.Get<DrivingSpace>();
        game.Play($"hold move-up for 60 steps\nhold move-up and {key} for 40 steps");

        Assert.True(space.PlaceOnRoad.ToRight * side > 0.1f, $"The car is {space.PlaceOnRoad.ToRight} to the right.");
    }

    [Fact]
    public void AKeyBringsTheCarBackOntoTheRoad()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("racing/driving");
        DrivingSpace space = game.Get<DrivingSpace>();
        game.PlayUntil("hold move-up and move-right for 1 step", () => !space.PlaceOnRoad.IsOnRoad);
        Assert.Contains("Beside the road", space.TopText, StringComparison.Ordinal);
        game.Play("press use\nwait 30 steps");

        Assert.True(space.PlaceOnRoad.IsOnRoad);
        Assert.InRange(space.PlaceOnRoad.ToRight, -0.5f, 0.5f);
        Assert.InRange(space.Car.ForwardSpeed, -0.5f, 0.5f);
    }

    /// <summary>The walls far beside the road keep the car in the world.</summary>
    [Fact]
    public void TheWallsStopTheCar()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("racing/driving");
        DrivingSpace space = game.Get<DrivingSpace>();
        game.PlayUntil(
            "hold move-up for 10 steps", () => game.PlayedSounds.Any(sound => sound.File == "sounds/placeholder_hit.wav"), mostTimes: 200);

        Assert.True(space.Car.Body.Position.Y > space.Land.LowestHeight - 1f);
    }
}
