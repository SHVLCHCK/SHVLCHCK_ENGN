// 261227_code
// 261227_documentation
namespace Shvlchck.Games.CallASpade.Dragging;

/// <summary>How the way of a thing ended. Only <see cref="Dropped"/> changes anything. In all other cases it goes back to where it was.</summary>
internal enum DragEnd
{
    /// <summary>Nothing ended in this step.</summary>
    None,

    /// <summary>It was let go at a place that accepts it.</summary>
    Dropped,

    /// <summary>It was let go at a place that does not accept it.</summary>
    Refused,

    /// <summary>It was let go where there is no place.</summary>
    LetGoElsewhere,

    /// <summary>The mouse carried it out of the window.</summary>
    LeftWindow,

    /// <summary>The game was interrupted, such as by a pause or by another window.</summary>
    Interrupted,

    /// <summary>The player put it back.</summary>
    TakenBack,
}

/// <summary>What happened to a thing in one step.</summary>
/// <param name="End">How its way ended, or that it did not.</param>
/// <param name="Thing">The thing, when its way ended.</param>
/// <param name="Place">The place where it was let go, or null.</param>
internal readonly record struct DragResult<TThing, TPlace>(DragEnd End, TThing Thing, TPlace? Place)
    where TThing : struct
    where TPlace : struct;
