// 270101_code
// 270101_documentation
using System.Numerics;
using System.Text.Json.Serialization;
using Shvlchck.Cars;
using Shvlchck.Core;
using Shvlchck.Physics;
using Shvlchck.Roads;

namespace Shvlchck.Races.Tests;

/// <summary>A track for the tests. Its files have the roads of the game Roadworks: a wide one, one between houses, and one in the hills.</summary>
internal sealed class TestTrack
{
    private static readonly Dictionary<string, SurfaceMaterial> Materials = new()
    {
        ["asphalt"] = new() { Friction = 1f, RollingResistance = 0.01f, Bounciness = 0.1f },
        ["cobbles"] = new() { Friction = 0.9f, RollingResistance = 0.02f, Bounciness = 0.1f },
        ["gravel"] = new() { Friction = 0.75f, RollingResistance = 0.05f, Bounciness = 0.1f },
        ["curb"] = new() { Friction = 0.9f, RollingResistance = 0.02f, Bounciness = 0.1f },
        ["gutter"] = new() { Friction = 0.9f, RollingResistance = 0.02f, Bounciness = 0.1f },
        ["grass"] = new() { Friction = 0.65f, RollingResistance = 0.12f, Bounciness = 0.1f },
        ["paving"] = new() { Friction = 0.85f, RollingResistance = 0.03f, Bounciness = 0.1f },
        ["concrete"] = new() { Friction = 0.3f, RollingResistance = 0.05f, Bounciness = 0.3f },
        ["plaster"] = new() { Friction = 0.3f, RollingResistance = 0.05f, Bounciness = 0.3f },
        ["brick"] = new() { Friction = 0.3f, RollingResistance = 0.05f, Bounciness = 0.3f },
        ["slate"] = new() { Friction = 0.3f, RollingResistance = 0.05f, Bounciness = 0.3f },
    };

    private static readonly RoadBuildSettings Building = new()
    {
        PieceLength = 2f,
        EdgeWidth = 1f,
        LeastInnerRadius = 4f,
        LeastGap = 6f,
        SteepestSlope = 0.25f,
        WallHeight = 0.9f,
        WallThickness = 0.4f,
        WallSurface = "concrete",
        WallDepth = 3f,
        FieldSize = 8f,
        LandMargin = 60f,
        HillDistance = 40f,
        FenceHeight = 2.5f,
        FenceSurface = "concrete",
    };

    private readonly Surface ground;
    private readonly Surface walls;

    private TestTrack(string name)
    {
        using GameData data = GameData.OpenFolder(DataFolder);
        TrackFile file = data.Read($"tracks/{name}.json", TrackFile.Format);
        Settings = file.Track;
        Land land = RoadBuilder.Build(file.Road, Building);
        Track = CreateTrack(land, file.Track);
        ground = CreateSurface(land.Ground);
        walls = CreateSurface(land.Walls);
    }

    /// <summary>The tracks by their names. Building one takes a while, and all races can share it.</summary>
    public static IReadOnlyDictionary<string, TestTrack> All { get; } =
        ((string[])["meadow-loop", "old-town", "ridge-road"]).ToDictionary(name => name, name => new TestTrack(name));

    public static string DataFolder => Path.Combine(AppContext.BaseDirectory, "Data");

    public TrackSettings Settings { get; }

    public RaceTrack Track { get; }

    public static RaceTrack CreateTrack(Land land, TrackSettings settings)
    {
        return new RaceTrack(land, settings, surface => Materials[surface].Friction);
    }

    /// <summary>A world with the ground and the walls of this track, and without a car.</summary>
    public PhysicsWorld CreateWorld()
    {
        PhysicsWorld world = new()
        {
            Gravity = new Vector3(0f, -14f, 0f),
            SlowestBounce = 1.5f,
            BodyFriction = 0.2f,
            BodyBounciness = 0.2f,
        };
        world.Add(ground);
        world.Add(walls);
        return world;
    }

    private static Surface CreateSurface(IEnumerable<LandTriangle> triangles)
    {
        SurfaceBuilder builder = new();

        foreach (LandTriangle triangle in triangles)
        {
            builder.AddTriangle(triangle.First, triangle.Second, triangle.Third, Materials[triangle.Surface]);
        }

        return builder.Build();
    }
}

/// <summary>The file of a track in these tests.</summary>
internal sealed record TrackFile
{
    public static DataFormat<TrackFile> Format { get; } = new(
        "track", version: 1, "A track of the tests.", TrackFileJson.Default.TrackFile);

    [DataValue("The start line and the checkpoints.")]
    public required TrackSettings Track { get; init; }

    [DataValue("The road and the land around it.")]
    public required RoadPlan Road { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(TrackFile))]
internal sealed partial class TrackFileJson : JsonSerializerContext;
