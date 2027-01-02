// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Physics;

namespace Shvlchck.Placeholders;

/// <summary>Something that the land around a road can be made of.</summary>
public sealed record RoadSurface
{
    /// <summary>Gets its color.</summary>
    [DataValue("Its color.")]
    public required Color Color { get; init; }

    /// <summary>Gets how it feels to a wheel.</summary>
    [DataValue("How it feels to a wheel.")]
    public required SurfaceMaterial Feel { get; init; }
}
