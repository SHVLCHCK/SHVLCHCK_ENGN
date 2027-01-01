// 270101_code
// 270101_documentation
namespace Shvlchck.Grids;

/// <summary>How well a side knows a tile.</summary>
public enum TileKnowledge : byte
{
    /// <summary>Nobody of the side has ever seen it.</summary>
    Hidden,

    /// <summary>Somebody has seen it, but nobody sees it now. It may have changed, and who stands there is unknown.</summary>
    Remembered,

    /// <summary>Somebody sees it now.</summary>
    Seen,
}
