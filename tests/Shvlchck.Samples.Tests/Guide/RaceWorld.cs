// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Cars;
using Shvlchck.ChaseCameras;
using Shvlchck.Core;
using Shvlchck.Physics;
using Shvlchck.Races;
using Shvlchck.Roads;
using Shvlchck.Roadsides;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A race on the road of <see cref="DriveWorld"/>, with things beside it. It draws nothing.</summary>
internal sealed class RaceWorld
{
    private readonly PhysicsWorld world;

    public RaceWorld(DriveFile drive, RaceTrackFile file, RaceSettings settings, string level, CarSettings car, RandomNumbers random)
    {
        Land = RoadBuilder.Build(drive.Road, drive.Building);
        Things = RoadsidePlanner.Place(file.Roadside, drive.Road, Land);

        world = new PhysicsWorld { Gravity = new Vector3(0f, -drive.Gravity, 0f) };
        world.Add(BuildSurface(drive, Land.Ground));
        world.Add(BuildSurface(drive, Land.Walls));
        world.Add(BuildSurface(drive, RoadsidePlanner.CreateSolidParts(file.Roadside, Things)));

        RaceTrack track = new(Land, file.Track, surface => drive.Surfaces[surface].Feel.Friction);
        Race = new Race(settings, level, track, car, world, random);
        Camera = new ChaseCamera(drive.Camera, Race.Player.Car.Body.Position, Race.Player.Car.Forward);
    }

    public Land Land { get; }

    public IReadOnlyList<StandingThing> Things { get; }

    public Race Race { get; }

    public ChaseCamera Camera { get; }

    public void Step(CarControls controls, bool isPutBack, float seconds)
    {
        Racer player = Race.Player;
        int before = player.PutBackCount;
        Race.Step(controls, seconds);

        if (isPutBack)
        {
            Race.PutBack(player);
        }

        // The race also puts a car back that fell out of the world.
        if (player.PutBackCount != before)
        {
            Camera.JumpTo(player.Car.Body.Position, player.Car.Forward);
        }

        Camera.Follow(player.Car.Body.Position, player.Car.Forward, player.Car.Body.Velocity, world, seconds);
    }

    private static Surface BuildSurface(DriveFile drive, IEnumerable<LandTriangle> triangles)
    {
        SurfaceBuilder builder = new();

        foreach (LandTriangle triangle in triangles)
        {
            builder.AddTriangle(triangle.First, triangle.Second, triangle.Third, drive.Surfaces[triangle.Surface].Feel);
        }

        return builder.Build();
    }
}
