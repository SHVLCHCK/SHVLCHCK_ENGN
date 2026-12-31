// 261231_code
// 261231_documentation
using Shvlchck.Inventory;

namespace Shvlchck.InventoryViews;

/// <summary>What an <see cref="InventoryPage"/> has just done, such as for a sound.</summary>
public enum InventoryDeed
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>Something is somewhere else now.</summary>
    Moved,

    /// <summary>The game used a thing in its own way, such as eating it.</summary>
    Used,

    /// <summary>Something was not possible. <see cref="InventoryPage.Message"/> says why.</summary>
    Refused,
}

/// <summary>What the game answers when a player uses something or lays it down.</summary>
/// <param name="Deed">What happened.</param>
/// <param name="Message">What the page says about it, or null for nothing.</param>
/// <param name="Answer">What the grids said, or null. When they refused and there is no message, the page says it with the text of its file.</param>
public readonly record struct InventoryReply(InventoryDeed Deed, string? Message = null, MoveAnswer? Answer = null)
{
    /// <summary>Makes the reply for a move in the grids.</summary>
    /// <param name="answer">What <see cref="ThingGrids"/> said.</param>
    /// <param name="message">What the page says when it happened, or null for nothing.</param>
    /// <returns>The reply.</returns>
    public static InventoryReply From(MoveAnswer answer, string? message = null)
    {
        return answer == MoveAnswer.Done
            ? new InventoryReply(InventoryDeed.Moved, message, answer)
            : new InventoryReply(InventoryDeed.Refused, Answer: answer);
    }

    /// <summary>Makes the reply for something that is not possible.</summary>
    /// <param name="why">What the page says.</param>
    /// <returns>The reply.</returns>
    public static InventoryReply Refuse(string why)
    {
        return new InventoryReply(InventoryDeed.Refused, why);
    }
}

/// <summary>A game that shows an <see cref="InventoryPage"/>. It decides what things do and which grids can be used now.</summary>
public interface IInventoryGame
{
    /// <summary>Finds out whether things can go into a grid and out of it, such as a chest that stands here. It is asked once, when the page opens.</summary>
    /// <param name="grid">The number of the grid.</param>
    /// <returns>Whether it is open. A grid that is not open still shows, but dark.</returns>
    bool IsOpen(int grid);

    /// <summary>Says where a thing goes when the player sends it, such as from the bag into the chest and back.</summary>
    /// <param name="place">The square, which is never empty.</param>
    /// <returns>The number of the grid. When it is not open, the page says so.</returns>
    int FindGoal(SquarePlace place);

    /// <summary>Uses a thing, such as putting it on, taking it off or eating it.</summary>
    /// <param name="place">The square, which is never empty.</param>
    /// <returns>What happened.</returns>
    InventoryReply Use(SquarePlace place);

    /// <summary>Lays a thing on the ground, such as with <see cref="ThingGrids.Take"/> and <see cref="GroundThings.Lay"/>.</summary>
    /// <param name="place">The square, which is never empty.</param>
    /// <returns>What happened.</returns>
    InventoryReply PutDown(SquarePlace place);
}
