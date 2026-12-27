// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.Roadworks.Roads;

/// <summary>How roads and the land beside them are built from a <see cref="RoadPlan"/>. One unit is one meter.</summary>
internal sealed record RoadBuildSettings
{
    [DataValue("How long each piece of road is. Shorter pieces make corners rounder and hills smoother.", Minimum = 1, Maximum = 10)]
    public required float PieceLength { get; init; }

    [DataValue("How wide the edge on each side of the road is.", Minimum = 0.2, Maximum = 20)]
    public required float EdgeWidth { get; init; }

    [DataValue("The smallest radius that the inside of a corner may have, beside its edge. Anything tighter is a mistake.", Minimum = 2, Maximum = 100)]
    public required float LeastInnerRadius { get; init; }

    [DataValue("How much ground there must be between two parts of the road. It must fit two walls.", Minimum = 4, Maximum = 100)]
    public required float LeastGap { get; init; }

    [DataValue("The steepest road that is allowed: how far it rises for each meter ahead.", Minimum = 0.01, Maximum = 1)]
    public required float SteepestSlope { get; init; }

    [DataValue("How high the walls beside the road are.", Minimum = 0.1, Maximum = 100)]
    public required float WallHeight { get; init; }

    [DataValue("How thick these walls and the fence are.", Minimum = 0.1, Maximum = 1)]
    public required float WallThickness { get; init; }

    [DataValue("What these walls are made of. It is the name of a surface.")]
    public required string WallSurface { get; init; }

    [DataValue("How far walls and buildings reach into the ground, so that no gap shows below them on a slope.", Minimum = 0.5, Maximum = 100)]
    public required float WallDepth { get; init; }

    [DataValue("How wide the fields are that the ground beside the road is made of.", Minimum = 4, Maximum = 30)]
    public required float FieldSize { get; init; }

    [DataValue("How far the land goes on around the outermost parts of the road.", Minimum = 20, Maximum = 1000)]
    public required float LandMargin { get; init; }

    [DataValue("How far from the road's edge a hill has its full height. Closer to the road, the ground comes down to it.", Minimum = 1, Maximum = 1000)]
    public required float HillDistance { get; init; }

    [DataValue("How high the fence around the land is.", Minimum = 0.1, Maximum = 100)]
    public required float FenceHeight { get; init; }

    [DataValue("What the fence is made of. It is the name of a surface.")]
    public required string FenceSurface { get; init; }
}
