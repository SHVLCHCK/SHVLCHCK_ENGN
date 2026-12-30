// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Enemies;

/// <summary>Standing in one place, such as a guard or a plant that shoots. It works from above and from the side.</summary>
public sealed record EnemyStand : EnemyMovement;

/// <summary>Walking to and fro on the ground, for a game that is seen from the side. It turns at walls and at edges.</summary>
public sealed record EnemyPatrol : EnemyMovement
{
    /// <summary>Gets the speed.</summary>
    [DataValue("The speed, in tiles per second.", Minimum = 0.1, Maximum = 100)]
    public required float TilesPerSecond { get; init; }

    /// <summary>Gets how long it stands while it turns around.</summary>
    [DataValue("How long it stands while it turns around at a wall or an edge, in seconds.", Minimum = 0, Maximum = 10)]
    public required float SecondsToTurn { get; init; }
}

/// <summary>Sitting and hopping, for a game that is seen from the side. It never hops into a wall or a pit.</summary>
public sealed record EnemyHop : EnemyMovement
{
    /// <summary>Gets how long it sits between two hops.</summary>
    [DataValue("How long it sits between two hops, in seconds.", Minimum = 0, Maximum = 60)]
    public required float SecondsSitting { get; init; }

    /// <summary>Gets how long it crouches before a hop.</summary>
    [DataValue("How long it crouches before a hop, in seconds. It shows that the hop is coming.", Minimum = 0, Maximum = 60)]
    public required float SecondsCrouching { get; init; }

    /// <summary>Gets how high it hops.</summary>
    [DataValue("How high it hops, in tiles.", Minimum = 0.1, Maximum = 50)]
    public required float TilesHigh { get; init; }

    /// <summary>Gets how far it hops on level ground.</summary>
    [DataValue("How far it hops on level ground, in tiles. Without room on either side it hops on the spot.", Minimum = 0, Maximum = 50)]
    public required float TilesFar { get; init; }

    /// <summary>Gets how often it hops before it turns around.</summary>
    [DataValue("How often it hops before it turns around. Without room for the next hop it turns earlier.", Minimum = 1, Maximum = 1000)]
    public required int HopsOneWay { get; init; }

    /// <summary>Gets how long it takes to turn around.</summary>
    [DataValue("How long it takes to turn around, in seconds.", Minimum = 0, Maximum = 10)]
    public required float SecondsToTurn { get; init; }
}

/// <summary>Flying to and fro around its home in waves, for a game that is seen from the side. The level must leave room for the whole way.</summary>
public sealed record EnemyFly : EnemyMovement
{
    /// <summary>Gets how far it flies to each side.</summary>
    [DataValue("How far it flies from its home to each side, in tiles.", Minimum = 0, Maximum = 1000)]
    public required float TilesToEachSide { get; init; }

    /// <summary>Gets how long it takes to fly to both sides and back.</summary>
    [DataValue("How long it takes to fly to both sides and back to its home, in seconds.", Minimum = 0.1, Maximum = 600)]
    public required float SecondsForRound { get; init; }

    /// <summary>Gets how high and low its waves go.</summary>
    [DataValue("How far its waves go up and down, in tiles.", Minimum = 0, Maximum = 50)]
    public required float TilesUpAndDown { get; init; }

    /// <summary>Gets how many waves it makes in one round.</summary>
    [DataValue("How many waves it makes on the way to both sides and back.", Minimum = 0, Maximum = 100)]
    public required int WavesInRound { get; init; }

    /// <summary>Gets how long it takes to turn around.</summary>
    [DataValue("How long it takes to turn around, in seconds. It is only for the picture, and does not change the way.", Minimum = 0, Maximum = 10)]
    public required float SecondsToTurn { get; init; }
}
