// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Platform.Sdl3;

namespace Shvlchck.Platform;

/// <summary>The keyboard, the mouse and all gamepads, as one window sees them.</summary>
/// <remarks>Several gamepads work together as if they were one. Gamepads can come and go at any time.</remarks>
internal sealed class InputDevices : IDisposable
{
    private readonly uint windowId;
    private readonly ControlStrengths keyboardAndMouse = new();
    private readonly TypingKeyboard typing = new();
    private readonly Dictionary<uint, Gamepad> gamepads = [];
    private bool isDisposed;

    /// <summary>The gamepad on which something was pressed last, or null when it was the keyboard or the mouse.</summary>
    private Gamepad? gamepadInUse;

    public InputDevices(uint windowId)
    {
        this.windowId = windowId;
        LeaveOutDirectInput();

        // SDL then sends an event for each gamepad that is already connected.
        if (!SdlPlatform.InitSubSystem(SdlInitFlags.Gamepad))
        {
            throw SdlError.Create("Could not start the part of SDL3 that reads gamepads.");
        }
    }

    /// <summary>Where the mouse last was, in units of the window, or null when it has not been over the window.</summary>
    public Vector2? MousePosition { get; private set; }

    /// <summary>Gets whether something was last pressed on a gamepad. Moving the mouse is not enough to change it back.</summary>
    public bool IsGamepadInUse => gamepadInUse is not null;

    /// <summary>Gets whether the window lost the focus since the last <see cref="EndStep"/>.</summary>
    public bool HasLostFocus { get; private set; }

    /// <summary>
    /// Gets the paths of the files that were dragged onto the window since the last <see cref="EndStep"/>. Each list stays as it is.
    /// </summary>
    public IReadOnlyList<string> DroppedFiles { get; private set; } = [];

    /// <summary>Gets what was typed since the last <see cref="EndStep"/>. Each list stays as it is.</summary>
    public IReadOnlyList<Keystroke> Keystrokes => typing.Keystrokes;

    /// <summary>Gets how far the wheel was turned since the last <see cref="EndStep"/>, in notches. X points right and Y points up.</summary>
    public Vector2 WheelTurn { get; private set; }

    /// <summary>Gets or sets what the keyboard is for. The window has to turn typed text on as well.</summary>
    public TypingMode Typing
    {
        get => typing.Mode;

        set
        {
            if (value == TypingMode.Text && typing.Mode != TypingMode.Text)
            {
                keyboardAndMouse.ReleaseTypingKeys();
            }

            typing.Mode = value;
        }
    }

    /// <summary>Says how far a control is pressed, from 0 to 1. A tap counts until <see cref="EndStep"/>.</summary>
    public float GetStrength(InputControl control)
    {
        float strength = keyboardAndMouse.Get(control);

        foreach (Gamepad gamepad in gamepads.Values)
        {
            strength = Math.Max(strength, gamepad.GetStrength(control));
        }

        return strength;
    }

    /// <summary>Gives what is printed on a key or button of the player, or null when that is not known.</summary>
    /// <returns>A single character for a key, and a name for a button.</returns>
    public string? FindPrint(InputControl control)
    {
        if (ControlTable.FindScancode(control) is SdlScancode scancode)
        {
            return IsPrintedWithACharacter(control) ? FindCharacter(scancode) : null;
        }

        Gamepad? gamepad = gamepadInUse ?? gamepads.Values.FirstOrDefault();
        return gamepad?.FindPrint(control);
    }

    /// <summary>Runs the motors of all gamepads for a short while, because they work together as if they were one.</summary>
    /// <param name="slow">How strongly the slow motor runs, from 0 to 1.</param>
    /// <param name="quick">The same for the quick motor.</param>
    public void Vibrate(float slow, float quick)
    {
        foreach (Gamepad gamepad in gamepads.Values)
        {
            gamepad.Vibrate(slow, quick);
        }
    }

    /// <summary>Call this after a simulation step has seen the input.</summary>
    public void EndStep()
    {
        HasLostFocus = false;
        DroppedFiles = [];
        WheelTurn = Vector2.Zero;
        typing.EndStep();
        keyboardAndMouse.EndStep();

        foreach (Gamepad gamepad in gamepads.Values)
        {
            gamepad.EndStep();
        }
    }

    public void Handle(in SdlEvent sdlEvent)
    {
        switch (sdlEvent.Type)
        {
            case SdlEventType.GamepadAdded:
                AddGamepad(sdlEvent.GamepadId);
                break;
            case SdlEventType.GamepadRemoved:
                RemoveGamepad(sdlEvent.GamepadId);
                break;
            case SdlEventType.GamepadButtonDown or SdlEventType.GamepadButtonUp:
                SetGamepadButton(sdlEvent);
                break;
            case SdlEventType.GamepadAxisMotion:
                MoveGamepadAxis(sdlEvent);
                break;
            case SdlEventType.DropFile when sdlEvent.WindowId == windowId:
                AddDroppedFile(sdlEvent.DropData);
                break;
            default:
                HandleKeyboardAndMouse(sdlEvent);
                break;
        }
    }

