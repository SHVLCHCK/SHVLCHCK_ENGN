// 270101_code
// 270101_documentation
using Shvlchck.Cars;
using Shvlchck.Roads;

namespace Shvlchck.Races;

/// <summary>A car in a <see cref="Race"/>, with whoever drives it.</summary>
public sealed class Racer
{
    /// <summary>Follows the car after the finish, where <see cref="Laps"/> stands still.</summary>
    private readonly TrackRun lapsAfterFinish;

    internal Racer(string name, bool isPlayer, Car car, ComputerDriver driver, RaceTrack track, int laps)
    {
        Name = name;
        IsPlayer = isPlayer;
        Car = car;
        Driver = driver;
        Laps = new TrackRun(track, laps);
        lapsAfterFinish = new TrackRun(track);
    }

    /// <summary>Gets the name from the data file.</summary>
    public string Name { get; }

    /// <summary>Gets whether it is the player's car.</summary>
    public bool IsPlayer { get; }

    /// <summary>Gets the car.</summary>
    public Car Car { get; }

    /// <summary>Gets the laps of this race, with their times, the checkpoints, and whether the car drives the wrong way. They end at the finish.</summary>
    public TrackRun Laps { get; }

    /// <summary>Gets where the car is, compared with the road, also after the finish.</summary>
    public RoadPosition PlaceOnRoad => Run.Place;

    /// <summary>Gets what the driver did in the last step.</summary>
    public CarControls Controls { get; internal set; }

    /// <summary>Gets what the car hit in the last step.</summary>
    public HardestHits Hits { get; } = new();

    /// <summary>Gets how long the car took for the whole race, or null when it did not reach the finish.</summary>
    public double? FinishSeconds { get; private set; }

    /// <summary>Gets whether the car was at the finish before the race was over.</summary>
    public bool HasFinished => FinishSeconds is not null;

    /// <summary>Gets how often the car was put back on the road.</summary>
    public int PutBackCount => Laps.Clock.ReturnCount + lapsAfterFinish.Clock.ReturnCount;

    internal ComputerDriver Driver { get; }

    /// <summary>The laps that go on now.</summary>
    internal TrackRun Run => HasFinished ? lapsAfterFinish : Laps;

    /// <summary>Puts the car somewhere at once. There it stands still.</summary>
    internal void PutAt(StandingPlace place)
    {
        Car.StandAt(place);
        Run.MoveTo(Car.Body.Position);
        Driver.BeginAt(PlaceOnRoad.ToRight);
    }

    /// <summary>Looks at where the car went in this step.</summary>
    internal void Look(float seconds)
    {
        Run.Step(Car.PreviousPosition, Car.Body.Position, Car.Forward, seconds);

        if (!HasFinished && Laps.Clock.FinishSeconds is double finish)
        {
            lapsAfterFinish.StartAtLine(Car.Body.Position);
            FinishSeconds = finish;
            Driver.BeginAt(PlaceOnRoad.ToRight);
        }
    }

    /// <summary>Goes on where the same racer of another race is now.</summary>
    internal void ContinueFrom(Racer other)
    {
        Car.ContinueFrom(other.Car);
        Laps.ContinueFrom(other.Laps);
        lapsAfterFinish.ContinueFrom(other.lapsAfterFinish);
        FinishSeconds = other.FinishSeconds;
        Driver.BeginAt(PlaceOnRoad.ToRight);
        Driver.SkipStart();
    }
}
