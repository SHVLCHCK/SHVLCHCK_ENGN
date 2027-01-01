// 261231_code
// 261231_documentation
using System.Numerics;
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Physics;

namespace Shvlchck.Games.Spaces.Physics.BallsAndPlatforms;

/// <summary>The contents of <c>placeholder_balls.json</c>.</summary>
internal sealed record BallsFile
{
    public const string FileName = "physics/balls-and-platforms/placeholder_balls.json";

    public static DataFormat<BallsFile> Format { get; } = new(
        "balls", version: 1, "Balls that roll over ground, a slope and a moving platform.", BallsJson.Default.BallsFile);

    [DataValue("How fast things fall.", Minimum = 1, Maximum = 100)]
    public required float Gravity { get; init; }

    [DataValue("How much faster the player's ball gets in each second while it is pushed.", Minimum = 0.1, Maximum = 100)]
    public required float Push { get; init; }

    [DataValue("The highest speed of a ball.", Minimum = 1, Maximum = 200)]
    public required float HighestSpeed { get; init; }

    [DataValue("The ball of the player.")]
    public required BallPlace Player { get; init; }

    [DataValue("The other balls.")]
    public required IReadOnlyList<BallPlace> Balls { get; init; }

    [DataValue("The pieces of ground. Everything that balls roll across without a gap is one piece.")]
    public required IReadOnlyList<GroundPiece> Grounds { get; init; }

    [DataValue("How the ground, the platform and the walls feel.")]
    public required SurfaceMaterial Feel { get; init; }

    [DataValue("The platform.")]
    public required PlatformWay Platform { get; init; }

    [DataValue("Blocks that stop balls.")]
    public required IReadOnlyList<WorldBlock> Walls { get; init; }

    [DataValue("Blocks that push balls away.")]
    public required IReadOnlyList<WorldBlock> Bumpers { get; init; }

    [DataValue("How fast a ball is after it has touched such a block.", Minimum = 1, Maximum = 100)]
    public required float BumperSpeed { get; init; }

    [DataValue("The field that counts the balls in it.")]
    public required WorldBlock Goal { get; init; }

    [DataValue("A ball that is below this height comes back to its place.", Minimum = -100, Maximum = 0)]
    public required float LowestHeight { get; init; }

    [DataValue("The camera, which follows the ball of the player.")]
    public required FollowCameraSettings Camera { get; init; }

    [DataValue("The sound when a ball is pushed away, or hits another one hard.", FileExtension = ".wav")]
    public required string HitSound { get; init; }

    [DataValue("How hard two balls have to hit each other at least to be heard.", Minimum = 0, Maximum = 100)]
    public required float SoftestHit { get; init; }

    [DataValue("The sound when a ball comes into the field.", FileExtension = ".wav")]
    public required string GoalSound { get; init; }

    [DataValue("The sound when a ball falls down.", FileExtension = ".wav")]
    public required string FallSound { get; init; }

    [DataValue("The line at the top. {inside} becomes the number of balls in the field, and {all} that of all balls.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string HelpText { get; init; }
}

/// <summary>A ball at the beginning.</summary>
internal sealed record BallPlace
{
    [DataValue("Its middle.")]
    public required WorldPlace Middle { get; init; }

    [DataValue("How far it is from its middle to its edge.", Minimum = 0.1, Maximum = 5)]
    public required float Radius { get; init; }
}

/// <summary>A piece of ground that is as deep everywhere, and goes up and down from left to right.</summary>
internal sealed record GroundPiece
{
    [DataValue("Where its far side is, as Z.", Minimum = -1000, Maximum = 1000)]
    public required float Far { get; init; }

    [DataValue("Where its near side is, as Z.", Minimum = -1000, Maximum = 1000)]
    public required float Near { get; init; }

    [DataValue("How high its lower side is.", Minimum = -1000, Maximum = 1000)]
    public required float Bottom { get; init; }

    [DataValue("The points of its upper side from left to right.")]
    public required IReadOnlyList<GroundPoint> Points { get; init; }

    [DataValue("Its color.")]
    public required Color Color { get; init; }

    /// <summary>Gives its triangles, which share whole edges, so that no ball feels where one ends. Their corners run counterclockwise.</summary>
    public IEnumerable<(Vector3 First, Vector3 Second, Vector3 Third)> CreateTriangles()
    {
        GroundPoint left = Points[0];
        GroundPoint right = Points[^1];
        return Points.Zip(Points.Skip(1))
            .SelectMany(pair => CreatePart(pair.First, pair.Second))
            .Concat(CreateSide(At(left.X, Bottom, Far), At(left.X, Bottom, Near), At(left.X, left.Height, Near), At(left.X, left.Height, Far)))
            .Concat(CreateSide(At(right.X, Bottom, Near), At(right.X, Bottom, Far), At(right.X, right.Height, Far), At(right.X, right.Height, Near)));
    }

    /// <summary>The upper side, the near side and the far side between two points.</summary>
    private IEnumerable<(Vector3 First, Vector3 Second, Vector3 Third)> CreatePart(GroundPoint from, GroundPoint to)
    {
        return
        [
            .. CreateSide(At(from.X, from.Height, Near), At(to.X, to.Height, Near), At(to.X, to.Height, Far), At(from.X, from.Height, Far)),
            .. CreateSide(At(from.X, Bottom, Near), At(to.X, Bottom, Near), At(to.X, to.Height, Near), At(from.X, from.Height, Near)),
            .. CreateSide(At(to.X, Bottom, Far), At(from.X, Bottom, Far), At(from.X, from.Height, Far), At(to.X, to.Height, Far)),
        ];
    }

    private static (Vector3 First, Vector3 Second, Vector3 Third)[] CreateSide(Vector3 first, Vector3 second, Vector3 third, Vector3 fourth)
    {
        return [(first, second, third), (first, third, fourth)];
    }

    private static Vector3 At(float x, float height, float z)
    {
        return new Vector3(x, height, z);
    }
}

/// <summary>A point of the ground, seen from the side.</summary>
internal sealed record GroundPoint
{
    [DataValue("To the right.", Minimum = -1000, Maximum = 1000)]
    public required float X { get; init; }

    [DataValue("How high the ground is there.", Minimum = -1000, Maximum = 1000)]
    public required float Height { get; init; }
}

/// <summary>A platform that goes to and fro.</summary>
internal sealed record PlatformWay
{
    [DataValue("How wide, high and deep it is.")]
    public required WorldPlace Size { get; init; }

    [DataValue("Its middle at one end of its way.")]
    public required WorldPlace From { get; init; }

    [DataValue("Its middle at the other end.")]
    public required WorldPlace To { get; init; }

    [DataValue("How many seconds one way takes.", Minimum = 0.5, Maximum = 60)]
    public required float SecondsPerWay { get; init; }

    [DataValue("How many seconds it waits at each end.", Minimum = 0, Maximum = 60)]
    public required float SecondsToWait { get; init; }

    [DataValue("Its color.")]
    public required Color Color { get; init; }

    /// <summary>Finds its middle at a moment. It starts and stops gently, because balls slide on a platform that starts with a jerk.</summary>
    public Vector3 FindPlace(float seconds)
    {
        float whole = SecondsPerWay + SecondsToWait;
        float inRound = seconds % (2f * whole);
        float share = Math.Clamp((inRound % whole) / SecondsPerWay, 0f, 1f);
        share = share * share * (3f - (2f * share));
        return Vector3.Lerp(From.ToVector(), To.ToVector(), inRound < whole ? share : 1f - share);
    }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(BallsFile))]
internal sealed partial class BallsJson : JsonSerializerContext;
