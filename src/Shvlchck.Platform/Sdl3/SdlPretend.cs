// 270101_code
// 270101_documentation
using System.Runtime.InteropServices;

namespace Shvlchck.Platform.Sdl3;

/// <summary>SDL_VirtualJoystickDesc up to its last number. The functions after it stay empty.</summary>
[StructLayout(LayoutKind.Explicit, Size = 136)]
internal struct SdlVirtualJoystick
{
    /// <summary>The size of the whole structure, which tells SDL which version of it this is.</summary>
    [FieldOffset(0)]
    public uint Version;

    /// <summary>SDL_JoystickType, where 1 is a gamepad.</summary>
    [FieldOffset(4)]
    public ushort Type;

    [FieldOffset(12)]
    public ushort AxisCount;

    [FieldOffset(14)]
    public ushort ButtonCount;
}

/// <summary>The SDL3 functions for playing without a person: events of our own, and a gamepad that exists only inside SDL.</summary>
/// <remarks>Only <see cref="PretendPlayer"/>, <see cref="PretendGamepad"/> and tests use them. No exported game has them.</remarks>
internal static unsafe partial class SdlPretend
{
    /// <summary>SDL_HINT_WINDOW_ACTIVATE_WHEN_SHOWN: whether a new window takes the focus.</summary>
    public const string ActivateWindowHint = "SDL_WINDOW_ACTIVATE_WHEN_SHOWN";

    /// <summary>SDL_HINT_GAMECONTROLLER_IGNORE_DEVICES_EXCEPT: the only gamepads that SDL sees, besides the pretend ones.</summary>
    public const string OnlyGamepadsHint = "SDL_GAMECONTROLLER_IGNORE_DEVICES_EXCEPT";

    /// <summary>SDL_HINT_JOYSTICK_ALLOW_BACKGROUND_EVENTS: whether gamepads work while the window has no focus.</summary>
    public const string GamepadsInBackgroundHint = "SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS";

    /// <summary>A maker and a model that no real gamepad has, in the way that SDL writes them.</summary>
    public const string NoRealGamepad = "0xfffe/0xfffe";

    /// <summary>Puts an event at the end of the queue. Returns false when the filter leaves it out or the queue is full.</summary>
    [LibraryImport(SdlPlatform.LibraryName, EntryPoint = "SDL_PushEvent")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool PushEvent(SdlEvent* sdlEvent);

    /// <summary>Sets what is asked about every event before it gets into the queue, maybe on another thread. Null takes it away.</summary>
    [LibraryImport(SdlPlatform.LibraryName, EntryPoint = "SDL_SetEventFilter")]
    public static partial void SetEventFilter(delegate* unmanaged[Cdecl]<nint, SdlEvent*, byte> filter, nint userData);

    /// <summary>Plugs in a pretend gamepad and gives its number, or 0 when it fails.</summary>
    [LibraryImport(SdlPlatform.LibraryName, EntryPoint = "SDL_AttachVirtualJoystick")]
    public static partial uint AttachVirtualJoystick(in SdlVirtualJoystick description);

    [LibraryImport(SdlPlatform.LibraryName, EntryPoint = "SDL_DetachVirtualJoystick")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool DetachVirtualJoystick(uint id);

    [LibraryImport(SdlPlatform.LibraryName, EntryPoint = "SDL_OpenJoystick")]
    public static partial nint OpenJoystick(uint id);

    [LibraryImport(SdlPlatform.LibraryName, EntryPoint = "SDL_CloseJoystick")]
    public static partial void CloseJoystick(nint joystick);

    /// <summary>Presses or lets go of a button. SDL sends the event when it looks for events the next time.</summary>
    [LibraryImport(SdlPlatform.LibraryName, EntryPoint = "SDL_SetJoystickVirtualButton")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool SetVirtualButton(nint joystick, int button, [MarshalAs(UnmanagedType.U1)] bool isDown);

    /// <summary>Moves a stick or trigger, in the same way.</summary>
    [LibraryImport(SdlPlatform.LibraryName, EntryPoint = "SDL_SetJoystickVirtualAxis")]
    [return: MarshalAs(UnmanagedType.U1)]
    public static partial bool SetVirtualAxis(nint joystick, int axis, short value);

    /// <summary>Gives the list of everything that SDL knows about a window, or 0 when it fails.</summary>
    [LibraryImport(SdlPlatform.LibraryName, EntryPoint = "SDL_GetWindowProperties")]
    public static partial uint GetWindowProperties(SdlWindow* window);

    /// <summary>Reads one thing of such a list, such as the window as Windows knows it.</summary>
    [LibraryImport(SdlPlatform.LibraryName, EntryPoint = "SDL_GetPointerProperty", StringMarshalling = StringMarshalling.Utf8)]
    public static partial nint GetPointerProperty(uint properties, string name, nint defaultValue);
}
