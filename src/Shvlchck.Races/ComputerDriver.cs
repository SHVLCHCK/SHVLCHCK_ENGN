// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Cars;
using Shvlchck.Core;
using Shvlchck.Roads;

namespace Shvlchck.Races;

/// <summary>
/// Drives a car around a track with <see cref="CarControls"/> and with nothing else. It knows the road, and sees the other cars.
/// </summary>
internal sealed class ComputerDriver
{
    /// <summary>How fast the car turns around when it points away from the road, and how fast it goes on behind a car that stands.</summary>
    private const float TurningSpeed = 9f;
    private const float CreepingSpeed = 2.5f;

    /// <summary>The place to steer toward is ahead when more than this share of the way to it goes forward.</summary>
    private const float AheadShare = 0.5f;

    /// <summary>How the pedals follow the wanted speed, in meters per second. A little too fast, the car only rolls.</summary>
    private const float FullThrottleBelow = 1.5f;
    private const float RollingAbove = 0.7f;
    private const float FullBrakeAbove = 4f;

    private readonly RaceTrack track;
    private readonly DriverHabits habits;
    private readonly RaceDriver driver;
    private readonly DriverLevel level;
    private readonly SpeedPlan plan;
    private readonly RandomNumbers random;
    private readonly SidePicker sides;
    private readonly TroubleWatch trouble;
    private float secondsToWait;
    private float chosenSide;
    private float form = 1f;
    private int lapOfForm = -1;

    /// <param name="track">The track.</param>
    /// <param name="driver">What is special about this driver.</param>
    /// <param name="level">How good it is.</param>
    /// <param name="plan">How fast a driver of this level can be. All drivers of a race share it.</param>
    /// <param name="habits">What all drivers have in common.</param>
    /// <param name="random">Where the small differences from lap to lap come from.</param>
    public ComputerDriver(
        RaceTrack track, RaceDriver driver, DriverLevel level, SpeedPlan plan, DriverHabits habits, RandomNumbers random)
    {
        this.track = track;
        this.driver = driver;
        this.level = level;
        this.plan = plan;
        this.habits = habits;
        this.random = random;
        sides = new SidePicker(habits);
        trouble = new TroubleWatch(habits);
        secondsToWait = level.StartDelay;
    }

    /// <summary>Whether it cannot get on by itself, and the car has to be put back on the road.</summary>
    public bool HasGivenUp => trouble.HasGivenUp;

    /// <summary>Goes on from another place, because the car was put there.</summary>
    /// <param name="side">How far the car is to the right of the middle of the road.</param>
    public void BeginAt(float side)
    {
        chosenSide = side;
        trouble.Forget();
    }

    /// <summary>Says that the start is over, for a driver who takes the wheel in the middle of a race.</summary>
    public void SkipStart()
    {
        secondsToWait = 0f;
    }

    /// <summary>Looks around and says what to do in the next step.</summary>
    /// <param name="car">The car that it drives.</param>
    /// <param name="run">Where on the track the car is.</param>
    /// <param name="others">The other cars.</param>
    /// <param name="hurry">How fast it goes, compared with its usual speed.</param>
    /// <param name="seconds">How long the step is.</param>
    public CarControls Decide(Car car, TrackRun run, ReadOnlySpan<SeenCar> others, float hurry, float seconds)
    {
        if (secondsToWait > 0f)
        {
            secondsToWait -= seconds;
            return default;
        }

        if (run.Clock.LapNumber != lapOfForm)
        {
            lapOfForm = run.Clock.LapNumber;
            form = random.NextFloat(1f - level.Variation, 1f + level.Variation);
        }

        float speed = car.ForwardSpeed;
        float freeSpeed = plan.GetSpeed(run.Place.Place.Distance) * driver.Pace * form * hurry;
        trouble.Step(speed, run.Progress, seconds);
        ChooseSide(run.Place, freeSpeed, others, seconds);
        (float steering, bool isAhead) = Steer(car, run.Place.Place.Distance, speed);

        if (trouble.IsBackingUp)
        {
            // In reverse, the other way of the wheels turns the front toward the road.
            return new CarControls(Throttle: 0f, Brake: 1f, -steering);
        }

        float wantedSpeed = MathF.Min(isAhead ? freeSpeed : TurningSpeed, GetSpeedBehind(run.Place.ToRight, others));
        return UsePedals(wantedSpeed - speed, steering);
    }

    private void ChooseSide(in RoadPosition place, float freeSpeed, ReadOnlySpan<SeenCar> others, float seconds)
    {
        float most = MathF.Max(place.Place.HalfWidth - habits.RoadMargin, 0f);
        float liked = Math.Clamp(driver.Side, -most, most);
        float picked = sides.Pick(place.ToRight, chosenSide, liked, most, freeSpeed, others);
        float mostChange = habits.SideSpeed * seconds;
        chosenSide += Math.Clamp(picked - chosenSide, -mostChange, mostChange);
    }

    /// <summary>Steers toward a place on the chosen side of the road ahead.</summary>
    /// <returns>What to do with the steering wheel, and whether the place is ahead of the car.</returns>
    private (float Steering, bool IsAhead) Steer(Car car, float distance, float speed)
    {
        float lookAhead = habits.LookAhead + (habits.LookAheadSeconds * MathF.Max(speed, 0f));
        RoadPlace goal = track.Line.GetPlace(distance + lookAhead);
        Vector3 wayToGoal = goal.Middle + (goal.ToRight * chosenSide) - car.Body.Position;
        Vector3 toGoal = FlatWays.Flatten(wayToGoal, otherwise: goal.Forward);
        Vector3 forward = FlatWays.Flatten(car.Forward, otherwise: goal.Forward);
        float ahead = FlatWays.GetShare(toGoal, forward);
        float toRight = FlatWays.GetShare(toGoal, FlatWays.GetRight(forward));

        // With the goal behind it, the car has to turn all the way around, also when the goal is hardly to the side.
        float steering = ahead > 0f ? Math.Clamp(toRight * habits.SteeringStrength, -1f, 1f) : MathF.CopySign(1f, toRight);
        return (steering, ahead > AheadShare);
    }

    /// <summary>How fast it can go behind the cars that are in its way. With more room than it needs, it may come closer.</summary>
    private float GetSpeedBehind(float side, ReadOnlySpan<SeenCar> others)
    {
        float lowest = float.PositiveInfinity;

        foreach (SeenCar other in others)
        {
            if (other.Ahead > 0f && MathF.Abs(other.Side - side) < habits.SideGap)
            {
                lowest = MathF.Min(lowest, MathF.Max(other.Speed, 0f) + (other.Ahead - habits.FollowGap));
            }
        }

        return MathF.Max(lowest, CreepingSpeed);
    }

    private static CarControls UsePedals(float missingSpeed, float steering)
    {
        float throttle = Math.Clamp(missingSpeed / FullThrottleBelow, 0f, 1f);
        float brake = Math.Clamp((-missingSpeed - RollingAbove) / FullBrakeAbove, 0f, 1f);
        return new CarControls(throttle, brake, steering);
    }
}
