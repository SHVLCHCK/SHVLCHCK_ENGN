// 261226_code
// 261228_documentation
namespace Shvlchck.SavedGames;

/// <summary>What is in a slot for a saved game.</summary>
public enum SlotState
{
    /// <summary>No file was found there when the slots were read, so nothing is saved.</summary>
    Empty,

    /// <summary>There is a saved game.</summary>
    Used,

    /// <summary>There is a file, but it is damaged, is from another version of the game or cannot be read. It is kept when a new game is saved there.</summary>
    Unreadable,
}
