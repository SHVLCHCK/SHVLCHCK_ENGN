// 261226_code
// 261226_documentation
namespace Shvlchck.SavedGames;

/// <summary>What is in a slot for a saved game.</summary>
public enum SlotState
{
    /// <summary>Nothing was ever saved there.</summary>
    Empty,

    /// <summary>There is a saved game.</summary>
    Used,

    /// <summary>There is a file, but it is damaged or from another version of the game. It is kept when a new game is saved there.</summary>
    Unreadable,
}
