// 261228_code
// 261228_documentation
namespace Shvlchck.Core;

/// <summary>One thing that the player did with the keyboard to type or to use controls. <see cref="InputState.Keystrokes"/> has them in order.</summary>
/// <remarks>It uses the letters that are printed on the player's keyboard, unlike actions, which use the places of the keys.</remarks>
public readonly record struct Keystroke
{
    /// <summary>Gets what it stands for, which says which of the other values count.</summary>
    public KeystrokeKind Kind { get; private init; }

    /// <summary>Gets the typed or pasted text. It is empty for keys and shortcuts.</summary>
    /// <remarks>It can have characters that a font does not have, such as emoji.</remarks>
    public string Text { get => field ?? ""; private init; }

    /// <summary>Gets the key, when <see cref="Kind"/> is <see cref="KeystrokeKind.Key"/>.</summary>
    public EditingKey Key { get; private init; }

    /// <summary>Gets the small letter or the digit of a shortcut, such as 'z' for undo.</summary>
    public char Letter { get; private init; }

    /// <summary>Gets whether a Shift key was held.</summary>
    public bool HasShift { get; private init; }

    /// <summary>Gets whether a Control key was held, or a Command key on a Mac. It is always true for a shortcut.</summary>
    public bool HasControl { get; private init; }

    /// <summary>Gets whether the system repeated it because the player goes on holding the key.</summary>
    public bool IsRepeat { get; private init; }

    /// <summary>Creates typed text.</summary>
    /// <param name="text">The text, which is not empty.</param>
    /// <returns>The keystroke.</returns>
    public static Keystroke ForText(string text)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);
        return new Keystroke { Kind = KeystrokeKind.Text, Text = text };
    }

    /// <summary>Creates pasted text.</summary>
    /// <param name="text">The text, which is not empty.</param>
    /// <returns>The keystroke.</returns>
    public static Keystroke ForPaste(string text)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);
        return new Keystroke { Kind = KeystrokeKind.Paste, Text = text };
    }

    /// <summary>Creates a key that moves or removes something.</summary>
    /// <param name="key">The key.</param>
    /// <param name="hasShift">Whether a Shift key is held.</param>
    /// <param name="hasControl">Whether a Control key is held.</param>
    /// <param name="isRepeat">Whether the player goes on holding the key.</param>
    /// <returns>The keystroke.</returns>
    public static Keystroke ForKey(EditingKey key, bool hasShift = false, bool hasControl = false, bool isRepeat = false)
    {
        return new Keystroke
        {
            Kind = KeystrokeKind.Key,
            Key = key,
            HasShift = hasShift,
            HasControl = hasControl,
            IsRepeat = isRepeat,
        };
    }

    /// <summary>Creates a letter or digit that is pressed together with Control.</summary>
    /// <param name="letter">A small letter from a to z, or a digit.</param>
    /// <param name="hasShift">Whether a Shift key is held too.</param>
    /// <param name="isRepeat">Whether the player goes on holding the key.</param>
    /// <returns>The keystroke.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when it is another character.
    /// </exception>
    public static Keystroke ForShortcut(char letter, bool hasShift = false, bool isRepeat = false)
    {
        if (!IsShortcutLetter(letter))
        {
            throw new ArgumentException($"'{letter}' cannot be a shortcut. Use a small letter from a to z, or a digit.", nameof(letter));
        }

        return new Keystroke
        {
            Kind = KeystrokeKind.Shortcut,
            Letter = letter,
            HasShift = hasShift,
            HasControl = true,
            IsRepeat = isRepeat,
        };
    }

    /// <summary>Says whether it is one of the keys, whatever else is held.</summary>
    /// <param name="key">The key.</param>
    /// <returns>True when this is that key.</returns>
    public bool Is(EditingKey key)
    {
        return Kind == KeystrokeKind.Key && Key == key;
    }

    /// <summary>Says whether it is a shortcut.</summary>
    /// <param name="letter">The small letter or the digit.</param>
    /// <param name="hasShift">Whether Shift has to be held too.</param>
    /// <returns>True when this is that shortcut.</returns>
    public bool IsShortcut(char letter, bool hasShift = false)
    {
        return Kind == KeystrokeKind.Shortcut && Letter == letter && HasShift == hasShift;
    }

    internal static bool IsShortcutLetter(char letter)
    {
        return letter is (>= 'a' and <= 'z') or (>= '0' and <= '9');
    }
}
