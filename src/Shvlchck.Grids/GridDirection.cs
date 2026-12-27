// 261227_code
// 261227_documentation
namespace Shvlchck.Grids;

/// <summary>The four ways from one tile to the next. There is no diagonal one.</summary>
public enum GridDirection
{
    /// <summary>To the next column.</summary>
    Right,

    /// <summary>To the previous column.</summary>
    Left,

    /// <summary>To the next row, because rows are counted from the bottom.</summary>
    Up,

    /// <summary>To the previous row.</summary>
    Down,
}
