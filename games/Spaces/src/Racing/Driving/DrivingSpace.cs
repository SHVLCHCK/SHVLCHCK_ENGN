// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Cars;
using Shvlchck.ChaseCameras;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Physics;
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
    private readonly CarSettings carSettings;
    private readonly PhysicsWorld world;
    private readonly HardestHits hits = new();
    private readonly ChaseCamera camera;
    private readonly Mesh landShape;
    private readonly Sound hitSound;

    public DrivingSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = DrivingFile.Load(tools.Data);
        carSettings = CarSettings.Load(tools.Data, DrivingFile.CarFileName);
        hitSound = Sound.Load(tools.Data, file.HitSound);

        world = new PhysicsWorld { Gravity = new Vector3(0f, -file.Gravity, 0f) };
        Land = RoadBuilder.Build(file.Road, file.Building);
        world.Add(CreateSurface(Land.Ground));
        world.Add(CreateSurface(Land.Walls));
        landShape = tools.Worlds.CreateMesh(Land.Ground.Concat(Land.Walls).Select(AddColor));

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
        StepCar(
            new CarControls(
                Throttle: input.GetStrength("move-up"),
                Brake: input.GetStrength("move-down"),
                Steering: input.GetStrength("move-right") - input.GetStrength("move-left")),
            seconds);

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
        DrawCar(frame, blend);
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
        Car.StandAt(new StandingPlace(Land.Line.GetPlace(distance).Middle, Land.Line.GetRotation(distance)));
    }

    /// <summary>The physics gets the same triangles as the picture, so the wheels stand on what the player sees.</summary>
    private Surface CreateSurface(IEnumerable<LandTriangle> triangles)
    {
        SurfaceBuilder builder = new();

        foreach (LandTriangle triangle in triangles)
        {
            builder.AddTriangle(triangle.First, triangle.Second, triangle.Third, file.Surfaces[triangle.Surface].Feel);
        }

        return builder.Build();
    }

    private (Vector3 First, Vector3 Second, Vector3 Third, Color Color) AddColor(LandTriangle triangle)
    {
        Color color = Color.Blend(file.Surfaces[triangle.Surface].Color, Color.Black, triangle.IsDark ? file.DarkPieces : 0f);
        return (triangle.First, triangle.Second, triangle.Third, color);
    }

    private void DrawCar(Frame frame, float blend)
    {
        WorldPainter worlds = tools.Worlds;
        BlocksLook look = tools.Blocks.Look;
        ChassisSettings chassis = carSettings.Chassis;
        (Vector3 Middle, Quaternion Turn) car = (
            Vector3.Lerp(Car.PreviousPosition, Car.Body.Position, blend),
            Quaternion.Slerp(Car.PreviousRotation, Car.Body.Rotation, blend));

        // The car drives toward its negative Z. The mark is on its front.
        float half = chassis.Height / 2f;
        worlds.DrawPart(frame, car, Vector3.Zero, new Vector3(chassis.Width, half, chassis.Length), look.Player);
        worlds.DrawPart(frame, car, new Vector3(0f, half, chassis.Length * 0.1f), new Vector3(chassis.Width * 0.8f, half, chassis.Length * 0.45f), look.Player);
        worlds.DrawPart(frame, car, new Vector3(0f, 0f, -chassis.Length / 2f), new Vector3(chassis.Width * 0.7f, half * 0.4f, 0.1f), look.Mark);

        // A box that turns shows better than a round wheel how fast it is.
        float side = carSettings.Wheels.Radius * MathF.Sqrt(2f);

        foreach (Wheel wheel in Car.Wheels)
        {
            worlds.DrawBox(
                frame,
                car.Middle + Vector3.Transform(wheel.PlaceInCar, car.Turn),
                new Vector3(0.3f, side, side),
                file.Wheels,
                car.Turn * wheel.RotationInCar);
        }
    }
}
