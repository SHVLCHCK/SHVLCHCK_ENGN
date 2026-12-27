// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Games.Roadworks.Area;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Files;

namespace Shvlchck.Roadworks.Tests.Driving;

/// <summary>What must never happen, however someone drives.</summary>
public sealed class CarSafetyTests
{
    /// <summary>A ball of the car may come this much closer to a wall than its radius, because it turns on a curve.</summary>
    private const float DeepestInside = 0.03f;

    private static float TopSpeed => TestFiles.Game.Car.Engine.Gears[^1].TopSpeed;

    /// <summary>The slope rises 1 meter over 10. That is steeper than most streets.</summary>
    [Theory]
    [InlineData(0f)]
    [InlineData(35f)]
    [InlineData(90f)]
    [InlineData(200f)]
    public void ARestingCarStaysStillOnAGentleSlope(float degreesAround)
    {
        // A ramp as wide as the area is a slope of its own.
        AreaRamp slope = new() { X = 0f, Z = 200f, Width = 800f, Length = 400f, Height = 40f };
        AreaStart start = new() { X = 0f, Z = 0f, DegreesAround = degreesAround };
        CarLab lab = new(CarLab.FlatGround with { Ramps = [slope], Start = start });
        lab.Run(180);
        (Vector3 position, Quaternion rotation) = (lab.Car.Body.Position, lab.Car.Body.Rotation);

        lab.Run(60 * 60);

        Assert.Equal(4, lab.Car.WheelsOnGround);
        Assert.True(position.Y > 10f);
        Assert.True(Vector3.Distance(position, lab.Car.Body.Position) < 0.001f, $"It moved from {position} to {lab.Car.Body.Position}.");
        Assert.True(MathF.Abs(Quaternion.Dot(rotation, lab.Car.Body.Rotation)) > 0.999999f);
    }

    /// <summary>Drives into a thin wall at twice the top speed, from every side and turned in every way.</summary>
    [Fact]
    public void NothingPassesThroughAWallAtTwiceTheTopSpeed()
    {
        AreaWall wall = new() { X = 0f, Z = 0f, Length = 300f, Thickness = 0.2f, Height = 30f, DegreesAround = 0f };
        TestArea area = new(CarLab.FlatGround with { Walls = [wall] });
        CarSettings car = GetFastCar();

        Parallel.For(0, 24 * 8, GetHalfOfTheComputer(), number =>
        {
            // From almost along the wall to straight into it, from both sides. It starts close, or its tires would turn it away.
            float degrees = 6f + (number % 24 * 168f / 23f) + (number % 2 * 180f);
            (float sine, float cosine) = MathF.SinCos(float.DegreesToRadians(degrees));
            Vector3 direction = new(cosine, 0f, -sine);
            CarLab lab = new(area, car);
            float side = MathF.Sign(-direction.Z);
            lab.Car.PlaceAt(
                new Vector3(-direction.X * 10f, 0.7f, side * 3f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, number / 24 * MathF.PI / 4f));
            lab.Car.Body.Velocity = direction * TopSpeed * 2f;

            bool hasHit = false;
            float speedToSide = lab.Car.Body.Velocity.Z;

            lab.Run(90, new CarControls(1f, 0f, (number % 3) - 1f), () =>
            {
                AssertBeside(lab, side, thickness: 0.2f, number);

                // No tire changes the speed that much in one step. Contacts would show only the last of its small steps.
                hasHit |= MathF.Abs(lab.Car.Body.Velocity.Z - speedToSide) > 1f;
                speedToSide = lab.Car.Body.Velocity.Z;
            });

            Assert.True(hasHit, $"Run {number} misses the wall, so it shows nothing.");
        });

        static void AssertBeside(CarLab lab, float side, float thickness, int number)
        {
            foreach (ChassisBall ball in TestFiles.Game.Car.Chassis.Balls)
            {
                Vector3 center = lab.Car.Body.GetPlace(new Vector3(ball.Right, ball.Up, ball.Back));
                float room = (center.Z * side) - (thickness / 2f) - ball.Radius;
                Assert.True(MathF.Abs(center.X) > 150f || room > -DeepestInside, $"Run {number}: a ball is at {center}.");
            }
        }
    }

