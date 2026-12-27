// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Roads;

/// <summary>A corner of a building, seen from above, for data files.</summary>
public sealed record OutlineCorner
{
    /// <summary>Gets its place to the right.</summary>
    [DataValue("Its place to the right.", Minimum = -5000, Maximum = 5000)]
    public required float X { get; init; }

    /// <summary>Gets its place to the near side.</summary>
    [DataValue("Its place to the near side.", Minimum = -5000, Maximum = 5000)]
    public required float Z { get; init; }

    /// <summary>A file was checked by its schema already, but a plan can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(X, -5000f, 5000f, nameof(X));
        NumberCheck.ThrowIfOutside(Z, -5000f, 5000f, nameof(Z));
    }
}
