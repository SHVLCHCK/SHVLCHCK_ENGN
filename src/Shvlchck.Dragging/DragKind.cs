// 261227_code
// 261227_documentation
namespace Shvlchck.Dragging;

/// <summary>How the player carries something, as <see cref="DragAndDrop{TThing, TPlace}.Kind"/> says.</summary>
public enum DragKind
{
    /// <summary>Nothing is carried.</summary>
    None,

    /// <summary>The mouse carries it with its button down.</summary>
    Held,

    /// <summary>It was clicked, and the next click says where it goes.</summary>
    Clicked,

    /// <summary>Keys or a gamepad carry it from place to place.</summary>
    Keys,
}
