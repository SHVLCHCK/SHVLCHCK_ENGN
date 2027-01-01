// 270101_code
// 270101_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Cars;
using Shvlchck.Fights;
using Shvlchck.Games.Spaces.Fights.FromAbove;
using Shvlchck.Games.Spaces.Fights.FromTheSide;
using Shvlchck.Games.Spaces.Moving.FromAbove;
using Shvlchck.Games.Spaces.Moving.RunAndJump;
using Shvlchck.Games.Spaces.Physics.BallsAndPlatforms;
using Shvlchck.Games.Spaces.Physics.Floating;
using Shvlchck.Games.Spaces.Racing.ARace;
using Shvlchck.Games.Spaces.Racing.Driving;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Physics;
using Shvlchck.Races;

namespace Shvlchck.Spaces.Tests.Recordings;

/// <summary>Writes down what moves in a space at one moment, in one line with a space between all words and numbers.</summary>
internal static class RecordedStep
{
    public static string Describe(ISpace space)
    {
        return space switch
        {
            RunAndJumpSpace run => $"player {Write(run.Player.Feet)} {DescribeGround(run.Player.IsOnGround)}",
            FromAboveSpace walk => $"player {Write(walk.Player.Feet)} follower {Write(walk.Follower.Feet)}",
            BallsSpace balls =>
                $"platform {Write(balls.Platform.ExactPosition)} in goal {balls.BallsInGoal}{Join(balls.Balls, ball => Describe(ball, balls.Platform))}",
            FloatingSpace sea => $"splashes {sea.SplashCount} boat {Describe(sea.Boat.Body)}{Join(sea.Crates, crate => $"crate {Describe(crate)}")}",
            DrivingSpace drive => $"{Describe(drive.Car)} {(drive.PlaceOnRoad.IsOnRoad ? "on the road" : "beside the road")}",
            RaceSpace race => $"{race.Race.State}{Join(race.Race.Racers, racer => Describe(race.Race, racer))}",
            FightFromAboveSpace fight => Describe(fight.Fight, fight.BeatenCount),
            FightFromTheSideSpace fight => $"{DescribeGround(fight.Character.IsOnGround)} {Describe(fight.Fight, fight.BeatenCount)}",
            _ => throw new ArgumentException($"Nobody has said yet how to record the space {space.GetType().Name}."),
        };
    }

    private static string DescribeGround(bool isOnGround)
    {
        return isOnGround ? "on the ground" : "in the air";
    }

    private static string Describe(Ball ball, MovingSurface platform)
    {
        IEnumerable<string> touched = ball.Contacts
            .Select(contact => contact.OtherBall is not null ? "ball"
                : contact.MovingSurface == platform ? "platform"
                : contact.Surface?.KickSpeed > 0f ? "bumper"
                : "ground")
            .Distinct()
            .Order();
        return $"ball at {Write(ball.ExactPosition)} going {Write(ball.ExactVelocity)} touches {string.Join(' ', touched.DefaultIfEmpty("nothing"))}";
    }

    private static string Describe(Body body)
    {
        return $"{Write(body.ExactPosition)} front {Write(body.GetDirection(-Vector3.UnitZ))}";
    }

    private static string Describe(Car car)
    {
        return $"car {Describe(car.Body)} speed {Write(car.ForwardSpeed)} gear {car.Gear}";
    }

    private static string Describe(Race race, Racer racer)
    {
        return $"{racer.Name} place {race.GetPlaceOf(racer)} put back {racer.PutBackCount} {Describe(racer.Car)}";
    }

    private static string Describe(Fight fight, int beatenCount)
    {
        return $"beaten {beatenCount} shots {fight.Shots.Length}{Join(fight.Fighters.ToArray(), Describe)}";
    }

    private static string Describe(Fighter fighter)
    {
        return $"{fighter.Side} at {Write(fighter.Feet)} health {fighter.Health} move {fighter.Move ?? "none"}";
    }

    private static string Join<T>(IEnumerable<T> things, Func<T, string> describe)
    {
        return string.Concat(things.Select(thing => $" | {describe(thing)}"));
    }

    private static string Write(Vector2 place)
    {
        return $"{Write(place.X)} {Write(place.Y)}";
    }

    private static string Write(Vector3 place)
    {
        return $"{Write(place.X)} {Write(place.Y)} {Write(place.Z)}";
    }

    private static string Write(PreciseVector place)
    {
        return $"{Write(place.X)} {Write(place.Y)} {Write(place.Z)}";
    }

    /// <summary>.NET writes as many digits as are needed to get exactly the same number back.</summary>
    private static string Write(double number)
    {
        return number.ToString(CultureInfo.InvariantCulture);
    }

    private static string Write(float number)
    {
        return number.ToString(CultureInfo.InvariantCulture);
    }
}
