// 261228_code
// 261228_documentation
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Platform.Sdl3;

namespace Shvlchck.Platform;

/// <summary>Turns the keyboard into <see cref="Keystroke"/>s, and decides which keys may still do actions.</summary>
internal sealed class TypingKeyboard
{
    /// <summary>More than anybody pastes on purpose. Without a limit, a huge text could stop the program for a long time.</summary>
    private const int LongestPaste = 1_000_000;

    private static readonly EditingKey?[] KeysByScancode = CreateKeys();

    /// <summary>The keys that went down while the player typed. They do no action until they are let go, also when the typing ends before.</summary>
    private readonly HashSet<SdlScancode> typedKeys = [];

    public TypingMode Mode { get; set; }

    /// <summary>Gets what was typed since the last <see cref="EndStep"/>. Each list stays as it is.</summary>
    public IReadOnlyList<Keystroke> Keystrokes { get; private set; } = [];

    /// <summary>Call this after a simulation step has seen the input.</summary>
    public void EndStep()
    {
        Keystrokes = [];
    }

    /// <summary>Another window gets the news when keys are let go, so forget which ones were down.</summary>
    public void ReleaseAll()
    {
        typedKeys.Clear();
    }

    /// <summary>Handles a key that goes down or is repeated.</summary>
    /// <returns>True when the key may do an action too.</returns>
    public bool HandleKeyDown(in SdlEvent sdlEvent)
    {
        if (Mode == TypingMode.Off)
        {
            return !typedKeys.Contains(sdlEvent.Scancode);
        }

        AddKey(sdlEvent);

        if (Mode == TypingMode.Text && sdlEvent.Scancode is not (>= SdlScancode.F1 and <= SdlScancode.F12))
        {
            typedKeys.Add(sdlEvent.Scancode);
        }

        return !typedKeys.Contains(sdlEvent.Scancode);
    }

    public void HandleKeyUp(in SdlEvent sdlEvent)
    {
        typedKeys.Remove(sdlEvent.Scancode);
    }

    /// <param name="text">The typed text as UTF-8 text, which SDL frees soon after the event.</param>
    public void HandleText(nint text)
    {
        if (Mode == TypingMode.Text && Marshal.PtrToStringUTF8(text) is { Length: > 0 } typed)
        {
            Add(Keystroke.ForText(typed));
        }
    }

    private void AddKey(in SdlEvent sdlEvent)
    {
        SdlKeyModifiers modifiers = sdlEvent.KeyModifiers;
        bool hasShift = (modifiers & SdlKeyModifiers.Shift) != 0;
        bool hasControl = IsControlHeld(modifiers);
        bool isRepeat = sdlEvent.KeyRepeat != 0;

        if (sdlEvent.Scancode == SdlScancode.Insert)
        {
            AddOldShortcut(hasShift, hasControl, isRepeat);
        }
        else if (FindKey(sdlEvent.Scancode, modifiers) is EditingKey key)
        {
            // The space arrives as text too, and must not count twice.
            if (key != EditingKey.Space || Mode != TypingMode.Text)
            {
                Add(Keystroke.ForKey(key, hasShift, hasControl, isRepeat));
            }
        }
        else if (hasControl && FindLetter(sdlEvent.KeyCode) is char letter)
        {
            AddShortcut(letter, hasShift, isRepeat);
        }
    }

    /// <summary>Insert with Control copies and Insert with Shift pastes, in Windows programs of all ages.</summary>
    private void AddOldShortcut(bool hasShift, bool hasControl, bool isRepeat)
    {
        if (hasControl)
        {
            AddShortcut('c', hasShift: false, isRepeat);
        }
        else if (hasShift)
        {
            AddShortcut('v', hasShift: false, isRepeat);
        }
    }

    private void AddShortcut(char letter, bool hasShift, bool isRepeat)
    {
        if (letter != 'v')
        {
            Add(Keystroke.ForShortcut(letter, hasShift, isRepeat));
        }
        else if (Clipboard.Read(LongestPaste) is { Length: > 0 } text)
        {
            Add(Keystroke.ForPaste(text));
        }
    }

    private void Add(Keystroke keystroke)
    {
        Keystrokes = [.. Keystrokes, keystroke];
    }

    /// <summary>The right Alt key of many keyboards arrives as Control with Alt, and writes characters such as @.</summary>
    private static bool IsControlHeld(SdlKeyModifiers modifiers)
    {
        SdlKeyModifiers control = OperatingSystem.IsMacOS() ? SdlKeyModifiers.Command : SdlKeyModifiers.Control;
        return (modifiers & control) != 0 && (modifiers & SdlKeyModifiers.Alt) == 0;
    }

    private static EditingKey? FindKey(SdlScancode scancode, SdlKeyModifiers modifiers)
    {
        bool isKeypadKey = scancode is >= SdlScancode.Keypad1 and <= SdlScancode.KeypadPeriod;

        if (isKeypadKey && (modifiers & SdlKeyModifiers.NumLock) != 0)
        {
            return null;
        }

        return (int)scancode >= 0 && (int)scancode < KeysByScancode.Length ? KeysByScancode[(int)scancode] : null;
    }

    private static char? FindLetter(uint keyCode)
    {
        return keyCode is (>= 'a' and <= 'z') or (>= '0' and <= '9') ? (char)keyCode : null;
    }

    private static EditingKey?[] CreateKeys()
    {
        EditingKey?[] keys = new EditingKey?[(int)SdlScancode.KeypadPeriod + 1];
        keys[(int)SdlScancode.Return] = EditingKey.Enter;
        keys[(int)SdlScancode.KeypadEnter] = EditingKey.Enter;
        keys[(int)SdlScancode.Escape] = EditingKey.Escape;
        keys[(int)SdlScancode.Backspace] = EditingKey.Backspace;
        keys[(int)SdlScancode.Tab] = EditingKey.Tab;
        keys[(int)SdlScancode.Space] = EditingKey.Space;
        keys[(int)SdlScancode.Home] = EditingKey.Home;
        keys[(int)SdlScancode.PageUp] = EditingKey.PageUp;
        keys[(int)SdlScancode.Delete] = EditingKey.Delete;
        keys[(int)SdlScancode.End] = EditingKey.End;
        keys[(int)SdlScancode.PageDown] = EditingKey.PageDown;
        keys[(int)SdlScancode.Right] = EditingKey.Right;
        keys[(int)SdlScancode.Left] = EditingKey.Left;
        keys[(int)SdlScancode.Down] = EditingKey.Down;
        keys[(int)SdlScancode.Up] = EditingKey.Up;

        // The keypad does this only while Num Lock is off.
        keys[(int)SdlScancode.Keypad1] = EditingKey.End;
        keys[(int)SdlScancode.Keypad2] = EditingKey.Down;
        keys[(int)SdlScancode.Keypad3] = EditingKey.PageDown;
        keys[(int)SdlScancode.Keypad4] = EditingKey.Left;
        keys[(int)SdlScancode.Keypad6] = EditingKey.Right;
        keys[(int)SdlScancode.Keypad7] = EditingKey.Home;
        keys[(int)SdlScancode.Keypad8] = EditingKey.Up;
        keys[(int)SdlScancode.Keypad9] = EditingKey.PageUp;
        keys[(int)SdlScancode.KeypadPeriod] = EditingKey.Delete;
        return keys;
    }
}
