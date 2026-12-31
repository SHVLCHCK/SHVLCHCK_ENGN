// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.JointedFigures;

/// <summary>
/// A figure with joints: where they are, which picture hangs on which of them, and what the pictures look like from each side. A program that draws
/// the pictures writes this file, with the help of <see cref="JointedPictures"/>. All places are lists of three numbers in units of the figure:
/// forward, up, and to its right. The ground is at height 0.
/// </summary>
public sealed record JointedFigureFile
{
    /// <summary>Gets the format. Read the file with <see cref="JointedFigure.Load(GameData, string, string)"/>, which finds more mistakes.</summary>
    public static DataFormat<JointedFigureFile> Format { get; } = new(
        "jointed-figure", version: 1, "A figure with joints and the pictures of its parts. A program that draws the pictures writes this file.", JointedFiguresJson.Default.JointedFigureFile);

    /// <summary>Gets the picture that has all parts from all sides.</summary>
    [DataValue("The picture that has all parts from all sides.", FileExtension = ".png")]
    public required string Picture { get; init; }

    /// <summary>Gets how many pixels of the picture are as long as 1 in the file.</summary>
    [DataValue("How many pixels of the picture are as long as 1 in this file.", Minimum = 0.1, Maximum = 20)]
    public required float PixelsPerUnit { get; init; }

    /// <summary>Gets how many times smaller the dark shapes are drawn than the parts, or null for the same size.</summary>
    [DataValue("How many times smaller the dark shapes are drawn than the parts. They have one color, so nobody sees it.", Minimum = 1, Maximum = 4)]
    public int? DarkShapesSmaller { get; init; }

    /// <summary>Gets how high the standing figure is.</summary>
    [DataValue("How high the standing figure is, from the ground to its top.", Minimum = 0.1, Maximum = 10000)]
    public required float Height { get; init; }

    /// <summary>Gets how far from above the pictures are drawn, in degrees.</summary>
    [DataValue("How far from above the pictures are drawn, in degrees.", Minimum = 0, Maximum = 60)]
    public required float DegreesFromAbove { get; init; }

    /// <summary>Gets how the figure is put together.</summary>
    [DataValue("How the figure is put together.")]
    public required JointedBuild Build { get; init; }

    /// <summary>Gets the pictures of the parts, by name.</summary>
    [DataValue("The pictures of the parts, by name.")]
    public required IReadOnlyDictionary<string, JointedPartPicture> Pictures { get; init; }
}

/// <summary>Joints, the limbs between them, and the parts that hang on both.</summary>
public sealed record JointedBuild
{
    /// <summary>Gets the joints, by name.</summary>
    [DataValue("The joints. One that hangs on another comes after it.")]
    public required IReadOnlyDictionary<string, JointEntry> Joints { get; init; }

    /// <summary>Gets the arms and legs, by name, or null for none.</summary>
    [DataValue("Arms and legs with two bones. Movements move their ends, and the joint in the middle follows.")]
    public IReadOnlyDictionary<string, JointedLimb>? Limbs { get; init; }

    /// <summary>Gets the parts that are drawn.</summary>
    [DataValue("The parts that are drawn. Of two that are equally near to the viewer, the later one covers the earlier one.")]
    public required IReadOnlyList<JointedPart> Parts { get; init; }
}

/// <summary>A place around which something turns.</summary>
public sealed record JointEntry
{
    /// <summary>Gets where the joint is while the figure stands: forward, up and to its right.</summary>
    [DataValue("Where it is while the figure stands: forward, up and to its right.")]
    public required IReadOnlyList<float> At { get; init; }

    /// <summary>Gets the joint that carries it along, or null when it stays on the ground.</summary>
    [DataValue("The joint that carries it along. Left out, it stays on the ground, such as a foot.")]
    public string? On { get; init; }

    /// <summary>Gets the name of its group, or null.</summary>
    [DataValue("A name for joints that belong together, such as legs. While a figure runs, a blow can leave them out.")]
    public string? Group { get; init; }

    /// <summary>Gets something else that it can hold on to, or null.</summary>
    [DataValue("Something else that it can hold on to, such as a second hand on a shovel. The movements say when.")]
    public JointHold? Holds { get; init; }

    /// <summary>Gets how it swings by itself, or null.</summary>
    [DataValue("Makes it swing after the figure by itself, such as a ponytail or a ring of keys.")]
    public JointSwing? Swings { get; init; }
}

/// <summary>A place on another joint.</summary>
public sealed record JointHold
{
    /// <summary>Gets the joint to hold on to.</summary>
    [DataValue("The joint.")]
    public required string On { get; init; }

    /// <summary>Gets the place on it, while the figure stands.</summary>
    [DataValue("The place on it, while the figure stands.")]
    public required IReadOnlyList<float> At { get; init; }
}

/// <summary>How something that hangs swings.</summary>
public sealed record JointSwing
{
    /// <summary>Gets where the loose end is while the figure stands.</summary>
    [DataValue("Where its loose end is while the figure stands.")]
    public required IReadOnlyList<float> End { get; init; }

