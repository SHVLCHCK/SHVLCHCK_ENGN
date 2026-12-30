// 261229_code
// 261229_documentation
namespace Shvlchck.Core;

/// <summary>What a player holds in their hands. Each <see cref="InputControl"/> belongs to one of them.</summary>
public enum ControlDevice
{
    /// <summary>The keyboard with its keypad.</summary>
    Keyboard,

    /// <summary>The buttons of the mouse.</summary>
    Mouse,

    /// <summary>The buttons, sticks and triggers of a gamepad.</summary>
    Gamepad,
}
