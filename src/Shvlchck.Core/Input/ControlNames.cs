// 261229_code
// 261229_documentation
using System.Text.Json;

namespace Shvlchck.Core.Input;

/// <summary>What the keys and buttons are called, for players and in files.</summary>
internal static class ControlNames
{
    private const string LettersAndDigits = "ABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890";

    /// <summary>Made once, because a help line asks for a name in every picture.</summary>
    private static readonly string[] CharacterNames = [.. LettersAndDigits.Select(character => character.ToString())];

    private static readonly InputControl[] AllControls = Enum.GetValues<InputControl>();

    private static readonly string[] NamesInFiles =
        [.. AllControls.Select(control => JsonNamingPolicy.CamelCase.ConvertName(control.ToString()))];

    /// <summary>Gets the names that <c>input.json</c> uses, such as "keyLeft".</summary>
    public static IReadOnlyList<string> InFiles => NamesInFiles;

    public static string GetNameInFiles(InputControl control)
    {
        return NamesInFiles[(int)control];
    }

    /// <summary>Finds the control with a name from a file, or null when there is none.</summary>
    public static InputControl? FindByNameInFiles(string name)
    {
        int index = Array.IndexOf(NamesInFiles, name);
        return index < 0 ? null : AllControls[index];
    }

    public static ControlDevice FindDevice(InputControl control)
    {
        return control switch
        {
            < InputControl.MouseLeft => ControlDevice.Keyboard,
            < InputControl.GamepadSouth => ControlDevice.Mouse,
            _ => ControlDevice.Gamepad,
        };
    }

    /// <summary>Gives the plain direction of a stick for a steering one. Everything else stays as it is.</summary>
    public static InputControl ToPlain(InputControl control)
    {
        return IsSteering(control)
            ? control - (InputControl.GamepadLeftStickSteerLeft - InputControl.GamepadLeftStickLeft)
            : control;
    }

    /// <summary>Gives the steering direction of a stick for a plain one. Everything else stays as it is.</summary>
    public static InputControl ToSteering(InputControl control)
    {
        return control is >= InputControl.GamepadLeftStickLeft and <= InputControl.GamepadRightStickDown
            ? control + (InputControl.GamepadLeftStickSteerLeft - InputControl.GamepadLeftStickLeft)
            : control;
    }

    public static bool IsSteering(InputControl control)
    {
        return control is >= InputControl.GamepadLeftStickSteerLeft and <= InputControl.GamepadRightStickSteerDown;
    }

    /// <summary>Gives the name for what is printed on a key, such as "Comma" for a comma, which is hard to read alone.</summary>
    public static string GetNameOfPrint(string printed)
    {
        if (printed.Length != 1)
        {
            return printed;
        }

        char character = char.ToUpperInvariant(printed[0]);
        int index = LettersAndDigits.IndexOf(character);
        return index >= 0 ? CharacterNames[index] : character switch
        {
            '-' => "Minus",
            '=' => "Equals",
            '[' => "Left bracket",
            ']' => "Right bracket",
            '\\' => "Backslash",
            ';' => "Semicolon",
            '\'' => "Apostrophe",
            '`' => "Backquote",
            ',' => "Comma",
            '.' => "Period",
            '/' => "Slash",
            _ => character.ToString(),
        };
    }

    /// <summary>Gives the name of a control on a US keyboard, a mouse with three buttons and an Xbox gamepad.</summary>
    public static string GetUsualName(InputControl control)
    {
        return control switch
        {
            <= InputControl.Key0 => CharacterNames[(int)control],
            < InputControl.MouseLeft => GetNameOfKey(control),
            _ => GetNameOfButton(ToPlain(control)),
        };
    }

