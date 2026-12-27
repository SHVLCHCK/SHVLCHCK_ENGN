// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Roads;

/// <summary>A point of the line down the middle of a road, for data files.</summary>
public sealed record RoadPoint
{
    /// <summary>Gets its name, or null when nothing refers to it.</summary>
    [DataValue("A name of your choice, so that stretches and the start can refer to the point. Mistakes are reported with it too.")]
    public string? Name { get; init; }

    /// <summary>Gets its place to the right.</summary>
    [DataValue("Its place to the right.", Minimum = -5000, Maximum = 5000)]
    public required float X { get; init; }

    /// <summary>Gets its place to the near side.</summary>
    [DataValue("Its place to the near side.", Minimum = -5000, Maximum = 5000)]
    public required float Z { get; init; }

    /// <summary>Gets how high the road is here.</summary>
    [DataValue("How high the road is here. Between two points it rises or falls smoothly.", Minimum = -500, Maximum = 500)]
    public required float Height { get; init; }

    /// <summary>Gets how wide the road is here, without its edges.</summary>
    [DataValue("How wide the road is here, without its edges. Between two points it changes smoothly.", Minimum = 3, Maximum = 60)]
    public required float Width { get; init; }

    /// <summary>Gets the radius of the middle line in this corner, or null for a corner that is as round as its neighbors allow.</summary>
    [DataValue(
        "How round the corner is: the radius of the middle line. A large one makes a fast corner. Left out, the corner is as round "
            + "as half of the way to the closer neighbor allows, which turns many points in a row into one smooth curve.",
        Minimum = 1,
        Maximum = 5000)]
    public float? Radius { get; init; }

    /// <summary>A file was checked by its schema already, but a plan can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(X, -5000f, 5000f, nameof(X));
        NumberCheck.ThrowIfOutside(Z, -5000f, 5000f, nameof(Z));
        NumberCheck.ThrowIfOutside(Height, -500f, 500f, nameof(Height));
        NumberCheck.ThrowIfOutside(Width, 3f, 60f, nameof(Width));
        NumberCheck.ThrowIfOutside(Radius ?? 1f, 1f, 5000f, nameof(Radius));
    }
}
