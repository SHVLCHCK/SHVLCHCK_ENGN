// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>A place or a size in a world in 3D, as a part of a data file.</summary>
public sealed record WorldPlace
{
    /// <summary>Gets how far it goes to the right.</summary>
    [DataValue("To the right.", Minimum = -1000, Maximum = 1000)]
    public required float X { get; init; }

    /// <summary>Gets how far it goes up.</summary>
    [DataValue("Up.", Minimum = -1000, Maximum = 1000)]
    public required float Y { get; init; }

    /// <summary>Gets how far it goes to the viewer.</summary>
    [DataValue("To the viewer.", Minimum = -1000, Maximum = 1000)]
    public required float Z { get; init; }

    /// <summary>Gives the same place as a vector.</summary>
    /// <returns>The vector.</returns>
    public Vector3 ToVector()
    {
        return new Vector3(X, Y, Z);
    }
}
