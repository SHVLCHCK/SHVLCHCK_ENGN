// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Roads;

/// <summary>How a road and the land beside it are built from a <see cref="RoadPlan"/>, for data files. One unit is one meter.</summary>
public sealed record RoadBuildSettings
{
    /// <summary>Gets about how long each piece of road is.</summary>
    [DataValue("How long each piece of road is. Shorter pieces make corners rounder and hills smoother.", Minimum = 1, Maximum = 10)]
    public required float PieceLength { get; init; }

    /// <summary>Gets how wide the edge on each side of the road is.</summary>
    [DataValue("How wide the edge on each side of the road is.", Minimum = 0.2, Maximum = 20)]
    public required float EdgeWidth { get; init; }

    /// <summary>Gets the smallest radius that the inside of a corner may have, beside its edge.</summary>
    [DataValue("The smallest radius that the inside of a corner may have, beside its edge. Anything tighter is a mistake.", Minimum = 2, Maximum = 100)]
    public required float LeastInnerRadius { get; init; }

    /// <summary>Gets how much ground there must be between two parts of the road.</summary>
    [DataValue("How much ground there must be between two parts of the road. It must fit two walls.", Minimum = 4, Maximum = 100)]
    public required float LeastGap { get; init; }

    /// <summary>Gets how far the road may rise for each meter ahead.</summary>
    [DataValue("The steepest road that is allowed: how far it rises for each meter ahead.", Minimum = 0.01, Maximum = 1)]
    public required float SteepestSlope { get; init; }

    /// <summary>Gets how high the walls beside the road are.</summary>
    [DataValue("How high the walls beside the road are.", Minimum = 0.1, Maximum = 100)]
    public required float WallHeight { get; init; }

    /// <summary>Gets how thick these walls and the fence are.</summary>
    [DataValue("How thick these walls and the fence are.", Minimum = 0.1, Maximum = 1)]
    public required float WallThickness { get; init; }

    /// <summary>Gets the name of the surface that these walls are made of.</summary>
    [DataValue("What these walls are made of. It is the name of a surface.")]
    public required string WallSurface { get; init; }

    /// <summary>Gets how far walls and buildings reach into the ground.</summary>
    [DataValue("How far walls and buildings reach into the ground, so that no gap shows below them on a slope.", Minimum = 0.5, Maximum = 100)]
    public required float WallDepth { get; init; }

    /// <summary>Gets how wide the fields are that the ground beside the road is made of.</summary>
    [DataValue("How wide the fields are that the ground beside the road is made of.", Minimum = 4, Maximum = 30)]
    public required float FieldSize { get; init; }

    /// <summary>Gets how far the land goes on around the outermost parts of the road.</summary>
    [DataValue("How far the land goes on around the outermost parts of the road.", Minimum = 20, Maximum = 1000)]
    public required float LandMargin { get; init; }

    /// <summary>Gets how far from the road's edge a hill has its full height.</summary>
    [DataValue("How far from the road's edge a hill has its full height. Closer to the road, the ground comes down to it.", Minimum = 1, Maximum = 1000)]
    public required float HillDistance { get; init; }

    /// <summary>Gets how high the fence around the land is.</summary>
    [DataValue("How high the fence around the land is.", Minimum = 0.1, Maximum = 100)]
    public required float FenceHeight { get; init; }

    /// <summary>Gets the name of the surface that the fence is made of.</summary>
    [DataValue("What the fence is made of. It is the name of a surface.")]
    public required string FenceSurface { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(PieceLength, 1f, 10f, nameof(PieceLength));
        NumberCheck.ThrowIfOutside(EdgeWidth, 0.2f, 20f, nameof(EdgeWidth));
        NumberCheck.ThrowIfOutside(LeastInnerRadius, 2f, 100f, nameof(LeastInnerRadius));
        NumberCheck.ThrowIfOutside(LeastGap, 4f, 100f, nameof(LeastGap));
        NumberCheck.ThrowIfOutside(SteepestSlope, 0.01f, 1f, nameof(SteepestSlope));
        NumberCheck.ThrowIfOutside(WallHeight, 0.1f, 100f, nameof(WallHeight));
        NumberCheck.ThrowIfOutside(WallThickness, 0.1f, 1f, nameof(WallThickness));
        NumberCheck.ThrowIfOutside(WallDepth, 0.5f, 100f, nameof(WallDepth));
        NumberCheck.ThrowIfOutside(FieldSize, 4f, 30f, nameof(FieldSize));
        NumberCheck.ThrowIfOutside(LandMargin, 20f, 1000f, nameof(LandMargin));
        NumberCheck.ThrowIfOutside(HillDistance, 1f, 1000f, nameof(HillDistance));
        NumberCheck.ThrowIfOutside(FenceHeight, 0.1f, 100f, nameof(FenceHeight));
    }
}
