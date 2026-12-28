// 261228_code
// 261228_documentation
namespace Shvlchck.Core;

/// <summary>What the keyboard is for at the moment, which a program chooses with the <c>Typing</c> property of its window.</summary>
public enum TypingMode
{
    /// <summary>The keyboard only does the actions of <c>input.json</c>, as every game expects. <see cref="InputState.Keystrokes"/> is empty.</summary>
    Off,

    /// <summary>
    /// The keyboard also moves between buttons and other controls. <see cref="InputState.Keystrokes"/> has keys such as Tab and Enter,
    /// shortcuts and pasted text. All actions work too.
    /// </summary>
    Controls,

    /// <summary>
    /// The player types into a field. <see cref="InputState.Keystrokes"/> has the letters too, and the keyboard does no actions, apart
    /// from those on F1 to F12. The mouse and gamepads work as always.
    /// </summary>
    Text,
}
