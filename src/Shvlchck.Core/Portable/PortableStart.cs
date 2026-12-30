// 261229_code
// 261229_documentation
namespace Shvlchck.Core.Portable;

/// <summary>What an exported game finds beside itself when it starts.</summary>
internal enum PortableStart
{
    /// <summary>There is nothing for this game, so it uses the player's own folder.</summary>
    NotPortable,

    /// <summary>The game uses the folder beside it.</summary>
    Portable,

    /// <summary>The folder beside the game has no files yet, but the player's own folder has some that could be copied.</summary>
    CanCopy,

    /// <summary>The player wants a portable game, but nothing can be written beside it. The game uses the player's own folder.</summary>
    CannotWrite,
}
