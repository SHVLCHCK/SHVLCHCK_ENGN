// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Roadsides;

/// <summary>One thing at a chosen place, for data files.</summary>
public sealed record SingleThing
{
    /// <summary>Gets the name of its kind.</summary>
    [DataValue("The name of its kind.")]
    public required string Kind { get; init; }

    /// <summary>Gets its place to the right.</summary>
    [DataValue("Its place to the right, as for the points of the road.", Minimum = -5000, Maximum = 5000)]
    public required float X { get; init; }

    /// <summary>Gets its place to the near side.</summary>
    [DataValue("Its place to the near side, as for the points of the road.", Minimum = -5000, Maximum = 5000)]
    public required float Z { get; init; }

    /// <summary>Gets how far it is turned to the left, seen from above, or null when its front is on the near side.</summary>
    [DataValue("How far it is turned to the left, seen from above, in degrees. Left out, its front is on the near side.", Minimum = -360, Maximum = 360)]
    public float? Degrees { get; init; }

    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(X, -5000f, 5000f, nameof(X));
        NumberCheck.ThrowIfOutside(Z, -5000f, 5000f, nameof(Z));
        NumberCheck.ThrowIfOutside(Degrees ?? 0f, -360f, 360f, nameof(Degrees));
    }
}
