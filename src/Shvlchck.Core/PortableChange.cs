// 261229_code
// 261230_documentation
namespace Shvlchck.Core;

/// <summary>What came of making a game portable, or of ending that.</summary>
public enum PortableChange
{
    /// <summary>
    /// The game is now as it was asked to be: portable, or not. When that changed, all files were copied and read back first, and the game
    /// uses the copies from now on. When it was so already, nothing was copied.
    /// </summary>
    Done,

    /// <summary>
    /// The player's own folder has other files with the same names. Nothing changed. Ask the player whether they may be replaced.
    /// </summary>
    NeedsAnswer,

    /// <summary>It did not work. The old files are as they were, and the game goes on with them.</summary>
    Failed,
}
