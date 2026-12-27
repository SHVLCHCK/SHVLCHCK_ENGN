// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Roads;

/// <summary>A round hill beside a road, for data files.</summary>
public sealed record GroundHill
{
    /// <summary>Gets its middle to the right.</summary>
    [DataValue("Its middle to the right.", Minimum = -5000, Maximum = 5000)]
    public required float X { get; init; }

    /// <summary>Gets its middle to the near side.</summary>
    [DataValue("Its middle to the near side.", Minimum = -5000, Maximum = 5000)]
    public required float Z { get; init; }

    /// <summary>Gets how far it reaches.</summary>
    [DataValue("How far it reaches.", Minimum = 1, Maximum = 5000)]
    public required float Radius { get; init; }

    /// <summary>Gets how much higher the ground is in its middle. Below 0, it is a hollow.</summary>
    [DataValue("How much higher the ground is in its middle. Below 0, it is a hollow.", Minimum = -200, Maximum = 200)]
    public required float Height { get; init; }

    /// <summary>A file was checked by its schema already, but a plan can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(X, -5000f, 5000f, nameof(X));
        NumberCheck.ThrowIfOutside(Z, -5000f, 5000f, nameof(Z));
        NumberCheck.ThrowIfOutside(Radius, 1f, 5000f, nameof(Radius));
        NumberCheck.ThrowIfOutside(Height, -200f, 200f, nameof(Height));
    }
}
