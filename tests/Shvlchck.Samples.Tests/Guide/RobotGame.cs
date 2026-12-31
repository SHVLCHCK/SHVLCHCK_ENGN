// 261231_code
// 261231_documentation
using System.Numerics;
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.JointedFigures;
using Shvlchck.MapRooms;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A robot of plain blocks walks through a room in 3D that is made from a map. It carries the only strong light.</summary>
internal sealed class RobotGame : Game
{
    private const int StepsPerSecond = 60;
    private const float RobotTilesHigh = 1.2f;

    private readonly GameData data;
    private readonly RobotFile file;
    private readonly TileMap map;
    private readonly Walker walker;
    private readonly FollowCamera camera;
    private RoomMeshes? room;
    private SoftSpot? shadow;
    private JointedActor? robot;
    private int footsteps;

    public RobotGame(GameStart start)
    {
        data = start.Data;
        file = data.Read("robot.json", RobotFile.Format);
        map = TileMap.Load(data, "robot.json", file.Map, "map");
        map.IsSolidAboveAndBelow = true;
        walker = new Walker(map, file.Walk, map.FindMarks("robot").First().Middle, StepsPerSecond);
        camera = new FollowCamera(file.Camera, RoomShapes.ToWorld(walker.Feet));
    }

    protected override void Load(GameDevices devices)
    {
        PictureShelf pictures = new(data, devices.Graphics);
        pictures.Prepare(file.Look.ListPictures());
        room = new RoomMeshes(RoomShapes.Build(map, file.Look), pictures, devices.Graphics);
        shadow = new SoftSpot(devices.Graphics);

        JointedFigure figure = JointedFigure.Load(data, "figures/robot.json", "figures/robot-movements.json", devices.Graphics);
        robot = new JointedActor(figure, "stand", RoomShapes.ToWorld(walker.Feet), Vector2.UnitY, RobotTilesHigh);
    }

    protected override void Update(StepTime time, InputState input)
    {
        Vector2 way = new(
            input.GetStrength("move-right") - input.GetStrength("move-left"),
            input.GetStrength("move-up") - input.GetStrength("move-down"));
        walker.Step(way);

        Vector3 feet = RoomShapes.ToWorld(walker.Feet);
        camera.Follow(feet, time.StepSeconds);

        if (robot is not null)
        {
            robot.Player.Play(walker.Velocity.Length() > 0.3f ? "walk" : "stand");
            robot.Step(feet, RoomShapes.ToGround(walker.Facing.GetDirection()), time.StepSeconds);
            footsteps += robot.Player.HasReached("right-foot-down") || robot.Player.HasReached("left-foot-down") ? 1 : 0;
        }
    }

    protected override void Draw(Frame frame)
    {
        Camera view = camera.GetCamera(frame.Blend);
        Vector3 feet = RoomShapes.ToWorld(Vector2.Lerp(walker.PreviousFeet, walker.Feet, frame.Blend));
        frame.Clear(Color.Black);
        frame.UseCamera(view);
        frame.UseLight(new Light { Direction = new Vector3(0.3f, -1f, -0.4f), Strength = 0.2f, AmbientStrength = 0.3f, HasShadows = false });
        frame.Draw(new Lamp(5f) { Position = feet + (Vector3.UnitY * RobotTilesHigh), Color = new Color(1f, 0.85f, 0.6f), Strength = 1.5f });

        room!.Draw(frame);
        shadow!.Draw(frame, feet, size: new Vector2(0.9f, 0.5f), darkness: 0.5f, away: camera.UpOnScreen);
        robot!.Draw(frame, frame.Blend, feet, view);
    }

    protected override void ReportState(GameState state)
    {
        state.Add("x", walker.Feet.X);
        state.Add("y", walker.Feet.Y);
        state.Add("footsteps", footsteps);
    }
}

/// <summary>The contents of <c>robot.json</c>.</summary>
internal sealed record RobotFile
{
    public static DataFormat<RobotFile> Format { get; } = new("robot", version: 1, "A room with a robot.", RobotJson.Default.RobotFile);

    [DataValue("The camera, which follows the robot.")]
    public required FollowCameraSettings Camera { get; init; }

    [DataValue("How the robot walks.")]
    public required WalkSettings Walk { get; init; }

    [DataValue("How the room looks.")]
    public required RoomLook Look { get; init; }

    [DataValue("The room, seen from above.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(RobotFile))]
internal sealed partial class RobotJson : JsonSerializerContext;
