// 261227_code
// 261227_documentation
namespace Shvlchck.TileMaps;

/// <summary>
/// Which edges a quarter of a tile has. A picture of a ground has one pattern for each, in this order, and those five patterns are
/// enough for every shape that a ground can have.
/// </summary>
public enum QuarterCase
{
    /// <summary>The same ground is all around.</summary>
    Inside,

    /// <summary>It ends above, or below in a lower quarter.</summary>
    LevelEdge,

    /// <summary>It ends at the side.</summary>
    UprightEdge,

    /// <summary>It ends at the side and above or below.</summary>
    OuterCorner,

    /// <summary>It goes on at the side and above or below, but not between them.</summary>
    InnerCorner,
}
