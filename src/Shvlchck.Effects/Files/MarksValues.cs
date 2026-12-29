// 261229_code
// 261229_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>The marks that something leaves in the ground, in the grass or in the fog of an effect file. <see cref="EffectMarks"/> uses them.</summary>
public sealed record MarksValues
{
    /// <summary>Gets what leaves them.</summary>
    [DataValue("What leaves the marks: a 'foot', a 'wheel', or something 'round' that rolls or goes through.")]
    public required MarkShape Shape { get; init; }

    /// <summary>Gets how wide they are.</summary>
    [DataValue("How wide a mark is, in units. A shoe has about 0.12 and is 2.6 times as long, a wheel of a car has 0.2, and somebody who walks opens fog for about 1.6.", Minimum = 0.01, Maximum = 10)]
    public required float Width { get; init; }

    /// <summary>Gets how deep they are, or null for 0.05.</summary>
    [DataValue("How deep a mark is in the ground or in the snow, in units. Without it, this is 0.05.", Minimum = 0, Maximum = 2)]
    public float? Depth { get; init; }

    /// <summary>Gets how high the ground rises beside them, or null for 0.35.</summary>
    [DataValue("How high the ground rises beside a mark, as a part of 'depth'. Snow has about 0.2, dry sand 0.4 and mud 0.6. Without it, this is 0.35.", Minimum = 0, Maximum = 1)]
    public float? Edge { get; init; }

    /// <summary>Gets how flat grass lies, or null for 1.</summary>
    [DataValue("How flat the grass lies. 1 is on the ground, which also counts without this value.", Minimum = 0, Maximum = 1)]
    public float? Flatness { get; init; }

    /// <summary>Gets how long they stay, or null for always, and in fog for 6.</summary>
    [DataValue("After how many seconds a mark is full again, the grass stands again or the fog is closed. Without it, marks stay, and fog needs 6.", Minimum = 0.1, Maximum = 36000)]
    public float? Seconds { get; init; }
}

/// <summary>What leaves a mark. The kinds are those that a <see cref="Graphics.GroundPress"/> can have.</summary>
[JsonConverter(typeof(DataEnumConverter<MarkShape>))]
public enum MarkShape
{
    /// <summary>A shoe or a paw, one after the other.</summary>
    Foot,

    /// <summary>A wheel with a tread.</summary>
    Wheel,

    /// <summary>A ball, or a body that goes through grass or fog.</summary>
    Round,
}
