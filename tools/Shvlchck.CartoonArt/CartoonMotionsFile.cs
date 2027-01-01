// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.CartoonArt;

/// <summary>How a cartoon thing moves that a game shows as one picture after the other, such as a bee with its wings.</summary>
internal sealed record CartoonMotionsFile
{
    public static DataFormat<CartoonMotionsFile> Format { get; } = new(
        "motions", version: 1, "The movements of a cartoon thing, for the art program.", CartoonJson.Default.CartoonMotionsFile);

    [DataValue("The movements, by their names.")]
    public required IReadOnlyDictionary<string, CartoonMotion> Motions { get; init; }
}

/// <summary>One movement.</summary>
internal sealed record CartoonMotion
{
    [DataValue("How many pictures it has.", Minimum = 1, Maximum = 240)]
    public required int Frames { get; init; }

    [DataValue("How many pictures are shown in a second.", Minimum = 1, Maximum = 240)]
    public required int FramesPerSecond { get; init; }

    [DataValue("Whether it starts again after the last picture.")]
    public required bool Repeats { get; init; }

    [DataValue("What swings there and back. Where two of them move the same part, both count, one after the other.")]
    public required IReadOnlyList<CartoonSwing> Swings { get; init; }
}

/// <summary>Parts that go softly from where the figure has them to another place, and back again.</summary>
internal sealed record CartoonSwing
{
    [DataValue("The names of the parts. Left out, everything swings.")]
    public IReadOnlyList<string>? Parts { get; init; }

    [DataValue("How often they swing there and back in the whole movement. A whole number, so that a movement that repeats has no jump.", Minimum = 1, Maximum = 120)]
    public required int Times { get; init; }

    [DataValue("The place around which they turn, such as where a wing begins: forward, up, and to the figure's right. Left out, it is the middle of the ground.")]
    public IReadOnlyList<float>? Around { get; init; }

    [DataValue("How far they are turned at the other end, in degrees: the front up, the right side up, and around itself to the right.")]
    public IReadOnlyList<float>? Turned { get; init; }

    [DataValue("How far they are moved at the other end: forward, up, and to the figure's right.")]
    public IReadOnlyList<float>? Moved { get; init; }
}