    public void Dispose()
    {
        if (isDisposed)
        {
            return;
        }

        isDisposed = true;

        foreach (Gamepad gamepad in gamepads.Values)
        {
            gamepad.Dispose();
        }

        gamepads.Clear();
        SdlPlatform.QuitSubSystem(SdlInitFlags.Gamepad);
    }

    /// <summary>Keeps SDL from looking for gamepads in the one way that can hang.</summary>
    /// <remarks>
    /// Windows can take 40 seconds to answer DirectInput, even without a gamepad, and SDL waits for it on the thread of the window.
    /// SDL allows no other thread for this. Xbox, PlayStation, Nintendo and similar gamepads are found in other ways. A player whose
    /// old gamepad needs DirectInput can set the environment variable of the same name to 1, which SDL prefers to this value.
    /// </remarks>
    private static void LeaveOutDirectInput()
    {
        SdlPlatform.SetHint(SdlPlatform.DirectInputHint, "0");
    }

    /// <summary>All other keys, such as Space, are called the same on every keyboard.</summary>
    private static bool IsPrintedWithACharacter(InputControl key)
    {
        return key is <= InputControl.Key0 or (>= InputControl.KeyMinus and <= InputControl.KeySlash);
    }

    private static string? FindCharacter(SdlScancode scancode)
    {
        uint character = SdlPlatform.GetKeyFromScancode(scancode, SdlKeyModifiers.None, isForKeyEvent: true);
        return character is > ' ' and <= char.MaxValue && !char.IsControl((char)character) ? ((char)character).ToString() : null;
    }

    private void SetGamepadButton(in SdlEvent sdlEvent)
    {
        if (!gamepads.TryGetValue(sdlEvent.GamepadId, out Gamepad? gamepad))
        {
            return;
        }

        bool isDown = sdlEvent.Type == SdlEventType.GamepadButtonDown;
        gamepad.SetButton(sdlEvent.GamepadButton, isDown);
        gamepadInUse = isDown ? gamepad : gamepadInUse;
    }

    private void MoveGamepadAxis(in SdlEvent sdlEvent)
    {
        // A stick that rests is never quite still, so only a real push means that the player uses it.
        const int RealPush = short.MaxValue / 2;

        if (gamepads.TryGetValue(sdlEvent.GamepadId, out Gamepad? gamepad))
        {
            gamepad.SetAxis(sdlEvent.GamepadAxis, sdlEvent.GamepadAxisValue);
            gamepadInUse = Math.Abs((int)sdlEvent.GamepadAxisValue) > RealPush ? gamepad : gamepadInUse;
        }
    }

    private void HandleKeyboardAndMouse(in SdlEvent sdlEvent)
    {
        switch (sdlEvent.Type)
        {
            case SdlEventType.KeyDown when sdlEvent.WindowId == windowId:
                if (typing.HandleKeyDown(sdlEvent))
                {
                    Set(ControlTable.Find(sdlEvent.Scancode), isDown: true);
                }

                break;
            case SdlEventType.KeyUp when sdlEvent.WindowId == windowId:
                typing.HandleKeyUp(sdlEvent);
                Set(ControlTable.Find(sdlEvent.Scancode), isDown: false);
                break;
            case SdlEventType.TextInput when sdlEvent.WindowId == windowId:
                typing.HandleText(sdlEvent.Text);
                break;
            case SdlEventType.MouseWheel when sdlEvent.WindowId == windowId:
                WheelTurn += new Vector2(sdlEvent.WheelX, sdlEvent.WheelY);
                break;
            case SdlEventType.MouseButtonDown or SdlEventType.MouseButtonUp when sdlEvent.WindowId == windowId:
                Set(ControlTable.Find(sdlEvent.MouseButton), sdlEvent.Type == SdlEventType.MouseButtonDown);
                break;
            case SdlEventType.MouseMotion when sdlEvent.WindowId == windowId:
                MousePosition = new Vector2(sdlEvent.MouseX, sdlEvent.MouseY);
                break;
            case SdlEventType.WindowFocusLost when sdlEvent.WindowId == windowId:
                // Another window gets the news when these are let go, so they would seem to be held down forever.
                keyboardAndMouse.ReleaseAll();
                typing.ReleaseAll();
                HasLostFocus = true;
                break;
        }
    }

    /// <param name="path">The path as UTF-8 text. SDL frees it soon after the event, so this copies it at once.</param>
    private void AddDroppedFile(nint path)
    {
        if (Marshal.PtrToStringUTF8(path) is { Length: > 0 } text)
        {
            DroppedFiles = [.. DroppedFiles, text];
        }
    }

    private void Set(InputControl? control, bool isDown)
    {
        if (control is InputControl knownControl)
        {
            keyboardAndMouse.Set(knownControl, isDown ? 1f : 0f);
            gamepadInUse = isDown ? null : gamepadInUse;
        }
    }

    private void AddGamepad(uint id)
    {
        if (!gamepads.ContainsKey(id))
        {
            gamepads.Add(id, new Gamepad(id));
        }
    }

    private void RemoveGamepad(uint id)
    {
        if (gamepads.Remove(id, out Gamepad? gamepad))
        {
            gamepad.Dispose();
            gamepadInUse = gamepadInUse == gamepad ? null : gamepadInUse;
        }
    }
}
