// 270101_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Cars;
using Shvlchck.ChaseCameras;
using Shvlchck.Physics;
using Shvlchck.Roads;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A car on a road that goes around, with a camera behind it and laps. It draws nothing.</summary>
internal sealed class DriveWorld
{
    private readonly DriveFile file;
    private readonly PhysicsWorld world;
    private readonly HardestHits hits = new();
    private readonly IReadOnlyList<RoadGate> gates;

    // The gate that the car must pass next. Number 0 is the line where a lap begins and ends.
    private int nextGate = 1;

    public DriveWorld(DriveFile file, CarSettings carSettings)
    {
        this.file = file;
        world = new PhysicsWorld { Gravity = new Vector3(0f, -file.Gravity, 0f) };
        Land = RoadBuilder.Build(file.Road, file.Building);
        world.Add(BuildSurface(Land.Ground));
        world.Add(BuildSurface(Land.Walls));

        Car = new Car(carSettings, world);
        gates = RoadGate.CreateEvenly(Land.Line, firstDistance: 0f, file.Gates, reachBeside: 3f);
        PutCarOnRoad(distance: 0f);
        Camera = new ChaseCamera(file.Camera, Car.Body.Position, Car.Forward);
    }

    public Land Land { get; }

    public Car Car { get; }

    public ChaseCamera Camera { get; }

    public int Laps { get; private set; }

    /// <summary>Gets how hard the car hit a wall in this step, for a sound.</summary>
    public float HitOnWall => hits.Get(HitKind.Wall).Strength;

    public void Step(CarControls controls, float seconds)
    {
        Vector3 before = Car.Body.Position;
        StepCar(controls, seconds);
        CountLap(before, Car.Body.Position);

        if (Car.Body.Position.Y < Land.LowestHeight - 5f)
        {
            PutBack();
        }

        Camera.Follow(Car.Body.Position, Car.Forward, Car.Body.Velocity, world, seconds);
    }

    /// <summary>Puts the car on the middle of the road, at the place that is nearest to it.</summary>
    public void PutBack()
    {
        PutCarOnRoad(Land.Line.FindNearest(Car.Body.Position).Place.Distance);
        Camera.JumpTo(Car.Body.Position, Car.Forward);
    }

    private void StepCar(CarControls controls, float seconds)
    {
        float smallStep = seconds / file.SmallSteps;
        Car.BeginStep();
        hits.Clear();

        for (int step = 0; step < file.SmallSteps; step++)
        {
            Car.Drive(controls, smallStep);
            world.Step(smallStep);
            hits.Add(Car.Body.Contacts);
        }
    }

    private void CountLap(Vector3 before, Vector3 after)
    {
        if (!gates[nextGate].IsCrossed(before, after, out _))
        {
            return;
        }

        if (nextGate == 0)
        {
            Laps++;
        }

        nextGate = (nextGate + 1) % gates.Count;
    }

    private void PutCarOnRoad(float distance)
    {
        RoadPlace place = Land.Line.GetPlace(distance);
        Car.StandAt(new StandingPlace(place.Center, Land.Line.GetRotation(distance)));
    }

    private Surface BuildSurface(IEnumerable<LandTriangle> triangles)
    {
        SurfaceBuilder builder = new();

        foreach (LandTriangle triangle in triangles)
        {
            builder.AddTriangle(triangle.First, triangle.Second, triangle.Third, file.Surfaces[triangle.Surface].Feel);
        }

        return builder.Build();
    }
}
