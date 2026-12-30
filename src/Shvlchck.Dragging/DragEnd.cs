// 261227_code
// 261228_documentation
namespace Shvlchck.Dragging;

/// <summary>How the way of a carried thing ended. Only <see cref="Dropped"/> should change the game. In all other cases the thing goes back.</summary>
public enum DragEnd
{
    /// <summary>Nothing ended in this step.</summary>
    None,

    /// <summary>It was let go at a place that accepts it.</summary>
    Dropped,

    /// <summary>It was let go at a place that does not accept it.</summary>
    Refused,

    /// <summary>It was let go where there is no place.</summary>
    LetGoElsewhere,

    /// <summary>It was carried with the button held, and the mouse left the window.</summary>
    LeftWindow,

    /// <summary>The game called <see cref="DragAndDrop{TThing, TPlace}.Interrupt"/>, such as for a pause or a lost focus.</summary>
    Interrupted,

    /// <summary>The player put it back, or it can no longer be picked up.</summary>
    TakenBack,
}
