// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>What something is made of, which decides the shape of its pieces when it breaks.</summary>
public enum BreakMaterial
{
    /// <summary>Long, sharp splinters around the place of the hit.</summary>
    Glass = 0,

    /// <summary>A few thick, uneven pieces.</summary>
    Clay = 1,

    /// <summary>A few long plates.</summary>
    Metal = 2,

    /// <summary>Many small crumbs.</summary>
    Earth = 3,
}