    /// <summary>Gets how often it would swing back and forth in one second.</summary>
    [DataValue("How often it would swing back and forth in one second.", Minimum = 0.1, Maximum = 30)]
    public required float SwingsPerSecond { get; init; }

    /// <summary>Gets how quickly it calms down.</summary>
    [DataValue("How quickly it calms down. 0 never does, and 1 comes back without swinging.", Minimum = 0, Maximum = 4)]
    public required float Calm { get; init; }

    /// <summary>Gets how far it turns at most, in degrees.</summary>
    [DataValue("How far it turns at most, in degrees.", Minimum = 0, Maximum = 170)]
    public required float MostDegrees { get; init; }
}

/// <summary>Two bones between a joint and the end of an arm or a leg.</summary>
public sealed record JointedLimb
{
    /// <summary>Gets the joint that carries the upper end.</summary>
    [DataValue("The joint that carries the upper end, such as the hips.")]
    public required string On { get; init; }

    /// <summary>Gets the upper end, the knee or elbow, and the lower end, while the figure stands.</summary>
    [DataValue("The places while the figure stands: the upper end, the knee or elbow, and the lower end.")]
    public required IReadOnlyList<IReadOnlyList<float>> Points { get; init; }

    /// <summary>Gets the joint at the lower end.</summary>
    [DataValue("The joint at the lower end, such as a foot. The bones become a little longer when it is too far away.")]
    public required string To { get; init; }
}

/// <summary>One picture that hangs on a joint or on a bone.</summary>
public sealed record JointedPart
{
    /// <summary>Gets the name of its picture.</summary>
    [DataValue("The name of its picture.")]
    public required string Picture { get; init; }

    /// <summary>Gets the joint on which it hangs, or null when it follows a bone.</summary>
    [DataValue("The joint on which it hangs. Give either this or a limb.")]
    public string? On { get; init; }

    /// <summary>Gets the limb whose bone it follows, or null.</summary>
    [DataValue("The limb whose bone it follows.")]
    public string? Limb { get; init; }

    /// <summary>Gets which bone of the limb it follows, or null.</summary>
    [DataValue("Which bone of the limb it is.")]
    public LimbBone? Bone { get; init; }

    /// <summary>Gets how it is turned on the joint, in degrees, or null.</summary>
    [DataValue(
        "How it is turned on the joint, in degrees: its front up, its right side up, and around itself to the right. It is for something that is drawn "
            + "by itself and upright, such as a tool, with the joint at 0, 0, 0.")]
    public IReadOnlyList<float>? Turned { get; init; }

    /// <summary>Gets whether it is the mirrored picture. Null means no.</summary>
    [DataValue("True for the mirrored picture, such as a left arm with the picture of the right one.")]
    public bool? IsMirrored { get; init; }

    /// <summary>Gets what must be chosen for it to be drawn, or null when it always is.</summary>
    [DataValue("Draws it only while this is chosen, such as one of two tools.")]
    public string? OnlyWith { get; init; }

    /// <summary>Gets how much nearer to the viewer it counts than it is, or null for nothing.</summary>
    [DataValue("How much nearer to the viewer it counts than it is, so that it covers what it touches. Below 0, it counts as farther away.")]
    public float? Nearer { get; init; }
}

/// <summary>The bones of a limb.</summary>
[JsonConverter(typeof(DataEnumConverter<LimbBone>))]
public enum LimbBone
{
    /// <summary>The bone from the upper end to the knee or elbow.</summary>
    Upper,
    /// <summary>The bone from the knee or elbow to the lower end.</summary>
    Lower,
}

/// <summary>What one part looks like from several sides.</summary>
public sealed record JointedPartPicture
{
    /// <summary>Gets its middle, seen from where it hangs.</summary>
    [DataValue("Its middle, seen from where it hangs. It decides what covers what.")]
    public required IReadOnlyList<float> Middle { get; init; }

    /// <summary>Gets whether its right side looks different from its left one. Null means no.</summary>
    [DataValue("True when its right side looks different from its left one, so that no side can be mirrored.")]
    public bool? IsUneven { get; init; }

    /// <summary>Gets its sides.</summary>
    [DataValue("The sides.")]
    public required IReadOnlyList<JointedPartSide> Sides { get; init; }
}

/// <summary>A part from one side.</summary>
public sealed record JointedPartSide
{
    /// <summary>Gets from where it is seen, in degrees: around it, and how far from above.</summary>
    [DataValue("From where it is seen, in degrees: around it, where 0 is its front and 90 its right side, and how far from above.")]
    public required IReadOnlyList<float> From { get; init; }

    /// <summary>Gets where it is in the picture, and the place on which it hangs.</summary>
    [DataValue(
        "Where it is in the picture, in pixels: left, top, width and height. Then the place on which it hangs, from the left and top of this area.",
        Minimum = -Image.MaximumSize, Maximum = Image.MaximumSize)]
    public required IReadOnlyList<float> Inside { get; init; }

    /// <summary>Gets the same for its dark shape.</summary>
    [DataValue("The same for its dark shape, which makes the line around the whole figure.", Minimum = -Image.MaximumSize, Maximum = Image.MaximumSize)]
    public required IReadOnlyList<float> Line { get; init; }
}
