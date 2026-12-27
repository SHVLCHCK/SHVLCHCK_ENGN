// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Games.Roadworks.Art;
using Shvlchck.Games.Roadworks.Drawing;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Graphics;

namespace Shvlchck.Roadworks.Tests.Art;

public sealed class BuggyTests
{
    private static readonly BuggyFile Buggy = TestFiles.Game.Buggy;
    private static readonly CarSettings Car = TestFiles.Game.Car;
    private static readonly WheelPlaces Wheels = CarPicture.GetWheelPlaces(Car);

    /// <summary>What a player sees must be about what the car touches with, in both directions.</summary>
    [Fact]
    public void TheBuggyIsAboutAsLargeAsWhatItTouchesWith()
    {
        MeshVertex[] vertices =
        [
            .. BuggyShape.CreatePaintedPart(Buggy.Sizes, Wheels).ToVertices(),
            .. BuggyShape.CreateOtherPart(Buggy.Sizes, Buggy.Colors, Wheels).ToVertices(),
        ];
        (Vector3 lowest, Vector3 highest) = ShapeAssert.GetBox(vertices);
        IReadOnlyList<ChassisBall> balls = Car.Chassis.Balls;

        Assert.Equal(balls.Min(ball => ball.Back - ball.Radius), lowest.Z, 0.12f);
        Assert.Equal(balls.Max(ball => ball.Back + ball.Radius), highest.Z, 0.12f);
        Assert.Equal(balls.Max(ball => ball.Up + ball.Radius), highest.Y, 0.15f);
        Assert.Equal(balls.Max(ball => ball.Right + ball.Radius), highest.X, 0.15f);
        Assert.Equal(-highest.X, lowest.X, 0.01f);
    }

    [Fact]
    public void AStandingCarHasItsWheelsWhereThePictureThinks()
    {
        Games.Roadworks.Drive drive = new(Car, TestFiles.Game.World, TestFiles.Game.Rules, new Games.Roadworks.Area.TestArea(TestFiles.Game.Area));

        for (int step = 0; step < 300; step++)
        {
            drive.Step(default, 1f / 60f);
        }

        Assert.All(drive.Car.Wheels, wheel => Assert.Equal(Wheels.Up, wheel.PlaceInCar.Y, 0.03f));
    }

    [Fact]
    public void EveryPartOfAWheelFacesOutward()
    {
        MeshVertex[] vertices = WheelShape.Create(0.4f, Buggy.Wheels).ToVertices();
        (Vector3 lowest, Vector3 highest) = ShapeAssert.GetBox(vertices);

        Assert.True(ShapeAssert.GetVolume(vertices) > 0f);
        ShapeAssert.TrianglesFaceWhereTheirNormalsPoint(vertices);
        Assert.Equal(0.4f, highest.Y, 0.02f);
        Assert.Equal(Buggy.Wheels.Width, highest.X - lowest.X, 0.05f);
    }

    [Fact]
    public void EveryPartOfTheCarAndItsDriverFacesOutward()
    {
        ShapeBuilder[] parts =
        [
            BuggyShape.CreatePaintedPart(Buggy.Sizes, Wheels),
            BuggyShape.CreateOtherPart(Buggy.Sizes, Buggy.Colors, Wheels),
            BuggyShape.CreateSteeringWheel(Buggy.Sizes, Buggy.Colors),
            DriverShape.CreateBody(Buggy.Hero),
            DriverShape.CreateLegs(Buggy.Hero),
            DriverShape.CreateHead(Buggy.Hero),
            DriverShape.CreatePonytail(Buggy.Hero, isEnd: false),
            DriverShape.CreatePonytail(Buggy.Hero, isEnd: true),
            DriverShape.CreateArm(Buggy.Hero, isLower: false),
            DriverShape.CreateArm(Buggy.Hero, isLower: true),
            DriverShape.CreateShovel(Buggy.Hero),
            DriverShape.CreateHelmet(),
            DriverShape.CreateVisor(Buggy.Others),
        ];

        Assert.All(parts, part =>
        {
            Assert.True(ShapeAssert.GetVolume(part.ToVertices()) > 0f);
            ShapeAssert.TrianglesFaceWhereTheirNormalsPoint(part.ToVertices());
        });
    }

    [Fact]
    public void OnlyTheHeroHasAShovelAndNoHelmet()
    {
        Assert.True(Buggy.Hero.HasShovel && !Buggy.Hero.HasHelmet);
        Assert.True(Buggy.Others.HasHelmet && !Buggy.Others.HasShovel);
    }

    [Theory]
    [InlineData(0.3f)]
    [InlineData(0.55f)]
    public void AnElbowIsHalfAnArmAwayFromShoulderAndHand(float distance)
    {
        Vector3 hand = new Vector3(0.1f, -0.2f, -1f) * distance;

        Vector3 elbow = CarPicture.FindElbow(Vector3.Zero, hand, -Vector3.UnitY, half: 0.29f);

        Assert.Equal(0.29f, elbow.Length(), 0.001f);
        Assert.Equal(0.29f, Vector3.Distance(elbow, hand), 0.001f);
        Assert.True(elbow.Y < hand.Y / 2f);
    }

    [Fact]
    public void AnArmThatIsTooShortIsStraight()
    {
        Assert.Equal(new Vector3(0f, 0f, -1f), CarPicture.FindElbow(Vector3.Zero, new Vector3(0f, 0f, -2f), -Vector3.UnitY, half: 0.29f));
    }
}
