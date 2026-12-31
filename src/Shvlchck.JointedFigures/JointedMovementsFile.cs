// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.JointedFigures;

/// <summary>How a figure moves. A person writes this file.</summary>
public sealed record JointedMovementsFile
{
    /// <summary>Gets the format. Read the file with <see cref="JointedFigure.Load(GameData, string, string)"/>, which finds more mistakes.</summary>
    public static DataFormat<JointedMovementsFile> Format { get; } = new(
        "jointed-movements", version: 1, "The movements of a figure with joints, as poses between which it flows.", JointedFiguresJson.Default.JointedMovementsFile);

    /// <summary>Gets the movements, by name.</summary>
    [DataValue("The movements, by name.")]
    public required IReadOnlyDictionary<string, JointedMovementEntry> Movements { get; init; }
}

/// <summary>One movement.</summary>
public sealed record JointedMovementEntry
{
    /// <summary>Gets how many seconds it takes once, or null when it has a length.</summary>
    [DataValue("How many seconds it takes once. Give either this or the length of a round.", Minimum = 0.02, Maximum = 600)]
    public float? Seconds { get; init; }

    /// <summary>Gets how far the figure goes in one round, or null when it has a time.</summary>
    [DataValue(
        "How far the figure goes in one round, in its own units. The movement is then as fast as the figure, and its feet do not slide.",
        Minimum = 0.1, Maximum = 100000)]
    public float? RoundLength { get; init; }

    /// <summary>Gets whether it begins again when it ends. Null means no.</summary>
    [DataValue("True for a movement that begins again when it ends.")]
    public bool? Repeats { get; init; }

    /// <summary>Gets how many seconds the figure needs to flow into it.</summary>
    [DataValue("How many seconds the figure needs to flow into it from whatever it did before.", Minimum = 0, Maximum = 5)]
    public required float FlowSeconds { get; init; }

    /// <summary>Gets the joints whose partner on the left side does the same half a round later, or null for none.</summary>
    [DataValue("Joints whose partner on the other side does the same half a round later. Their names begin with 'right-', and those of the partners with 'left-'.")]
    public IReadOnlyList<string>? LeftFollows { get; init; }

    /// <summary>Gets the moments with names, from 0 to 1, or null for none.</summary>
    [DataValue("Moments of which the game wants to know, such as when a foot is down: the part of the movement that is over, from 0 to 1.", Minimum = 0, Maximum = 1)]
    public IReadOnlyDictionary<string, float>? Moments { get; init; }

    /// <summary>Gets the poses, in order.</summary>
    [DataValue("The poses, in order. Each names only the joints that it cares about.")]
    public required IReadOnlyList<JointedMovementPose> Poses { get; init; }
}

/// <summary>Where joints are at one moment.</summary>
public sealed record JointedMovementPose
{
    /// <summary>Gets the moment, from 0 to 1.</summary>
    [DataValue("The moment, as the part of the movement that is over.", Minimum = 0, Maximum = 1)]
    public required float At { get; init; }

    /// <summary>Gets what the joints do then, by name.</summary>
    [DataValue("The joints, by name.")]
    public required IReadOnlyDictionary<string, JointPoseEntry> Joints { get; init; }
}

/// <summary>What a pose does with a joint. What it leaves out goes on from the pose before to the next one.</summary>
public sealed record JointPoseEntry
{
    /// <summary>Gets how far the joint is from its place while standing, or null when the pose does not care.</summary>
    [DataValue("How far it is from its place while standing: forward, up and to the right, seen from the joint that carries it.")]
    public IReadOnlyList<float>? Move { get; init; }

    /// <summary>Gets how it is turned, in degrees, or null.</summary>
    [DataValue("How it is turned, in degrees: its front up, its right side up, and around itself to the right.")]
    public IReadOnlyList<float>? Turn { get; init; }

    /// <summary>Gets how firmly it holds on to what it can hold, or null.</summary>
    [DataValue("How firmly it holds on to what it can hold: 0 is not at all, and 1 is firmly.", Minimum = 0, Maximum = 1)]
    public float? Hold { get; init; }

    /// <summary>Gets how many times as high everything on it is, or null.</summary>
    [DataValue("How many times as high everything on it is. It gets thinner by itself.", Minimum = 0.1, Maximum = 5)]
    public float? High { get; init; }

    /// <summary>Gets how far its elbow or knee goes around, in degrees, or null.</summary>
    [DataValue("For the end of an arm or a leg: how far its elbow or knee goes around, in degrees.")]
    public float? Bend { get; init; }
}
