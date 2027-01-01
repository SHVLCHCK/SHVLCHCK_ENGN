// 270101_code
// 270101_documentation
using Shvlchck.Audio;
using Shvlchck.Cars;
using Shvlchck.ChaseCameras;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Physics;
using Shvlchck.Placeholders;
using Shvlchck.Roads;

namespace Shvlchck.Games.Spaces.Racing.Driving;

/// <summary>A block car on a road that goes around, with a camera behind it.</summary>
internal sealed class DrivingSpace : ISpace, IDisposable
{
    private const float KilometersPerHour = 3.6f;

    /// <summary>A car that is so far below the land has fallen out of the world.</summary>
    private const float DeepestFall = 5f;

    private readonly SpaceTools tools;
    private readonly DrivingFile file;
    private readonly RoadWorld roads;
    private readonly PhysicsWorld world;
    private readonly HardestHits hits = new();
    private readonly ChaseCamera camera;
    private readonly Mesh landShape;
    private readonly Sound hitSound;

    public DrivingSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = DrivingFile.Load(tools.Data);
        CarSettings carSettings = CarSettings.Load(tools.Data, DrivingFile.CarFileName);
        roads = new RoadWorld(tools.Worlds, file.Surfaces, file.DarkPieces, carSettings, file.Wheels, tools.Blocks.Look.Mark);
        hitSound = Sound.Load(tools.Data, file.HitSound);

        Land = RoadBuilder.Build(file.Road, file.Building);
        world = RoadWorld.CreateWorld(file.Gravity, roads.CreateSurface(Land.Ground), roads.CreateSurface(Land.Walls));
        landShape = roads.CreatePicture(Land);

        Car = new Car(carSettings, world);
        PutCarOnRoad(distance: 0f);
        camera = new ChaseCamera(file.Camera, Car.Body.Position, Car.Forward);
    }

    public Land Land { get; }

    public Car Car { get; }

    /// <summary>Where on the road the car is, and how far beside its middle.</summary>
    public RoadPosition PlaceOnRoad => Land.Line.FindNearest(Car.Body.Position);

    public string TopText => (PlaceOnRoad.IsOnRoad ? file.TopText : file.BesideText).Fill(
        ("speed", MathF.Round(MathF.Abs(Car.ForwardSpeed) * KilometersPerHour)),
        ("gear", Car.Gear));

    public string HelpText => file.HelpText;

    public void Step(InputState input)
    {
        float seconds = 1f / tools.StepsPerSecond;
        StepCar(CarControls.Read(input, "move-up", "move-down", "move-left", "move-right"), seconds);

        if (input.WasPressed("use") || Car.Body.Position.Y < Land.LowestHeight - DeepestFall)
        {
            PutCarOnRoad(PlaceOnRoad.Place.Distance);
            camera.JumpTo(Car.Body.Position, Car.Forward);
        }

        camera.Follow(Car.Body.Position, Car.Forward, Car.Body.Velocity, world, seconds);

        if (hits.Get(HitKind.Wall).Strength > file.SoftestHit)
        {
            tools.Mixer.PlayEffect(hitSound);
        }
    }

    public void Draw(Frame frame, float blend)
    {
        frame.UseCamera(camera.GetCamera(blend));
        tools.Worlds.UseDaylight(frame);
        frame.Draw(new MeshInstance(landShape, tools.Worlds.White));
        roads.DrawCar(frame, Car, tools.Blocks.Look.Player, blend);
    }

    public void ReportState(GameState state)
    {
        RoadPosition place = PlaceOnRoad;
        state.Add("speed", Car.ForwardSpeed);
        state.Add("gear", Car.Gear);
        state.Add("wayAlongRoad", place.Place.Distance);
        state.Add("toRight", place.ToRight);
        state.Add("isOnRoad", place.IsOnRoad);
    }

    public void Dispose()
    {
        landShape.Dispose();
    }

    /// <summary>Several small steps of the physics in one step of the game keep the springs calm.</summary>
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

    private void PutCarOnRoad(float distance)
    {
        Car.StandAt(new StandingPlace(Land.Line.GetPlace(distance).Center, Land.Line.GetRotation(distance)));
    }
}
