// 261229_code
// 261229_documentation
namespace Shvlchck.Core;

/// <summary>What came of making a game portable, or of ending that.</summary>
public enum PortableChange
{
    /// <summary>All files were copied and read back, and the game uses the copies from now on.</summary>
    Done,

    /// <summary>
    /// The player's own folder has other files with the same names. Nothing changed. Ask the player whether they may be replaced.
    /// </summary>
    NeedsAnswer,

    /// <summary>It did not work. The old files are as they were, and the game goes on with them.</summary>
    Failed,
}
