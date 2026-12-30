// 261230_code
// 261229_documentation
using System.Runtime.InteropServices;

namespace Shvlchck.Platform.Sdl3;

/// <summary>Stands for SDL_Window, whose contents are private to SDL.</summary>
internal struct SdlWindow;

/// <summary>Stands for SDL_Gamepad, whose contents are private to SDL.</summary>
internal struct SdlGamepad;

/// <summary>SDL_InitFlags.</summary>
[Flags]
internal enum SdlInitFlags : uint
{
    Audio = 0x10,
    Video = 0x20,
    Gamepad = 0x2000,
}

/// <summary>SDL_WindowFlags.</summary>
[Flags]
internal enum SdlWindowFlags : ulong
{
    FullScreen = 0x1,
    Resizable = 0x20,
    Minimized = 0x40,
    InputFocus = 0x200,
    HighPixelDensity = 0x2000,
}

/// <summary>SDL_MessageBoxFlags.</summary>
[Flags]
internal enum SdlMessageBoxFlags : uint
{
    Error = 0x10,
    Information = 0x40,
}

/// <summary>SDL_MessageBoxButtonFlags.</summary>
[Flags]
internal enum SdlMessageBoxButtonFlags : uint
{
    None = 0,
    PressedByReturn = 0x1,
    PressedByEscape = 0x2,
}

/// <summary>SDL_MessageBoxButtonData.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct SdlMessageBoxButton
{
    public SdlMessageBoxButtonFlags Flags;
    public int Id;

    /// <summary>UTF-8 text.</summary>
    public nint Text;
}

/// <summary>SDL_MessageBoxData.</summary>
[StructLayout(LayoutKind.Sequential)]
internal unsafe struct SdlMessageBox
{
    public SdlMessageBoxFlags Flags;
    public SdlWindow* Window;

    /// <summary>UTF-8 text.</summary>
    public nint Title;

    /// <summary>UTF-8 text.</summary>
    public nint Message;

    public int ButtonCount;
    public SdlMessageBoxButton* Buttons;

    /// <summary>Null for the colors of the system.</summary>
    public nint ColorScheme;
}

/// <summary>SDL_DialogFileFilter. SDL reads it until the player answers, so it must stay in place until then.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct SdlFileFilter
{
    /// <summary>What the files are called, as UTF-8 text.</summary>
    public nint Name;

    /// <summary>The endings without their dots, with semicolons between them, as UTF-8 text.</summary>
    public nint Pattern;
}

/// <summary>SDL_Rect.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct SdlRectangle
{
    public int X;
    public int Y;
    public int Width;
    public int Height;
}

/// <summary>The SDL3 functions for starting up, windows, gamepads and events.</summary>
internal static unsafe partial class SdlPlatform
{
    public const string LibraryName = "SDL3";

    /// <summary>SDL_HINT_JOYSTICK_DIRECTINPUT: whether SDL also looks for gamepads with DirectInput, an old part of Windows.</summary>
    public const string DirectInputHint = "SDL_JOYSTICK_DIRECTINPUT";

    /// <summary>
    /// Whether SDL keeps a list of the keyboards and mice on Windows, with their names. SDL reads this setting when its video part
    /// starts, but its documentation does not list it.
    /// </summary>
    public const string KeyboardAndMouseListHint = "SDL_WINDOWS_DETECT_DEVICE_HOTPLUG";

    /// <summary>SDL_HINT_ENABLE_SCREEN_KEYBOARD: whether the system shows a keyboard on the screen while the player types.</summary>
    public const string ScreenKeyboardHint = "SDL_ENABLE_SCREEN_KEYBOARD";

    [LibraryImport(LibraryName, EntryPoint = "SDL_GetVersion")]
    public static partial int GetVersion();

    /// <summary>Returns UTF-8 text that SDL owns. Read it with <see cref="SdlError"/>.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_GetError")]
    public static partial byte* GetError();

