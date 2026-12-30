// 261228_code
// 261228_documentation
namespace Shvlchck.Core;

/// <summary>What a <see cref="Keystroke"/> stands for.</summary>
public enum KeystrokeKind
{
    /// <summary>Typed text, usually one letter. <see cref="Keystroke.Text"/> has it.</summary>
    Text,

    /// <summary>Text that the player pasted. <see cref="Keystroke.Text"/> has it, with its line ends.</summary>
    Paste,

    /// <summary>A key that moves or removes something. <see cref="Keystroke.Key"/> says which one.</summary>
    Key,

    /// <summary>A letter or digit together with Control, or with Command on a Mac. <see cref="Keystroke.Letter"/> says which one.</summary>
    Shortcut,
}
