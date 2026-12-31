// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Platform.Sdl3;

namespace Shvlchck.Platform.Tests;

/// <summary>What happens to keys and buttons that are held while a new part of a program begins, such as the game after the intro.</summary>
[Collection(SdlTestControl.CollectionName)]
public sealed unsafe class HeldControlsTests : IDisposable
{
    private readonly PlatformSession session;
    private readonly PlatformWindow window;
    private readonly uint windowId;

    public HeldControlsTests()
    {
        SdlTestControl.UseDisplayDriver(SdlTestControl.FakeDisplay);
        SdlTestControl.UseOnlyPretendGamepads();
        session = new PlatformSession();
        window = new PlatformWindow("Test", 320, 200);
        windowId = SdlPlatform.GetWindowId(window.Handle);
    }

    public void Dispose()
    {
        window.Dispose();
        session.Dispose();
    }

    [Fact]
    public void AHeldKeyDoesNothingUntilItIsPressedAgain()
    {
        SdlTestControl.SendKey(SdlScancode.Space, windowId, isDown: true);
        window.ProcessEvents();
        window.Input.IgnoreWhatIsHeld();
        Assert.Equal(0f, Read(InputControl.KeySpace));

        // The system repeats a key that is held.
        SdlTestControl.SendTyping(SdlScancode.Space, ' ', SdlKeyModifiers.None, windowId, isRepeat: true);
        Assert.Equal(0f, Read(InputControl.KeySpace));

        SdlTestControl.SendKey(SdlScancode.Space, windowId, isDown: false);
        Assert.Equal(0f, Read(InputControl.KeySpace));

        SdlTestControl.SendKey(SdlScancode.Space, windowId, isDown: true);
        Assert.Equal(1f, Read(InputControl.KeySpace));
    }

    [Fact]
    public void AKeyThatIsNotHeldWorksAtOnce()
    {
        SdlTestControl.SendKey(SdlScancode.Space, windowId, isDown: true);
        window.ProcessEvents();
        window.Input.IgnoreWhatIsHeld();

        SdlTestControl.SendKey(SdlScancode.Down, windowId, isDown: true);
        Assert.Equal(1f, Read(InputControl.KeyDown));
    }

    [Fact]
    public void AHeldKeyTypesNothingEither()
    {
        SdlTestControl.SendKey(SdlScancode.Return, windowId, isDown: true);
        window.ProcessEvents();
        window.Input.IgnoreWhatIsHeld();
        window.Typing = TypingMode.Text;

        SdlTestControl.SendTyping(SdlScancode.Return, '\r', SdlKeyModifiers.None, windowId, isRepeat: true);
        SdlTestControl.TypeText("x", windowId, window.ProcessEvents);
        Assert.Empty(window.Input.Keystrokes);

        SdlTestControl.SendKey(SdlScancode.Return, windowId, isDown: false);
        SdlTestControl.SendTyping(SdlScancode.Return, '\r', SdlKeyModifiers.None, windowId);
        SdlTestControl.TypeText("x", windowId, window.ProcessEvents);
        Assert.Equal(2, window.Input.Keystrokes.Count);
    }

    [Fact]
    public void ATapAndAHeldMouseButtonAreForgotten()
    {
        SdlTestControl.SendKey(SdlScancode.Space, windowId, isDown: true);
        SdlTestControl.SendKey(SdlScancode.Space, windowId, isDown: false);
        SdlTestControl.SendMouseButton(SdlMouseButton.Left, windowId, isDown: true);
        window.ProcessEvents();
        window.Input.IgnoreWhatIsHeld();

        Assert.Equal(0f, Read(InputControl.KeySpace));
        Assert.Equal(0f, Read(InputControl.MouseLeft));

        SdlTestControl.SendMouseButton(SdlMouseButton.Left, windowId, isDown: false);
        SdlTestControl.SendMouseButton(SdlMouseButton.Left, windowId, isDown: true);
        Assert.Equal(1f, Read(InputControl.MouseLeft));
    }

