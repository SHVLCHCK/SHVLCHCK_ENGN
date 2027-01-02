// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Cars;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Races;
using Shvlchck.RaceViews;
using Shvlchck.Roads;
using Shvlchck.Roadsides;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A race of boxes against computer drivers, with a map, a dial and the words of a race.</summary>
internal sealed class RaceGame : Game
{
    private static readonly Vector3 CarSize = new(1.5f, 0.9f, 3.8f);
    private static readonly Color PlayerColor = new(0.25f, 0.55f, 0.95f);
    private static readonly Color DriverColor = new(0.85f, 0.3f, 0.2f);

    private readonly DriveFile drive;
    private readonly RaceTrackFile file;
    private readonly RaceWorld world;
    private readonly GameData data;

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
    private Mesh? startLine;
    private Mesh? box;
    private TrackMap? map;
    private SpeedDial? dial;
    private RaceSigns? signs;

    public RaceGame(GameStart start)
    {
        data = start.Data;
        drive = DriveFile.Load(data);
        file = RaceTrackFile.Load(data, drive.Road, [.. drive.Surfaces.Keys]);
        RaceSettings settings = RaceSettings.Load(data, "race.json");
        world = new RaceWorld(drive, file, settings, level: "easy", CarSettings.Load(data, "car.json"), start.Random);
    }

    protected override void Load(GameDevices devices)
    {
        Image pixel = new(width: 1, height: 1);
        pixel.SetPixel(0, 0, Color.White);
        white = devices.Graphics.CreateTexture(pixel);
        land = devices.Graphics.CreateMesh(CreateLandMesh());
        startLine = devices.Graphics.CreateMesh(StartLine.CreateMesh(world.Race.Track, Color.White, Color.Black));
        box = devices.Graphics.CreateMesh(MeshData.CreateBox(Vector3.One));

        Font font = Font.Load(data, "fonts/plain.json", devices.Graphics);
        map = new TrackMap(world.Race.Track, file.Map, devices.Graphics);
        dial = new SpeedDial(file.Dial, font, devices.Graphics);
        signs = new RaceSigns(file.Signs, font);
    }

    protected override void Update(StepTime time, InputState input)
    {
        CarControls controls = new(
            Throttle: input.GetStrength("move-up"),
            Brake: input.GetStrength("move-down"),
            Steering: input.GetStrength("move-right") - input.GetStrength("move-left"));
        world.Step(controls, input.WasPressed("put-back"), time.StepSeconds);
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(world.Camera.GetCamera(frame.Blend));
        frame.UseLight(sun);
        frame.UseSky(sky);
        frame.Draw(new MeshInstance(land!, white!));
        frame.Draw(new MeshInstance(startLine!, white!));

        foreach (StandingThing thing in world.Things)
        {
            DrawBox(frame, thing.Foot + new Vector3(0f, thing.Height / 2f, 0f), new Vector3(thing.Width, thing.Height, thing.Depth), thing.Rotation, file.Colors[thing.Kind]);
        }

        foreach (Racer racer in world.Race.Racers)
        {
            DrawBox(frame, Vector3.Lerp(racer.Car.PreviousPosition, racer.Car.Body.Position, frame.Blend), CarSize, racer.Car.Body.Rotation, GetColor(racer));
        }

        DrawInstruments(frame);
    }

    private void DrawInstruments(Frame frame)
    {
        map!.Draw(frame);
        map.DrawRacers(frame, world.Race, GetColor);

        Car car = world.Race.Player.Car;
        dial!.Draw(frame, car.ForwardSpeed, car.Gear);
        signs!.Draw(frame, world.Race);
    }

    private void DrawBox(Frame frame, Vector3 middle, Vector3 size, Quaternion rotation, Color color)
    {
        frame.Draw(new MeshInstance(box!, white!) { Position = middle, Scale = size, Rotation = rotation, Tint = color });
    }

    private static Color GetColor(Racer racer)
    {
        return racer.IsPlayer ? PlayerColor : DriverColor;
    }

    private MeshData CreateLandMesh()
    {
        List<MeshVertex> corners = [];

        foreach (LandTriangle triangle in world.Land.Ground.Concat(world.Land.Walls))
        {
            Color color = Color.Blend(drive.Surfaces[triangle.Surface].Color, Color.Black, triangle.IsDark ? 0.15f : 0f);
            corners.Add(new MeshVertex(triangle.First, Vector2.Zero, color));
            corners.Add(new MeshVertex(triangle.Second, Vector2.Zero, color));
            corners.Add(new MeshVertex(triangle.Third, Vector2.Zero, color));
        }

        return new MeshData([.. corners], [.. Enumerable.Range(0, corners.Count)]);
    }

    protected override void ReportState(GameState state)
    {
        world.Race.ReportState(state.AddGroup("race"));
        state.Add("putBack", world.Race.Player.PutBackCount);
    }
}
