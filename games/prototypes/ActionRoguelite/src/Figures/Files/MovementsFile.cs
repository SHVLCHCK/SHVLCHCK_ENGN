// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.ActionRoguelite.Figures.Files;

/// <summary>How a figure moves. A person writes this file.</summary>
internal sealed record MovementsFile
{
    public static DataFormat<MovementsFile> Format { get; } = new(
        "movements", version: 1, "The movements of a figure with joints, as poses between which it flows.", GameJson.Default.MovementsFile);

    [DataValue("The movements, by name.")]
    public required IReadOnlyDictionary<string, MovementEntry> Movements { get; init; }
}

/// <summary>One movement.</summary>
internal sealed record MovementEntry
{
    [DataValue("How many seconds it takes once. Give either this or the length of a round.", Minimum = 0.02, Maximum = 600)]
    public float? Seconds { get; init; }

    [DataValue(
        "How far the figure goes in one round, in its own units. The movement is then as fast as the figure, and its feet do not slide.",
        Minimum = 0.1, Maximum = 100000)]
    public float? RoundLength { get; init; }

    [DataValue("True for a movement that begins again when it ends.")]
    public bool? Repeats { get; init; }

    [DataValue("How many seconds the figure needs to flow into it from whatever it did before.", Minimum = 0, Maximum = 5)]
    public required float FlowSeconds { get; init; }

    [DataValue("Joints whose partner on the other side does the same half a round later. Their names begin with 'right-', and those of the partners with 'left-'.")]
    public IReadOnlyList<string>? LeftFollows { get; init; }

    [DataValue("Moments of which the game wants to know, such as when a foot is down: the part of the movement that is over, from 0 to 1.", Minimum = 0, Maximum = 1)]
    public IReadOnlyDictionary<string, float>? Moments { get; init; }

    [DataValue("The poses, in order. Each names only the joints that it cares about.")]
    public required IReadOnlyList<MovementPose> Poses { get; init; }
}

/// <summary>Where joints are at one moment.</summary>
internal sealed record MovementPose
{
    [DataValue("The moment, as the part of the movement that is over.", Minimum = 0, Maximum = 1)]
    public required float At { get; init; }

    [DataValue("The joints, by name.")]
    public required IReadOnlyDictionary<string, JointPoseEntry> Joints { get; init; }
}

/// <summary>What a pose does with a joint. What it leaves out goes on from the pose before to the next one.</summary>
internal sealed record JointPoseEntry
{
    [DataValue("How far it is from its place while standing: forward, up and to the right, seen from the joint that carries it.")]
    public IReadOnlyList<float>? Move { get; init; }

    [DataValue("How it is turned, in degrees: its front up, its right side up, and around itself to the right.")]
    public IReadOnlyList<float>? Turn { get; init; }

    [DataValue("How firmly it holds on to what it can hold: 0 is not at all, and 1 is firmly.", Minimum = 0, Maximum = 1)]
    public float? Hold { get; init; }

    [DataValue("How many times as high everything on it is. It gets thinner by itself.", Minimum = 0.1, Maximum = 5)]
    public float? High { get; init; }

    [DataValue("For the end of an arm or a leg: how far its elbow or knee goes around, in degrees.")]
    public float? Bend { get; init; }
}
