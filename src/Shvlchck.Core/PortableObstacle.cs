// 261229_code
// 261229_documentation
namespace Shvlchck.Core;

/// <summary>Why a game cannot become portable now. <see cref="PlayerFiles.FindPortableObstacle"/> finds it.</summary>
/// <remarks>The page for settings has a text for each of them, so a game that uses that page needs none of its own.</remarks>
public enum PortableObstacle
{
    /// <summary>Nothing is in the way.</summary>
    None,

    /// <summary>The game's <c>game.json</c> does not say that it can be portable.</summary>
    NotAllowed,

    /// <summary>This is not the exported game that players have, or its files are only in memory.</summary>
    NotExported,

    /// <summary>
    /// macOS runs a freshly downloaded game from a hidden place where nothing can be written. The player has to move the game to another
    /// folder with Finder, and start it again.
    /// </summary>
    HiddenPlace,

    /// <summary>
    /// The game was started from inside its download, so the system unpacked it into a folder that is deleted later. The player has to
    /// unpack the download first.
    /// </summary>
    TemporaryPlace,

    /// <summary>Nothing can be written beside the game, such as on a disk that can only be read.</summary>
    CannotWrite,

    /// <summary>Another game keeps its saves beside this one. The player has to give each game a folder of its own.</summary>
    OtherGame,

    /// <summary>There are saves beside the game already. The game uses them when it is started again.</summary>
    HasFilesAlready,
}