    [Fact]
    public void ButtonsAndTriggersOfAGamepadWaitTooUntilTheyAreLetGo()
    {
        using PretendGamepad gamepad = new();

        // SDL takes the first place of a stick as the one where it rests, so it must see that before anything moves.
        window.ProcessEvents();
        gamepad.SetButton(SdlGamepadButton.South, isDown: true);
        gamepad.SetAxis(SdlGamepadAxis.RightTrigger, short.MaxValue);
        gamepad.SetAxis(SdlGamepadAxis.LeftX, short.MaxValue);
        window.ProcessEvents();
        window.Input.IgnoreWhatIsHeld();

        gamepad.SetAxis(SdlGamepadAxis.RightTrigger, short.MaxValue - 1000);
        gamepad.SetAxis(SdlGamepadAxis.LeftX, short.MaxValue - 1000);
        Assert.Equal(0f, Read(InputControl.GamepadSouth));
        Assert.Equal(0f, Read(InputControl.GamepadRightTrigger));
        Assert.Equal(0f, Read(InputControl.GamepadLeftStickRight));
        Assert.Equal(0f, Read(InputControl.GamepadLeftStickSteerRight));

        gamepad.SetButton(SdlGamepadButton.South, isDown: false);
        gamepad.SetAxis(SdlGamepadAxis.RightTrigger, short.MinValue);
        gamepad.SetAxis(SdlGamepadAxis.LeftX, 0);
        Read(InputControl.GamepadSouth);
        gamepad.SetButton(SdlGamepadButton.South, isDown: true);
        gamepad.SetAxis(SdlGamepadAxis.RightTrigger, short.MaxValue);
        gamepad.SetAxis(SdlGamepadAxis.LeftX, short.MaxValue);
        window.ProcessEvents();
        Assert.Equal(1f, window.Input.GetStrength(InputControl.GamepadSouth));
        Assert.Equal(1f, window.Input.GetStrength(InputControl.GamepadRightTrigger));
        Assert.Equal(1f, window.Input.GetStrength(InputControl.GamepadLeftStickRight));
    }

    [Fact]
    public void AStickThatWasNotHeldWorksAtOnce()
    {
        using PretendGamepad gamepad = new();
        window.ProcessEvents();
        window.Input.IgnoreWhatIsHeld();

        gamepad.SetAxis(SdlGamepadAxis.LeftX, short.MaxValue);
        Assert.Equal(1f, Read(InputControl.GamepadLeftStickRight));
    }

    [Fact]
    public void EveryKeyAndButtonCountsAsAPress()
    {
        using PretendGamepad gamepad = new();
        Assert.False(ReadPress());

        SdlTestControl.SendKey(SdlScancode.Space, windowId, isDown: true);
        Assert.True(ReadPress());
        Assert.False(ReadPress());
        SdlTestControl.SendKey(SdlScancode.Space, windowId, isDown: false);
        Assert.False(ReadPress());

        // The engine has no name for this key, which is Print Screen.
        SdlTestControl.SendKey((SdlScancode)70, windowId, isDown: true);
        Assert.True(ReadPress());
        SdlTestControl.SendMouseButton(SdlMouseButton.Middle, windowId, isDown: true);
        Assert.True(ReadPress());
        gamepad.SetButton(SdlGamepadButton.South, isDown: true);
        Assert.True(ReadPress());
        gamepad.SetAxis(SdlGamepadAxis.LeftTrigger, short.MaxValue);
        Assert.True(ReadPress());
        gamepad.SetAxis(SdlGamepadAxis.LeftTrigger, short.MaxValue - 5);
        Assert.False(ReadPress());
    }

    [Fact]
    public void OtherThingsAreNoPress()
    {
        using PretendGamepad gamepad = new();
        SdlTestControl.SendTyping(SdlScancode.Space, ' ', SdlKeyModifiers.None, windowId, isRepeat: true);
        SdlTestControl.SendKey(SdlScancode.VolumeUp, windowId, isDown: true);
        SdlTestControl.SendKey(SdlScancode.Space, windowId + 1, isDown: true);
        SdlTestControl.SendMouseMove(3f, 4f, windowId);
        SdlTestControl.TurnWheel(0f, 1f, windowId);
        gamepad.SetAxis(SdlGamepadAxis.LeftX, short.MaxValue);
        Assert.False(ReadPress());
    }

    private float Read(InputControl control)
    {
        window.ProcessEvents();
        float strength = window.Input.GetStrength(control);
        window.Input.EndStep();
        return strength;
    }

    private bool ReadPress()
    {
        window.ProcessEvents();
        bool wasSomethingPressed = window.Input.WasSomethingPressed;
        window.Input.EndStep();
        return wasSomethingPressed;
    }
}
