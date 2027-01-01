// 270101_code
// 270101_documentation
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Platform.Sdl3;

namespace Shvlchck.Platform;

/// <summary>Uses the keyboard, the mouse and a gamepad in one window, as a person would, for a test that plays in the real window.</summary>
/// <remarks>
/// Nothing of it reaches the system: each press is an event of SDL for this window alone, and the gamepad exists only inside SDL. The real
/// keyboard, mouse and gamepads do nothing in the window meanwhile, so somebody can use the computer for other things.<br/>
/// Only the program <c>tools/Shvlchck.Walk</c> and tests use it. An exported game does not have it.
/// </remarks>
internal sealed unsafe partial class PretendPlayer : IDisposable
{
    /// <summary>Whether this thread is just sending an event of the pretend player, which the filter lets through.</summary>
    [ThreadStatic]
    private static bool isSending;

    private readonly PlatformWindow window;
    private readonly uint windowId;
    private readonly PretendGamepad gamepad;
    private Vector2 pointer;

    /// <summary>Sits down at a window, puts it behind all others and plugs the gamepad in.</summary>
    /// <param name="window">The window. <see cref="PrepareQuietWindow"/> has to come before its session.</param>
    public PretendPlayer(PlatformWindow window)
    {
        this.window = window;
        windowId = SdlPlatform.GetWindowId(window.Handle);
        SdlPretend.SetEventFilter(&KeepEvent, 0);
        PutBehindOthers(window.Handle);
        gamepad = new PretendGamepad();
    }

    /// <summary>
    /// Lets the next window open without taking the focus, and lets SDL see no real gamepad. Call it before the <see cref="PlatformSession"/>.
    /// </summary>
    public static void PrepareQuietWindow()
    {
        SdlPlatform.SetHint(SdlPretend.ActivateWindowHint, "0");
        SdlPlatform.SetHint(SdlPretend.OnlyGamepadsHint, SdlPretend.NoRealGamepad);
        SdlPlatform.SetHint(SdlPretend.GamepadsInBackgroundHint, "1");
    }

    /// <summary>Presses or lets go of a key, a mouse button, or a button, trigger or stick of the gamepad.</summary>
    /// <remarks>It arrives when the window handles its events the next time. A stick goes as far as it can, and back to its middle.</remarks>
    public void Set(InputControl control, bool isDown)
    {
        if (ControlTable.FindScancode(control) is SdlScancode key)
        {
            SetKey(key, isDown);
        }
        else if (FindMouseButton(control) is SdlMouseButton mouseButton)
        {
            SetMouseButton(mouseButton, isDown);
        }
        else if (FindGamepadButton(control) is SdlGamepadButton button)
        {
            gamepad.SetButton(button, isDown);
        }
        else
        {
            (SdlGamepadAxis axis, short rest, short pressed) = FindAxis(control);
            gamepad.SetAxis(axis, isDown ? pressed : rest);
        }
    }

    /// <summary>Moves the mouse pointer of the window. The real one stays where it is.</summary>
    /// <param name="pixel">The place from the top left corner of the drawing area, in pixels.</param>
    public void MovePointer(Vector2 pixel)
    {
        pointer = pixel / SdlPlatform.GetWindowPixelDensity(window.Handle);
        Send(new SdlEvent { Type = SdlEventType.MouseMotion, WindowId = windowId, MouseX = pointer.X, MouseY = pointer.Y });
    }

    /// <summary>Clicks the button that closes the window.</summary>
    public void CloseWindow()
    {
        Send(new SdlEvent { Type = SdlEventType.WindowCloseRequested, WindowId = windowId });
    }

    public void Dispose()
    {
        gamepad.Dispose();
        SdlPretend.SetEventFilter(null, 0);
    }

    /// <summary>
    /// Says whether an event may reach the window. The keys and the mouse of whoever uses the computer may not, and neither may the news that
    /// they clicked another window, because a game would pause. Closing the window and everything else may.
    /// </summary>
    /// <param name="type">What happened.</param>
    /// <param name="isOurs">Whether the pretend player did it.</param>
    internal static bool IsLetThrough(SdlEventType type, bool isOurs)
    {
        bool isFromPerson = type is (>= SdlEventType.KeyDown and <= SdlEventType.MouseWheel) or SdlEventType.DropFile;
        return isOurs || !(isFromPerson || type == SdlEventType.WindowFocusLost);
    }

