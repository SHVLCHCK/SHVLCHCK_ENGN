// 261230_code
// 261230_documentation
using Shvlchck.Grids;

namespace Shvlchck.Battles;

/// <summary>What the player does in one step to choose in a battle, for <see cref="BattleChooser.Step"/>.</summary>
public readonly record struct BattleChooserInput
{
    /// <summary>Gets how the player points at a tile.</summary>
    public GridPointerInput Pointer { get; init; }

    /// <summary>Gets whether the player confirms, with a click or a button.</summary>
    public bool IsConfirmed { get; init; }

    /// <summary>Gets whether the player wants to go back: to take back a way, or to let go of the fighter.</summary>
    public bool IsCancelled { get; init; }

    /// <summary>Gets 1 for the next action of the fighter, -1 for the one before, and 0 for neither.</summary>
    public int StepsToAction { get; init; }

    /// <summary>Gets 1 for the next fighter who can still do something, -1 for the one before, and 0 for neither.</summary>
    public int StepsToFighter { get; init; }

    /// <summary>Gets whether the player ends the turn.</summary>
    public bool EndsTurn { get; init; }
}