    /// <summary>
    /// Changes one of SDL's settings. Returns false when an environment variable with the same name exists, which SDL prefers.
    /// </summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_SetHint", StringMarshalling = StringMarshalling.Utf8)]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool SetHint(string name, string value);

    [LibraryImport(LibraryName, EntryPoint = "SDL_InitSubSystem")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool InitSubSystem(SdlInitFlags flags);

    [LibraryImport(LibraryName, EntryPoint = "SDL_QuitSubSystem")]
    public static partial void QuitSubSystem(SdlInitFlags flags);

    [LibraryImport(LibraryName, EntryPoint = "SDL_CreateWindow", StringMarshalling = StringMarshalling.Utf8)]
    public static partial SdlWindow* CreateWindow(string title, int width, int height, SdlWindowFlags flags);

    [LibraryImport(LibraryName, EntryPoint = "SDL_DestroyWindow")]
    public static partial void DestroyWindow(SdlWindow* window);

    [LibraryImport(LibraryName, EntryPoint = "SDL_GetWindowID")]
    public static partial uint GetWindowId(SdlWindow* window);

    [LibraryImport(LibraryName, EntryPoint = "SDL_SetWindowTitle", StringMarshalling = StringMarshalling.Utf8)]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool SetWindowTitle(SdlWindow* window, string title);

    [LibraryImport(LibraryName, EntryPoint = "SDL_GetWindowFlags")]
    public static partial SdlWindowFlags GetWindowFlags(SdlWindow* window);

    [LibraryImport(LibraryName, EntryPoint = "SDL_SetWindowFullscreen")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool SetWindowFullscreen(SdlWindow* window, [MarshalAs(UnmanagedType.U1)] bool isFullScreen);

    /// <summary>Waits until the system has made the changes to the window, or for a tenth of a second at most.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_SyncWindow")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool SyncWindow(SdlWindow* window);

    /// <summary>Gives the size of the drawing area in real pixels, which can differ from the size the window was given.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_GetWindowSizeInPixels")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool GetWindowSizeInPixels(SdlWindow* window, out int width, out int height);

    /// <summary>Gives how many pixels one unit of the window is wide, or 0 when it fails.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_GetWindowPixelDensity")]
    public static partial float GetWindowPixelDensity(SdlWindow* window);

    /// <summary>Gives how many pixels are as wide as one unit in the system's own programs, or 0 when it fails.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_GetWindowDisplayScale")]
    public static partial float GetWindowDisplayScale(SdlWindow* window);

    /// <summary>Gives the number of the main display, or 0 when it fails.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_GetPrimaryDisplay")]
    public static partial uint GetPrimaryDisplay();

    /// <summary>Gives how much larger the system wants windows to be, in units of windows, or 0 when it fails.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_GetDisplayContentScale")]
    public static partial float GetDisplayContentScale(uint display);

    /// <summary>Gives the part of a display that no taskbar or menu bar covers, in units of windows.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_GetDisplayUsableBounds")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool GetDisplayUsableBounds(uint display, out SdlRectangle bounds);

    /// <summary>Gives a minimized window its size and place back.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_RestoreWindow")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool RestoreWindow(SdlWindow* window);

    /// <summary>Makes SDL send typed text as events.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_StartTextInput")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool StartTextInput(SdlWindow* window);

    [LibraryImport(LibraryName, EntryPoint = "SDL_StopTextInput")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool StopTextInput(SdlWindow* window);

    [LibraryImport(LibraryName, EntryPoint = "SDL_SetClipboardText", StringMarshalling = StringMarshalling.Utf8)]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool SetClipboardText(string text);

    /// <summary>Returns UTF-8 text that must be given back with <see cref="Free"/>. It is empty when nothing can be pasted.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_GetClipboardText")]
    public static partial nint GetClipboardText();

    [LibraryImport(LibraryName, EntryPoint = "SDL_free")]
    public static partial void Free(nint memory);

    /// <summary>Opens the system's window for choosing a file. The answer arrives later, and maybe on another thread.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_ShowOpenFileDialog", StringMarshalling = StringMarshalling.Utf8)]
    public static partial void ShowOpenFileDialog(
        delegate* unmanaged[Cdecl]<nint, byte**, int, void> callback,
        nint userData,
        SdlWindow* window,
        SdlFileFilter* filters,
        int filterCount,
        string? startPath,
        [MarshalAs(UnmanagedType.U1)] bool allowsMany);

    /// <summary>Opens the system's window for saving a file, with the same way of answering.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_ShowSaveFileDialog", StringMarshalling = StringMarshalling.Utf8)]
    public static partial void ShowSaveFileDialog(
        delegate* unmanaged[Cdecl]<nint, byte**, int, void> callback,
        nint userData,
        SdlWindow* window,
        SdlFileFilter* filters,
        int filterCount,
        string? startPath);

    /// <summary>Opens the system's window for choosing a folder, with the same way of answering.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_ShowOpenFolderDialog", StringMarshalling = StringMarshalling.Utf8)]
    public static partial void ShowOpenFolderDialog(
        delegate* unmanaged[Cdecl]<nint, byte**, int, void> callback,
        nint userData,
        SdlWindow* window,
        string? startPath,
        [MarshalAs(UnmanagedType.U1)] bool allowsMany);

    /// <summary>Makes SDL send events for a gamepad. Returns null when it was unplugged or cannot be read.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_OpenGamepad")]
    public static partial SdlGamepad* OpenGamepad(uint id);

    /// <summary>Gives what is printed on one of the four large buttons, or 0 when SDL does not know.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_GetGamepadButtonLabel")]
    public static partial SdlGamepadButtonLabel GetGamepadButtonLabel(SdlGamepad* gamepad, int button);

    /// <summary>Gives the letter that a key writes on the player's keyboard, as a number of Unicode, or something else for other keys.</summary>
    /// <param name="scancode">The place of the key.</param>
    /// <param name="modifiers">What is held together with it.</param>
    /// <param name="isForKeyEvent">Whether to give the same number as an event has, in which the upper row of a French keyboard has digits.</param>
    [LibraryImport(LibraryName, EntryPoint = "SDL_GetKeyFromScancode")]
    public static partial uint GetKeyFromScancode(
        SdlScancode scancode, SdlKeyModifiers modifiers, [MarshalAs(UnmanagedType.U1)] bool isForKeyEvent);

    [LibraryImport(LibraryName, EntryPoint = "SDL_CloseGamepad")]
    public static partial void CloseGamepad(SdlGamepad* gamepad);

    /// <summary>
    /// Runs the two motors for a while, in place of what they did before. Returns false for a gamepad that cannot vibrate.
    /// </summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_RumbleGamepad")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool RumbleGamepad(SdlGamepad* gamepad, ushort lowFrequency, ushort highFrequency, uint milliseconds);

    /// <summary>Asks the system to open an address with the program that is meant for it.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_OpenURL", StringMarshalling = StringMarshalling.Utf8)]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool OpenUrl(string url);

    /// <summary>Shows a message and waits until it is closed. It works before SDL is started and without a graphics card.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_ShowSimpleMessageBox", StringMarshalling = StringMarshalling.Utf8)]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool ShowSimpleMessageBox(SdlMessageBoxFlags flags, string title, string message, SdlWindow* window);

    /// <summary>Shows a message with buttons of our own and waits for one. The number is -1 when the player closed it otherwise.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_ShowMessageBox")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool ShowMessageBox(in SdlMessageBox messageBox, out int buttonId);

    [LibraryImport(LibraryName, EntryPoint = "SDL_PollEvent")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool PollEvent(out SdlEvent sdlEvent);

    /// <summary>Waits for an event. A null pointer leaves the event in the queue.</summary>
    [LibraryImport(LibraryName, EntryPoint = "SDL_WaitEventTimeout")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool WaitEventTimeout(SdlEvent* sdlEvent, int timeoutMilliseconds);
}
