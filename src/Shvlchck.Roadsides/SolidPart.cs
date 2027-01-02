// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Roadsides;

/// <summary>An upright post in the middle of a thing, for data files. It stops a car, such as the trunk of a tree.</summary>
public sealed record SolidPart
{
    /// <summary>Gets how wide the post is.</summary>
    [DataValue("How wide the post is that stops a car, such as the trunk of a tree.", Minimum = 0.05, Maximum = 200)]
    public required float Width { get; init; }

    /// <summary>Gets the name of the surface that a car touches.</summary>
    [DataValue("What a car touches there. It is the name of a surface, as in the plan of the road.")]
    public required string Surface { get; init; }

    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Width, 0.05f, 200f, nameof(Width));
    }
}
