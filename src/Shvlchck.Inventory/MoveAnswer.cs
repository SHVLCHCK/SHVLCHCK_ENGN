// 261231_code
// 261231_documentation
namespace Shvlchck.Inventory;

/// <summary>Whether a move happened, and if not, why. A move that did not happen has changed nothing.</summary>
public enum MoveAnswer
{
    /// <summary>It happened.</summary>
    Done,

    /// <summary>There is nothing in the square.</summary>
    NothingThere,

    /// <summary>It lies there already.</summary>
    SamePlace,

    /// <summary>The square, or every square of the grid, is for other things.</summary>
    NotAccepted,

    /// <summary>The two cannot change places, because the other one is not accepted where the first one lies.</summary>
    CannotChangePlaces,

    /// <summary>The square holds as many of it as fit.</summary>
    SquareIsFull,

    /// <summary>The grid has no room for all of it.</summary>
    NoRoom,

    /// <summary>The square must not become empty.</summary>
    IsNeeded,

    /// <summary>There are too few of it, such as for taking half of one.</summary>
    TooFew,

    /// <summary>The squares of the grid are for different things, so there is nothing to sort.</summary>
    CannotBeSorted,

    /// <summary>The game does not allow it now, as <see cref="ThingGrids.Allows"/> says, such as when something costs too much.</summary>
    NotAllowed,
}
