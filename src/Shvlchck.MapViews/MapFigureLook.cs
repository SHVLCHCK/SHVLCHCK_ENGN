// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.MapViews;

/// <summary>How one kind of figure looks on a map that is seen from above, for data files.</summary>
public sealed record MapFigureLook
{
    /// <summary>Gets the files with its animations.</summary>
    [DataValue("The files with its animations.")]
    public required IReadOnlyList<string> Animations { get; init; }

    /// <summary>Gets how wide its shadow is.</summary>
    [DataValue("How wide its shadow is, in tiles.", Minimum = 0.1, Maximum = 20)]
    public required float ShadowTilesWide { get; init; }

    /// <summary>Gets how far the middle of the shadow is below the middle of its feet.</summary>
    [DataValue("How far the middle of the shadow is below the middle of its feet, in tiles.", Minimum = -5, Maximum = 5)]
    public required float ShadowTilesDown { get; init; }

    /// <summary>Gets the movements for each part of its moves, or null when it has the usual ones.</summary>
    [DataValue(
        "For somebody with movements of its own, such as a boss: for each of its moves, by name, the movement for each part of the move. When "
            + "there are more parts than movements, the last one stays. Leave it out for those who only warn, attack, rest and are dazed.")]
    public IReadOnlyDictionary<string, IReadOnlyList<string>>? Moves { get; init; }

    /// <summary>Gets the movements without a shadow, or null.</summary>
    [DataValue("The movements without a shadow, such as those below the ground. Leave it out when all have one.")]
    public IReadOnlyList<string>? WithoutShadow { get; init; }
}
