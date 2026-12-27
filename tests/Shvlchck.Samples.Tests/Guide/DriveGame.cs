// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Cars;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Roads;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A car of boxes on a road, seen from behind.</summary>
internal sealed class DriveGame : Game
{
    private static readonly Vector3 BoxSize = new(1.5f, 0.6f, 3.8f);
    private static readonly Color BoxColor = new(0.85f, 0.3f, 0.2f);
    private static readonly Color WheelColor = new(0.15f, 0.15f, 0.17f);

    private readonly DriveFile file;
    private readonly CarSettings carSettings;
    private readonly DriveWorld world;

    private readonly Light sun = new()
    {
        Direction = new Vector3(0.5f, -1f, -0.4f),
        Strength = 0.7f,
        AmbientStrength = 0.4f,
    };

    private readonly Sky sky = new()
    {
        TopColor = new Color(0.3f, 0.55f, 0.85f),
        HorizonColor = new Color(0.8f, 0.88f, 0.92f),
        GroundColor = new Color(0.55f, 0.65f, 0.5f),
    };

    private Texture? white;
    private Mesh? land;
    private Mesh? box;
    private Mesh? wheel;

    public DriveGame(GameStart start)
    {
        file = DriveFile.Load(start.Data);
        carSettings = CarSettings.Load(start.Data, "car.json");
        world = new DriveWorld(file, carSettings);
    }

    protected override void Load(GameDevices devices)
    {
        Image pixel = new(width: 1, height: 1);
        pixel.SetPixel(0, 0, Color.White);
        white = devices.Graphics.CreateTexture(pixel);
        land = devices.Graphics.CreateMesh(CreateLandMesh());
        box = devices.Graphics.CreateMesh(MeshData.CreateBox(BoxSize));
        float height = carSettings.Wheels.Radius * 1.5f;
        wheel = devices.Graphics.CreateMesh(MeshData.CreateBox(new Vector3(0.3f, height, height)));
    }

    protected override void Update(StepTime time, InputState input)
    {
        CarControls controls = new(
            Throttle: input.GetStrength("move-up"),
            Brake: input.GetStrength("move-down"),
            Steering: input.GetStrength("move-right") - input.GetStrength("move-left"));
        world.Step(controls, time.StepSeconds);

        if (input.WasPressed("put-back"))
        {
            world.PutBack();
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(world.Camera.GetCamera(frame.Blend));
        frame.UseLight(sun);
        frame.UseSky(sky);
        frame.Draw(new MeshInstance(land!, white!));
        DrawCar(frame);
    }

    /// <summary>The mesh has the same triangles as the physics, so the wheels stand on what the player sees.</summary>
    private MeshData CreateLandMesh()
    {
        List<MeshVertex> corners = [];

        foreach (LandTriangle triangle in world.Land.Ground.Concat(world.Land.Walls))
        {
            Color color = Color.Blend(file.Surfaces[triangle.Surface].Color, Color.Black, triangle.IsDark ? 0.15f : 0f);
            corners.Add(new MeshVertex(triangle.First, Vector2.Zero, color));
            corners.Add(new MeshVertex(triangle.Second, Vector2.Zero, color));
            corners.Add(new MeshVertex(triangle.Third, Vector2.Zero, color));
        }

        return new MeshData([.. corners], [.. Enumerable.Range(0, corners.Count)]);
    }

    private void DrawCar(Frame frame)
    {
        Car car = world.Car;
        Vector3 position = Vector3.Lerp(car.PreviousPosition, car.Body.Position, frame.Blend);
        Quaternion rotation = Quaternion.Slerp(car.PreviousRotation, car.Body.Rotation, frame.Blend);
        frame.Draw(new MeshInstance(box!, white!) { Position = position, Rotation = rotation, Tint = BoxColor });

        foreach (Wheel each in car.Wheels)
        {
            frame.Draw(new MeshInstance(wheel!, white!)
            {
                Position = position + Vector3.Transform(each.PlaceInCar, rotation),
                Rotation = rotation * each.RotationInCar,
                Tint = WheelColor,
            });
        }
    }

    protected override void ReportState(GameState state)
    {
        RoadPosition onRoad = world.Land.Line.FindNearest(world.Car.Body.Position);
        state.Add("speed", world.Car.ForwardSpeed);
        state.Add("gear", world.Car.Gear);
        state.Add("wayAlongRoad", onRoad.Place.Distance);
        state.Add("toRight", onRoad.ToRight);
        state.Add("isOnRoad", onRoad.IsOnRoad);
        state.Add("laps", world.Laps);
        state.Add("hitOnWall", world.HitOnWall);
    }
}
