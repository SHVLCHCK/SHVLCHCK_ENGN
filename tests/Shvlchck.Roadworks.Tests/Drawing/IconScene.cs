// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Cars;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Roadworks.Art;
using Shvlchck.Games.Roadworks.Drawing;
using Shvlchck.Games.Roadworks.Effects;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Graphics;
using Shvlchck.Physics;

namespace Shvlchck.Roadworks.Tests.Drawing;

/// <summary>The scene on the icon of the game: the yellow buggy with its driver between two traffic cones, on blue ground.</summary>
internal sealed class IconScene(GameStart start) : Game
{
    private static readonly Color Ground = new(0.3f, 0.58f, 0.66f);
    private static readonly SurfaceMaterial GroundMaterial = new() { Friction = 1f, RollingResistance = 0f, Bounciness = 0f };
    private static readonly Vector3[] ConePlaces = [new(-1.95f, 0f, -1.15f), new(2.5f, 0f, 0.7f)];

    private readonly GameFiles files = GameFiles.Read(start.Data);
    private readonly DriverMotion driver = new();
    private Car? car;
    private CarPicture? carPicture;
    private Texture? white;
    private Mesh? ground;
    private Mesh? cone;

    private readonly Light sun = new()
    {
        Direction = new Vector3(0.55f, -1f, 0.5f),
        Color = new Color(1f, 0.97f, 0.9f),
        Strength = 0.75f,
        AmbientStrength = 0.45f,
    };

    protected override void Load(GameDevices devices)
    {
        car = CreateStandingCar(files.Car);
        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, Color.White);
        white = devices.Graphics.CreateTexture(pixel);
        carPicture = new CarPicture(devices.Graphics, white, files.Buggy, files.Car);
        ground = devices.Graphics.CreateMesh(MeshData.CreateBox(new Vector3(400f, 1f, 400f)));
        ThingKind coneKind = files.Scenery.Kinds.Values.First(kind => kind.Shape == ThingShape.Cone);
        cone = devices.Graphics.CreateMesh(ThingShapes.Create(coneKind, coneKind.Colors[0], new RandomNumbers(1)).CreateMesh());
    }

    protected override void Update(StepTime time, InputState input)
    {
        // Nothing moves on an icon.
    }

    protected override void Draw(Frame frame)
    {
        Camera camera = new() { View = CameraView.Perspective, FieldOfView = 0.5f };
        camera.LookFrom(new Vector3(-4.9f, 3.3f, -6.9f), new Vector3(-0.05f, 0.6f, -0.05f));
        frame.UseCamera(camera);
        frame.UseLight(sun);
        frame.Clear(Ground);
        frame.Draw(new MeshInstance(ground!, white!) { Position = new Vector3(0f, -0.5f, 0f), Tint = Ground });

        foreach (Vector3 place in ConePlaces)
        {
            frame.Draw(new MeshInstance(cone!, white!) { Position = place, Scale = new Vector3(1.1f) });
        }

        carPicture!.Draw(frame, car!, driver, files.Colors.Colors[0].Color, isHero: true, blend: 1f);
    }

    /// <summary>Lets the car stand for a second, so that its springs carry it.</summary>
    private static Car CreateStandingCar(CarSettings settings)
    {
        SurfaceBuilder builder = new();
        builder.AddTriangle(new Vector3(-50f, 0f, 50f), new Vector3(50f, 0f, 50f), new Vector3(0f, 0f, -50f), GroundMaterial);
        PhysicsWorld world = new() { Gravity = new Vector3(0f, -9.81f, 0f) };
        world.Add(builder.Build());
        Car car = new(settings, world);
        car.StandAt(new StandingPlace(Vector3.Zero, Quaternion.Identity));

        for (int step = 0; step < 240; step++)
        {
            car.BeginStep();
            car.Drive(new CarControls(0f, 0f, -0.6f), 1f / 240f);
            world.Step(1f / 240f);
        }

        return car;
    }
}
