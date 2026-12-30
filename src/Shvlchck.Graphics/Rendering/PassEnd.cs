// 261228_code
// 261228_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>What must be left when a pass on a <see cref="Canvas"/> ends.</summary>
internal enum PassEnd
{
    /// <summary>The finished picture.</summary>
    Last,

    /// <summary>What the next pass goes on with. It forgets how near everything is.</summary>
    More,

    /// <summary>The picture so far to read from, and everything that the next pass goes on with.</summary>
    PictureBehind,
}
