// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.Roadworks.Roads;

/// <summary>A closed road and the land beside it, as a data file describes them. One unit is one meter.</summary>
/// <remarks>X goes to the right, Z to the near side, and the road goes from the first point to the next ones and back.</remarks>
internal sealed record RoadPlan
{
    [DataValue("What the road is made of, where no stretch says something else. It is the name of a surface.")]
    public required string Surface { get; init; }

    [DataValue("What the two edges beside the road are made of. It is the name of a surface.")]
    public required string EdgeSurface { get; init; }

    [DataValue("What the ground beside the road is made of. It is the name of a surface.")]
    public required string GroundSurface { get; init; }

    [DataValue(
        "The line down the middle of the road, in the direction of driving. The last point leads back to the first one. The road "
            + "goes straight from corner to corner, and each corner is rounded.")]
    public required IReadOnlyList<RoadPoint> Points { get; init; }

    [DataValue("Parts of the road with a wall or with another surface. Where two of them overlap, the later one counts for the surface.")]
    public IReadOnlyList<RoadStretch>? Stretches { get; init; }

    [DataValue("Hills and hollows beside the road. The ground is as high as the road close to it, and rises to a hill from there.")]
    public IReadOnlyList<GroundHill>? Hills { get; init; }

    [DataValue("The buildings. They must not stand on the road or its edges.")]
    public IReadOnlyList<Building>? Buildings { get; init; }
}

/// <summary>A point of the line down the middle of a road.</summary>
internal sealed record RoadPoint
{
    [DataValue("A name of your choice, so that stretches and the start can refer to the point. Mistakes are reported with it too.")]
    public string? Name { get; init; }

    [DataValue("Its place to the right.", Minimum = -5000, Maximum = 5000)]
    public required float X { get; init; }

    [DataValue("Its place to the near side.", Minimum = -5000, Maximum = 5000)]
    public required float Z { get; init; }

    [DataValue("How high the road is here. Between two points it rises or falls smoothly.", Minimum = -500, Maximum = 500)]
    public required float Height { get; init; }

    [DataValue("How wide the road is here, without its edges. Between two points it changes smoothly.", Minimum = 3, Maximum = 60)]
    public required float Width { get; init; }

    [DataValue(
        "How round the corner is: the radius of the middle line. A large one makes a fast corner. Left out, the corner is as round "
            + "as half of the way to the closer neighbor allows, which turns many points in a row into one smooth curve.",
        Minimum = 1,
        Maximum = 5000)]
    public float? Radius { get; init; }
}

/// <summary>A part of a road that differs from the rest.</summary>
internal sealed record RoadStretch
{
    [DataValue("The name of the point where it begins, in the direction of driving.")]
    public required string From { get; init; }

    [DataValue("The name of the point where it ends.")]
    public required string To { get; init; }

    [DataValue("What the road is made of here. It is the name of a surface. Left out, it is the same as for the whole road.")]
    public string? Surface { get; init; }

    [DataValue("Whether a wall stands along the left edge. Left out, there is none.")]
    public bool? LeftWall { get; init; }

    [DataValue("Whether a wall stands along the right edge. Left out, there is none.")]
    public bool? RightWall { get; init; }
}

/// <summary>A round hill beside a road.</summary>
internal sealed record GroundHill
{
    [DataValue("Its middle to the right.", Minimum = -5000, Maximum = 5000)]
    public required float X { get; init; }

    [DataValue("Its middle to the near side.", Minimum = -5000, Maximum = 5000)]
    public required float Z { get; init; }

    [DataValue("How far it reaches.", Minimum = 1, Maximum = 5000)]
    public required float Radius { get; init; }

    [DataValue("How much higher the ground is in its middle. Below 0, it is a hollow.", Minimum = -200, Maximum = 200)]
    public required float Height { get; init; }
}

/// <summary>A building with straight walls and a flat roof.</summary>
internal sealed record Building
{
    [DataValue("How high its roof is above the highest ground below it.", Minimum = 0.5, Maximum = 500)]
    public required float Height { get; init; }

    [DataValue("What it is made of. It is the name of a surface.")]
    public required string Surface { get; init; }

    [DataValue("Its corners in order, seen from above. The last one leads back to the first one.")]
    public required IReadOnlyList<OutlineCorner> Outline { get; init; }
}

/// <summary>A corner of an outline, seen from above.</summary>
internal sealed record OutlineCorner
{
    [DataValue("Its place to the right.", Minimum = -5000, Maximum = 5000)]
    public required float X { get; init; }

    [DataValue("Its place to the near side.", Minimum = -5000, Maximum = 5000)]
    public required float Z { get; init; }
}
