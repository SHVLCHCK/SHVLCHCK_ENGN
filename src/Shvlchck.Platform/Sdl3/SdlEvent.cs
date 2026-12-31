// 261230_code
// 261230_documentation
using System.Runtime.InteropServices;

namespace Shvlchck.Platform.Sdl3;

/// <summary>The parts of the SDL_Event union that the engine reads.</summary>
/// <remarks>
/// SDL writes up to 128 bytes, so the size must match even though few fields are listed. Several fields share the same
/// place, because each kind of event uses it for something else.
/// </remarks>
[StructLayout(LayoutKind.Explicit, Size = 128)]
internal struct SdlEvent
{
    [FieldOffset(0)]
    public SdlEventType Type;

    /// <summary>Nanoseconds since SDL started. This also gives the structure the 8-byte alignment SDL expects.</summary>
    [FieldOffset(8)]
    public ulong Timestamp;

    /// <summary>The windowID of window, keyboard and mouse events.</summary>
    [FieldOffset(16)]
    public uint WindowId;

    /// <summary>The which field of gamepad events, which says which gamepad it is.</summary>
    [FieldOffset(16)]
    public uint GamepadId;

    /// <summary>SDL_GamepadButtonEvent.button.</summary>
    [FieldOffset(20)]
    public SdlGamepadButton GamepadButton;

    /// <summary>SDL_GamepadAxisEvent.axis.</summary>
    [FieldOffset(20)]
    public SdlGamepadAxis GamepadAxis;

    /// <summary>SDL_KeyboardEvent.scancode.</summary>
    [FieldOffset(24)]
    public SdlScancode Scancode;

    /// <summary>SDL_KeyboardEvent.key, which is the letter that the key has on the player's keyboard.</summary>
    [FieldOffset(28)]
    public uint KeyCode;

    /// <summary>SDL_KeyboardEvent.mod.</summary>
    [FieldOffset(32)]
    public SdlKeyModifiers KeyModifiers;

    /// <summary>SDL_KeyboardEvent.repeat. It is a C bool, which is 1 for true.</summary>
    [FieldOffset(37)]
    public byte KeyRepeat;

    /// <summary>The text of SDL_TextInputEvent as UTF-8 text.</summary>
    [FieldOffset(24)]
    public nint Text;

    /// <summary>The x of SDL_MouseWheelEvent. To the right is above 0.</summary>
    [FieldOffset(24)]
    public float WheelX;

    /// <summary>The y of SDL_MouseWheelEvent. Away from the player is above 0.</summary>
    [FieldOffset(28)]
    public float WheelY;

    /// <summary>SDL_MouseButtonEvent.button.</summary>
    [FieldOffset(24)]
    public SdlMouseButton MouseButton;

    /// <summary>SDL_GamepadAxisEvent.value, from -32768 to 32767. Down and right are above 0.</summary>
    [FieldOffset(24)]
    public short GamepadAxisValue;

    /// <summary>The x of SDL_MouseMotionEvent, in units of the window.</summary>
    [FieldOffset(28)]
    public float MouseX;

    /// <summary>The y of SDL_MouseMotionEvent, in units of the window.</summary>
    [FieldOffset(32)]
    public float MouseY;

    /// <summary>The data of SDL_DropEvent, which is the path of a dropped file as UTF-8 text.</summary>
    [FieldOffset(40)]
    public nint DropData;
}

/// <summary>The SDL_EventType values that the engine handles.</summary>
internal enum SdlEventType : uint
{
    Quit = 0x100,
    WindowFocusLost = 0x20F,
    WindowCloseRequested = 0x210,
    KeyDown = 0x300,
    KeyUp = 0x301,
    TextInput = 0x303,
    MouseMotion = 0x400,
    MouseButtonDown = 0x401,
    MouseButtonUp = 0x402,
    MouseWheel = 0x403,
    GamepadAxisMotion = 0x650,
    GamepadButtonDown = 0x651,
    GamepadButtonUp = 0x652,
    GamepadAdded = 0x653,
    GamepadRemoved = 0x654,
    DropFile = 0x1000,
}

/// <summary>
/// The SDL_Scancode values that start or end a row of keys, that move through text or that belong to the computer. They stand for places
/// on the keyboard, not for letters.
/// </summary>
internal enum SdlScancode
{
    A = 4,
    Digit1 = 30,
    Return = 40,
    Escape = 41,
    Backspace = 42,
    Tab = 43,
    Space = 44,
    Semicolon = 51,
    F1 = 58,
    F12 = 69,
    Insert = 73,
    Home = 74,
    PageUp = 75,
    Delete = 76,
    End = 77,
    PageDown = 78,
    Right = 79,
    Left = 80,
    Down = 81,
    Up = 82,
    KeypadDivide = 84,
    KeypadEnter = 88,
    Keypad1 = 89,
    Keypad2 = 90,
    Keypad3 = 91,
    Keypad4 = 92,
    Keypad6 = 94,
    Keypad7 = 95,
    Keypad8 = 96,
    Keypad9 = 97,
    KeypadPeriod = 99,
    Mute = 127,
    VolumeUp = 128,
    VolumeDown = 129,
    LeftControl = 224,
    RightControl = 228,
    RightAlt = 230,
}

/// <summary>The SDL_Keymod values that the engine handles.</summary>
[Flags]
internal enum SdlKeyModifiers : ushort
{
    None = 0,
    Shift = 0x3,
    Control = 0xC0,
    Alt = 0x300,

    /// <summary>The Command keys of a Mac, and the Windows keys.</summary>
    Command = 0xC00,

    /// <summary>Num Lock is on, so the keypad writes digits.</summary>
    NumLock = 0x1000,
}

/// <summary>The SDL_BUTTON values that the engine handles.</summary>
internal enum SdlMouseButton : byte
{
    Left = 1,
    Middle = 2,
    Right = 3,
}

/// <summary>The SDL_GamepadButton values that the engine handles, as the one byte that events use.</summary>
internal enum SdlGamepadButton : byte
{
    South = 0,
    Back = 4,
    Start = 6,
    DpadRight = 14,
}

/// <summary>SDL_GamepadButtonLabel: what is printed on a button.</summary>
internal enum SdlGamepadButtonLabel
{
    Unknown,
    A,
    B,
    X,
    Y,
    Cross,
    Circle,
    Square,
    Triangle,
}

/// <summary>SDL_GamepadAxis, as the one byte that events use.</summary>
internal enum SdlGamepadAxis : byte
{
    LeftX = 0,
    LeftY = 1,
    RightX = 2,
    RightY = 3,
    LeftTrigger = 4,
    RightTrigger = 5,
}