    /// <summary>Throws the car at the ground of the real area at twice the top speed, turned in every way.</summary>
    [Fact]
    public void NothingPassesThroughTheGroundAtTwiceTheTopSpeed()
    {
        TestArea area = new(TestFiles.Game.Area);
        CarSettings car = GetFastCar();

        Parallel.For(0, 400, GetHalfOfTheComputer(), number =>
        {
            Random random = new(number);
            Vector3 place = new(Pick(140f), 25f, Pick(140f));
            Vector3 direction = Vector3.Normalize(new Vector3(Pick(1f), -random.NextSingle() - 0.05f, Pick(1f)));
            CarLab lab = new(area, car);
            lab.Car.PlaceAt(place, Quaternion.CreateFromYawPitchRoll(Pick(3f), Pick(3f), Pick(3f)));
            lab.Car.Body.Velocity = direction * TopSpeed * 2f;
            lab.Car.Body.Spin = new Vector3(Pick(8f), Pick(8f), Pick(8f));

            lab.Run(180, new CarControls(random.NextSingle(), 0f, Pick(1f)), () =>
            {
                Vector3 position = lab.Car.Body.Position;
                bool isInside = MathF.Abs(position.X) < 150f && MathF.Abs(position.Z) < 150f;

                // Below the car there must always be ground. Under the ground, a look down finds nothing, because it has one side.
                Assert.True(
                    !isInside || lab.Drive.World.LookAlong(position, -Vector3.UnitY, 500f) is not null,
                    $"Run {number}: the car is at {position}, below the ground.");
            });

            float Pick(float most)
            {
                return ((random.NextSingle() * 2f) - 1f) * most;
            }
        });
    }

    /// <summary>The wheels must not feel where two fields of the ground meet, and neither must the car on a wall.</summary>
    [Theory]
    [InlineData(1f)]
    [InlineData(0.9f)]
    [InlineData(0.3f)]
    public void DrivingOverSeamsIsLikeDrivingOverOneLargeField(float forward)
    {
        // Small fields have hundreds of seams on the way, and large ones only a few.
        TestArea small = new(CarLab.FlatGround with { Fields = 300, FieldSize = 1f });
        TestArea large = new(CarLab.FlatGround with { Fields = 2, FieldSize = 150f });
        CarLab overSmall = Prepare(small);
        CarLab overLarge = Prepare(large);

        overSmall.Run(180, new CarControls(0.6f, 0f, 0f), () => AssertCalm(overSmall));
        overLarge.Run(180, new CarControls(0.6f, 0f, 0f));

        Assert.True(Vector3.Distance(overSmall.Car.Body.Position, overLarge.Car.Body.Position) < 0.001f);
        Assert.True(Vector3.Distance(overSmall.Car.Body.Velocity, overLarge.Car.Body.Velocity) < 0.001f);

        CarLab Prepare(TestArea area)
        {
            CarLab lab = new(area);
            Vector3 direction = Vector3.Normalize(new Vector3(MathF.Sqrt(1f - (forward * forward)), 0f, -forward));
            lab.Car.PlaceAt(
                new Vector3(-20f, lab.Car.GetStandingHeight(), 100f),
                Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(-direction.X, -direction.Z)));
            lab.StartWith(20f);
            return lab;
        }