    /// <summary>Gives the stick or trigger of a control, where it rests, and where it is when it is pressed.</summary>
    /// <exception cref="ArgumentException">Thrown when it is no stick or trigger.</exception>
    private static (SdlGamepadAxis Axis, short AtRest, short Pressed) FindAxis(InputControl control)
    {
        return control switch
        {
            InputControl.GamepadLeftStickLeft or InputControl.GamepadLeftStickSteerLeft => (SdlGamepadAxis.LeftX, 0, short.MinValue),
            InputControl.GamepadLeftStickRight or InputControl.GamepadLeftStickSteerRight => (SdlGamepadAxis.LeftX, 0, short.MaxValue),
            InputControl.GamepadLeftStickUp or InputControl.GamepadLeftStickSteerUp => (SdlGamepadAxis.LeftY, 0, short.MinValue),
            InputControl.GamepadLeftStickDown or InputControl.GamepadLeftStickSteerDown => (SdlGamepadAxis.LeftY, 0, short.MaxValue),
            InputControl.GamepadRightStickLeft or InputControl.GamepadRightStickSteerLeft => (SdlGamepadAxis.RightX, 0, short.MinValue),
            InputControl.GamepadRightStickRight or InputControl.GamepadRightStickSteerRight => (SdlGamepadAxis.RightX, 0, short.MaxValue),
            InputControl.GamepadRightStickUp or InputControl.GamepadRightStickSteerUp => (SdlGamepadAxis.RightY, 0, short.MinValue),
            InputControl.GamepadRightStickDown or InputControl.GamepadRightStickSteerDown => (SdlGamepadAxis.RightY, 0, short.MaxValue),
            InputControl.GamepadLeftTrigger => (SdlGamepadAxis.LeftTrigger, short.MinValue, short.MaxValue),
            InputControl.GamepadRightTrigger => (SdlGamepadAxis.RightTrigger, short.MinValue, short.MaxValue),
            _ => throw new ArgumentException($"{control} is no stick or trigger.", nameof(control)),
        };
    }

    private static SdlMouseButton? FindMouseButton(InputControl control)
    {
        return control switch
        {
            InputControl.MouseLeft => SdlMouseButton.Left,
            InputControl.MouseMiddle => SdlMouseButton.Middle,
            InputControl.MouseRight => SdlMouseButton.Right,
            _ => null,
        };
    }

    private static SdlGamepadButton? FindGamepadButton(InputControl control)
    {
        for (SdlGamepadButton button = SdlGamepadButton.South; button <= SdlGamepadButton.DpadRight; button++)
        {
            if (ControlTable.Find(button) == control)
            {
                return button;
            }
        }

        return null;
    }

    private void SetKey(SdlScancode key, bool isDown)
    {
        Send(new SdlEvent
        {
            Type = isDown ? SdlEventType.KeyDown : SdlEventType.KeyUp,
            WindowId = windowId,
            Scancode = key,
            KeyCode = SdlPlatform.GetKeyFromScancode(key, SdlKeyModifiers.None, isForKeyEvent: true),
        });
    }

    private void SetMouseButton(SdlMouseButton button, bool isDown)
    {
        Send(new SdlEvent
        {
            Type = isDown ? SdlEventType.MouseButtonDown : SdlEventType.MouseButtonUp,
            WindowId = windowId,
            MouseButton = button,
            MouseX = pointer.X,
            MouseY = pointer.Y,
        });
    }

    private static void Send(SdlEvent sdlEvent)
    {
        isSending = true;
        bool isSent = SdlPretend.PushEvent(&sdlEvent);
        isSending = false;

        if (!isSent)
        {
            throw SdlError.Create($"The pretend player could not send {sdlEvent.Type} to the window.");
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte KeepEvent(nint userData, SdlEvent* sdlEvent)
    {
        return IsLetThrough(sdlEvent->Type, isSending) ? (byte)1 : (byte)0;
    }

    /// <summary>Puts the window behind those of other programs, without giving it the focus. SDL cannot do this. On a Mac it stays in front.</summary>
    private static void PutBehindOthers(SdlWindow* window)
    {
        const nint Bottom = 1;
        const uint KeepsSizePlaceAndFocus = 0x1 | 0x2 | 0x10;

        if (OperatingSystem.IsWindows())
        {
            nint handle = SdlPretend.GetPointerProperty(SdlPretend.GetWindowProperties(window), "SDL.window.win32.hwnd", 0);
            SetWindowPos(handle, Bottom, 0, 0, 0, 0, KeepsSizePlaceAndFocus);
        }
    }

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height, uint flags);
}
