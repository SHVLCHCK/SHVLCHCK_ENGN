// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Tracks;
using Shvlchck.Physics;

namespace Shvlchck.Games.Roadworks;

/// <summary>One car in the test area or on a track. It needs no window, and knows nothing about keys or pictures.</summary>
internal sealed class Drive
{
    private readonly WorldFile world;

    /// <param name="car">The car.</param>
    /// <param name="world">The rules of the world.</param>
    /// <param name="rules">The rules for laps. They count only on a track.</param>
    /// <param name="place">Where to drive.</param>
    public Drive(CarSettings car, WorldFile world, RulesFile rules, IDrivingPlace place)
    {
        this.world = world;
        Place = place;
        Laps = place is Track track ? new LapRun(track, rules) : null;
        World = new PhysicsWorld { Gravity = new Vector3(0f, -world.Gravity, 0f), SlowestBounce = world.SlowestBounce };

        foreach (Surface surface in place.Surfaces)
        {
            World.Add(surface);
        }

        Car = new Car(car, World);
        PutCarAt(place.Start);
    }

    public IDrivingPlace Place { get; }

    /// <summary>The laps and their times, or null in the test area.</summary>
    public LapRun? Laps { get; }

    public PhysicsWorld World { get; }

    public Car Car { get; }

    /// <summary>How often the car was put back, whether by the player or because it fell out of the world.</summary>
    public int PutBackCount { get; private set; }

    /// <summary>Plays one step of the game.</summary>
    public void Step(in CarControls controls, float seconds)
    {
        float smallStep = seconds / world.SmallSteps;
        Vector3 before = Car.Body.Position;
        Car.BeginStep();

        for (int step = 0; step < world.SmallSteps; step++)
        {
            Car.Push(controls, smallStep);
            World.Step(smallStep);
        }

        Laps?.Step(before, Car.Body.Position, Car.Forward, seconds);

        if (Car.Body.Position.Y < Place.LowestHeight - world.FallDepth)
        {
            PutBack();
        }
    }

    /// <summary>Puts the car back to where it left the road, or to the start when it has not begun a lap. The clock goes on.</summary>
    public void PutBack()
    {
        PutCarAt(Place is Track track && Laps?.ReturnDistance is float distance ? track.GetStandingPlace(distance) : Place.Start);
        PutBackCount++;
    }

    /// <summary>Puts the car back to the start and forgets the lap.</summary>
    public void StartAgain()
    {
        PutCarAt(Place.Start);
        Laps?.StartAgain();
    }

    /// <summary>
    /// Goes on where another drive is now, with the values of this one. When the shape of a track has changed, the car goes on at
    /// the closest place on the new road, and the lap begins again.
    /// </summary>
    public void TakeOver(Drive other)
    {
        Body body = other.Car.Body;

        if (Place.HasSameShapeAs(other.Place))
        {
            Car.PlaceAt(body.Position, body.Rotation);
            Car.Body.Velocity = body.Velocity;
            Car.Body.Spin = body.Spin;
            PutBackCount = other.PutBackCount;

            if (Laps is not null && other.Laps is not null)
            {
                Laps.TakeOver(other.Laps);
            }
        }
        else if (Place is Track track && other.Place is Track)
        {
            PutCarAt(track.GetStandingPlace(track.Line.FindNearest(body.Position).Place.Distance));
        }
    }

    private void PutCarAt(StandingPlace place)
    {
        Vector3 up = Vector3.Transform(Vector3.UnitY, place.Rotation);
        Car.PlaceAt(place.Ground + (up * Car.GetStandingHeight()), place.Rotation);
    }
}