        static void AssertCalm(CarLab lab)
        {
            Assert.Equal(4, lab.Car.WheelsOnGround);
            Assert.True(MathF.Abs(lab.Car.Body.Velocity.Y) < 0.1f);
        }
    }

    [Fact]
    public void ScrapingAlongAWallNeverStopsTheCarAtOnce()
    {
        AreaWall wall = new() { X = 3f, Z = 0f, Length = 700f, Thickness = 1f, Height = 2f, DegreesAround = 90f };
        CarLab lab = new(CarLab.FlatGround with { Walls = [wall], Start = CarLab.FlatGround.Start with { X = 1f, Z = 300f } });
        lab.StartWith(30f);
        float speed = 30f;
        bool hasTouched = false;

        lab.Run(300, new CarControls(1f, 0f, 0.15f), () =>
        {
            float newSpeed = -lab.Car.Body.Velocity.Z;
            Assert.True(newSpeed > speed - 1.5f, $"The speed fell from {speed} to {newSpeed}.");
            speed = newSpeed;
            hasTouched |= lab.Car.Body.Contacts.Count > 0;
        });

        Assert.True(hasTouched);
        Assert.True(speed > 20f);
    }

    /// <summary>Throws the car around in every way. It must come back onto its wheels each time.</summary>
    [Fact]
    public void TheCarCannotStayOnItsSideOrItsRoof()
    {
        TestArea area = new(CarLab.FlatGround);

        Parallel.For(0, 200, GetHalfOfTheComputer(), number =>
        {
            Random random = new(number);
            CarLab lab = new(area);
            lab.Car.PlaceAt(new Vector3(0f, 3f, 0f), Quaternion.CreateFromYawPitchRoll(Pick(3f), Pick(3f), Pick(3f)));
            lab.Car.Body.Velocity = new Vector3(Pick(30f), Pick(10f), Pick(30f));
            lab.Car.Body.Spin = new Vector3(Pick(8f), Pick(8f), Pick(8f));

            lab.Run(60 * 5);

            Assert.True(lab.Up.Y > 0.99f, $"Run {number}: up is {lab.Up}.");
            Assert.Equal(4, lab.Car.WheelsOnGround);

            float Pick(float most)
            {
                return ((random.NextSingle() * 2f) - 1f) * most;
            }
        });
    }

    /// <summary>Someone who drives wildly around the real area hits everything in it, and the car never rolls over.</summary>
    [Fact]
    public void WildDrivingNeverRollsTheCarOver()
    {
        TestArea area = new(TestFiles.Game.Area);
        float mostDegrees = TestFiles.Game.Car.Balance.MostDegrees;

        Parallel.For(0, 40, GetHalfOfTheComputer(), number =>
        {
            Random random = new(number);
            CarLab lab = new(area);

            for (int part = 0; part < 60; part++)
            {
                CarControls controls = new(random.NextSingle() < 0.8f ? 1f : 0f, random.NextSingle() < 0.2f ? 1f : 0f, (random.NextSingle() * 2f) - 1f);
                lab.Run(45, controls, () =>
                {
                    // One small step may go a little past the limit before the car is held back.
                    float degrees = float.RadiansToDegrees(MathF.Acos(Math.Clamp(lab.Up.Y, -1f, 1f)));
                    Assert.True(degrees < mostDegrees + 10f, $"Run {number}: the car leans {degrees} degrees at {lab.Car.Body.Position}.");
                });
            }

            Assert.Equal(0, lab.Drive.PutBackCount);
        });
    }

    [Fact]
    public void TheSameDriveEndsInTheSamePlaceInEveryDigit()
    {
        TestArea area = new(TestFiles.Game.Area);
        Assert.Equal(Play(), Play());

        (Vector3, Quaternion, Vector3, Vector3) Play()
        {
            CarLab lab = new(area);
            lab.Run(300, new CarControls(1f, 0f, -0.2f));
            lab.Run(120, new CarControls(0f, 1f, 1f));
            lab.Run(300, new CarControls(1f, 0f, -1f));
            return (lab.Car.Body.Position, lab.Car.Body.Rotation, lab.Car.Body.Velocity, lab.Car.Body.Spin);
        }
    }

    /// <summary>The real car, but it may be twice as fast as its engine makes it.</summary>
    private static CarSettings GetFastCar()
    {
        CarSettings car = TestFiles.Game.Car;
        return car with { Chassis = car.Chassis with { HighestSpeed = TopSpeed * 2.5f } };
    }

    private static ParallelOptions GetHalfOfTheComputer()
    {
        return new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) };
    }
}