    private static string GetNameOfKey(InputControl key)
    {
        return key switch
        {
            InputControl.KeyEnter => "Enter",
            InputControl.KeyEscape => "Escape",
            InputControl.KeyBackspace => "Backspace",
            InputControl.KeyTab => "Tab",
            InputControl.KeySpace => "Space",
            InputControl.KeyMinus => "Minus",
            InputControl.KeyEquals => "Equals",
            InputControl.KeyLeftBracket => "Left bracket",
            InputControl.KeyRightBracket => "Right bracket",
            InputControl.KeyBackslash => "Backslash",
            InputControl.KeySemicolon => "Semicolon",
            InputControl.KeyApostrophe => "Apostrophe",
            InputControl.KeyGrave => "Backquote",
            InputControl.KeyComma => "Comma",
            InputControl.KeyPeriod => "Period",
            InputControl.KeySlash => "Slash",
            InputControl.KeyF1 => "F1",
            InputControl.KeyF2 => "F2",
            InputControl.KeyF3 => "F3",
            InputControl.KeyF4 => "F4",
            InputControl.KeyF5 => "F5",
            InputControl.KeyF6 => "F6",
            InputControl.KeyF7 => "F7",
            InputControl.KeyF8 => "F8",
            InputControl.KeyF9 => "F9",
            InputControl.KeyF10 => "F10",
            InputControl.KeyF11 => "F11",
            InputControl.KeyF12 => "F12",
            InputControl.KeyInsert => "Insert",
            InputControl.KeyHome => "Home",
            InputControl.KeyPageUp => "Page up",
            InputControl.KeyDelete => "Delete",
            InputControl.KeyEnd => "End",
            InputControl.KeyPageDown => "Page down",
            InputControl.KeyRight => "Right arrow",
            InputControl.KeyLeft => "Left arrow",
            InputControl.KeyDown => "Down arrow",
            InputControl.KeyUp => "Up arrow",
            InputControl.KeypadDivide => "Keypad divide",
            InputControl.KeypadMultiply => "Keypad multiply",
            InputControl.KeypadMinus => "Keypad minus",
            InputControl.KeypadPlus => "Keypad plus",
            InputControl.KeypadEnter => "Keypad Enter",
            InputControl.Keypad1 => "Keypad 1",
            InputControl.Keypad2 => "Keypad 2",
            InputControl.Keypad3 => "Keypad 3",
            InputControl.Keypad4 => "Keypad 4",
            InputControl.Keypad5 => "Keypad 5",
            InputControl.Keypad6 => "Keypad 6",
            InputControl.Keypad7 => "Keypad 7",
            InputControl.Keypad8 => "Keypad 8",
            InputControl.Keypad9 => "Keypad 9",
            InputControl.Keypad0 => "Keypad 0",
            InputControl.KeypadPeriod => "Keypad period",
            InputControl.KeyLeftControl => "Left Control",
            InputControl.KeyLeftShift => "Left Shift",
            InputControl.KeyLeftAlt => "Left Alt",
            InputControl.KeyRightControl => "Right Control",
            InputControl.KeyRightShift => "Right Shift",
            InputControl.KeyRightAlt => "Right Alt",
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "This is not a key."),
        };
    }

    private static string GetNameOfButton(InputControl button)
    {
        return button switch
        {
            InputControl.MouseLeft => "Left mouse button",
            InputControl.MouseMiddle => "Middle mouse button",
            InputControl.MouseRight => "Right mouse button",
            InputControl.GamepadSouth => "A button",
            InputControl.GamepadEast => "B button",
            InputControl.GamepadWest => "X button",
            InputControl.GamepadNorth => "Y button",
            InputControl.GamepadBack => "Back button",
            InputControl.GamepadStart => "Start button",
            InputControl.GamepadLeftStickPress => "Left stick press",
            InputControl.GamepadRightStickPress => "Right stick press",
            InputControl.GamepadLeftShoulder => "Left shoulder",
            InputControl.GamepadRightShoulder => "Right shoulder",
            InputControl.GamepadUp => "D-pad up",
            InputControl.GamepadDown => "D-pad down",
            InputControl.GamepadLeft => "D-pad left",
            InputControl.GamepadRight => "D-pad right",
            InputControl.GamepadLeftStickLeft => "Left stick left",
            InputControl.GamepadLeftStickRight => "Left stick right",
            InputControl.GamepadLeftStickUp => "Left stick up",
            InputControl.GamepadLeftStickDown => "Left stick down",
            InputControl.GamepadRightStickLeft => "Right stick left",
            InputControl.GamepadRightStickRight => "Right stick right",
            InputControl.GamepadRightStickUp => "Right stick up",
            InputControl.GamepadRightStickDown => "Right stick down",
            InputControl.GamepadLeftTrigger => "Left trigger",
            InputControl.GamepadRightTrigger => "Right trigger",
            _ => throw new ArgumentOutOfRangeException(nameof(button), button, "This is not a button."),
        };
    }
}
