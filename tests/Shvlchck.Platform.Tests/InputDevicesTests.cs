// 261229_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Platform.Sdl3;

namespace Shvlchck.Platform.Tests;

/// <summary>Sends pretend input through the real SDL3 library.</summary>
[Collection(SdlTestControl.CollectionName)]
public sealed unsafe class InputDevicesTests : IDisposable
{
    private readonly PlatformSession session;
    private readonly PlatformWindow window;
    private readonly uint windowId;

    public InputDevicesTests()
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
    public void AKeyIsDownUntilItIsLetGo()
    {
        Assert.Equal(0f, Read(InputControl.KeySpace));

        SdlTestControl.SendKey(SdlScancode.Space, windowId, isDown: true);
        Assert.Equal(1f, Read(InputControl.KeySpace));
        Assert.Equal(1f, Read(InputControl.KeySpace));

        SdlTestControl.SendKey(SdlScancode.Space, windowId, isDown: false);
        Assert.Equal(0f, Read(InputControl.KeySpace));
    }

    [Fact]
    public void ATapBetweenTwoStepsCountsForOneStep()
    {
        SdlTestControl.SendKey(SdlScancode.Space, windowId, isDown: true);
        SdlTestControl.SendKey(SdlScancode.Space, windowId, isDown: false);

        Assert.Equal(1f, Read(InputControl.KeySpace));
        Assert.Equal(0f, Read(InputControl.KeySpace));
    }

    [Fact]
    public void KeysForAnotherWindowAreIgnored()
    {
        SdlTestControl.SendKey(SdlScancode.Space, windowId + 1, isDown: true);

        Assert.Equal(0f, Read(InputControl.KeySpace));
    }

    [Fact]
    public void LosingTheFocusLetsGoOfEverything()
    {
        SdlTestControl.SendKey(SdlScancode.Space, windowId, isDown: true);
        SdlTestControl.SendMouseButton(SdlMouseButton.Left, windowId, isDown: true);
        Read(InputControl.KeySpace);

        SdlTestControl.SendWindowEvent(SdlEventType.WindowFocusLost, windowId);

        Assert.Equal(0f, Read(InputControl.KeySpace));
        Assert.Equal(0f, Read(InputControl.MouseLeft));
    }

    [Fact]
    public void LosingTheFocusIsRememberedUntilTheStepEnds()
    {
        SdlTestControl.SendWindowEvent(SdlEventType.WindowFocusLost, windowId + 1);
        window.ProcessEvents();
        Assert.False(window.Input.HasLostFocus);

        SdlTestControl.SendWindowEvent(SdlEventType.WindowFocusLost, windowId);
        window.ProcessEvents();
        window.ProcessEvents();
        Assert.True(window.Input.HasLostFocus);

        window.Input.EndStep();
        Assert.False(window.Input.HasLostFocus);
    }

    [Fact]
    public void MouseButtonsAreRead()
    {
        SdlTestControl.SendMouseButton(SdlMouseButton.Right, windowId, isDown: true);

        window.ProcessEvents();

        Assert.Equal(1f, window.Input.GetStrength(InputControl.MouseRight));
        Assert.Equal(0f, window.Input.GetStrength(InputControl.MouseLeft));
    }

    [Fact]
    public void AGamepadCanBePluggedInUsedAndUnplugged()
    {
        using (PretendGamepad gamepad = new())
        {
            Read(InputControl.GamepadSouth);
            gamepad.SetButton(SdlGamepadButton.South, isDown: true);
            gamepad.SetAxis(SdlGamepadAxis.LeftX, short.MinValue);

            Assert.Equal(1f, Read(InputControl.GamepadSouth));
            Assert.Equal(1f, Read(InputControl.GamepadLeftStickLeft));
            Assert.Equal(0f, Read(InputControl.GamepadLeftStickRight));
        }

        Assert.Equal(0f, Read(InputControl.GamepadSouth));
        Assert.Equal(0f, Read(InputControl.GamepadLeftStickLeft));
    }

    [Fact]
    public void TheDeviceInUseIsTheOneThatWasPressedLast()
    {
        using (PretendGamepad gamepad = new())
        {
            Read(InputControl.GamepadSouth);
            Assert.False(window.Input.IsGamepadInUse);

            // A stick that is not quite still is not used.
            gamepad.SetAxis(SdlGamepadAxis.LeftX, 6000);
            Read(InputControl.GamepadSouth);
            Assert.False(window.Input.IsGamepadInUse);

            gamepad.SetButton(SdlGamepadButton.South, isDown: true);
            Read(InputControl.GamepadSouth);
            Assert.True(window.Input.IsGamepadInUse);

            SdlTestControl.SendKey(SdlScancode.Space, windowId, isDown: true);
            Read(InputControl.KeySpace);
            Assert.False(window.Input.IsGamepadInUse);

            gamepad.SetAxis(SdlGamepadAxis.LeftX, short.MinValue);
            Read(InputControl.GamepadSouth);
            Assert.True(window.Input.IsGamepadInUse);
        }

        Read(InputControl.GamepadSouth);
        Assert.False(window.Input.IsGamepadInUse);
    }

    [Fact]
    public void OnlyKeysWithACharacterHaveAPrint()
    {
        Assert.Equal("7", window.Input.FindPrint(InputControl.Key7));
        Assert.NotNull(window.Input.FindPrint(InputControl.KeyQ));
        Assert.Null(window.Input.FindPrint(InputControl.KeySpace));
        Assert.Null(window.Input.FindPrint(InputControl.MouseLeft));
        Assert.Null(window.Input.FindPrint(InputControl.GamepadSouth));
    }

    [Fact]
    public void AStickHasAStrengthAndIgnoresSmallMovements()
    {
        using PretendGamepad gamepad = new();
        Read(InputControl.GamepadLeftStickUp);

        gamepad.SetAxis(SdlGamepadAxis.LeftY, -19660);
        Assert.Equal(0.5f, Read(InputControl.GamepadLeftStickUp), tolerance: 0.001f);

        gamepad.SetAxis(SdlGamepadAxis.LeftY, 6000);
        Assert.Equal(0f, Read(InputControl.GamepadLeftStickUp));
        Assert.Equal(0f, Read(InputControl.GamepadLeftStickDown));
    }

    /// <summary>A trigger can be a pedal, because it says how far it is pressed.</summary>
    [Fact]
    public void ATriggerHasAStrengthAndIgnoresSmallMovements()
    {
        using PretendGamepad gamepad = new();
        Read(InputControl.GamepadRightTrigger);

        gamepad.SetAxis(SdlGamepadAxis.RightTrigger, GetTriggerPlace(0.6f));
        Assert.Equal(0.5f, Read(InputControl.GamepadRightTrigger), tolerance: 0.001f);
        Assert.Equal(0f, Read(InputControl.GamepadLeftTrigger));

        gamepad.SetAxis(SdlGamepadAxis.RightTrigger, GetTriggerPlace(0.15f));
        Assert.Equal(0f, Read(InputControl.GamepadRightTrigger));

        gamepad.SetAxis(SdlGamepadAxis.RightTrigger, short.MaxValue);
        Assert.Equal(1f, Read(InputControl.GamepadRightTrigger));

        // The trigger of a pretend gamepad goes from the lowest number to the highest one.
        static short GetTriggerPlace(float share)
        {
            return (short)(short.MinValue + (share * ushort.MaxValue));
        }
    }

    /// <summary>The places are parts of the whole way, where Y points down.</summary>
    [Theory]
    [InlineData(0.15f, 0.1f, 0f, 0f)]
    [InlineData(0.6f, 0f, 0.5f, 0f)]
    [InlineData(0f, -0.6f, 0f, -0.5f)]
    [InlineData(0.18f, 0.18f, 0.0482f, 0.0482f)]
    [InlineData(0.6f, 0.15f, 0.5065f, 0.1266f)]
    [InlineData(-0.70711f, 0.70711f, -0.7071f, 0.7071f)]
    [InlineData(1f, -1f, 0.7071f, -0.7071f)]
    public void SteeringWithAStickKeepsItsDirection(float x, float y, float expectedX, float expectedY)
    {
        using PretendGamepad gamepad = new();
        Read(InputControl.GamepadLeftStickSteerUp);

        MoveStick(gamepad, SdlGamepadAxis.LeftX, x, SdlGamepadAxis.LeftY, y);
        AssertClose(new Vector2(expectedX, expectedY), ReadLeftSteering());

        MoveStick(gamepad, SdlGamepadAxis.LeftY, 0f, SdlGamepadAxis.LeftX, 0f);
        Assert.Equal(Vector2.Zero, ReadLeftSteering());
    }

    [Fact]
    public void TheOrderOfTheTwoAxesMakesNoDifferenceForSteering()
    {
        using PretendGamepad gamepad = new();
        Read(InputControl.GamepadLeftStickSteerUp);

        MoveStick(gamepad, SdlGamepadAxis.LeftX, -0.5f, SdlGamepadAxis.LeftY, 0.3f);
        Vector2 sideFirst = ReadLeftSteering();
        MoveStick(gamepad, SdlGamepadAxis.LeftX, 0f, SdlGamepadAxis.LeftY, 0f);
        Assert.Equal(Vector2.Zero, ReadLeftSteering());
        MoveStick(gamepad, SdlGamepadAxis.LeftY, 0.3f, SdlGamepadAxis.LeftX, -0.5f);

        Assert.Equal(sideFirst, ReadLeftSteering());
    }

    [Fact]
    public void AStickThatIsPushedToTheEndSteersWithFullStrength()
    {
        using PretendGamepad gamepad = new();
        Read(InputControl.GamepadLeftStickSteerUp);

        gamepad.SetAxis(SdlGamepadAxis.LeftX, short.MinValue);
        Assert.Equal(new Vector2(-1f, 0f), ReadLeftSteering());

        gamepad.SetAxis(SdlGamepadAxis.LeftX, short.MaxValue);
        Assert.Equal(new Vector2(1f, 0f), ReadLeftSteering());
    }

    [Fact]
    public void ThePlainDirectionsStillIgnoreASmallMovementToTheSide()
    {
        using PretendGamepad gamepad = new();
        Read(InputControl.GamepadLeftStickUp);

        MoveStick(gamepad, SdlGamepadAxis.LeftX, 0.6f, SdlGamepadAxis.LeftY, 0.15f);
        window.ProcessEvents();

        Assert.Equal(0.5f, window.Input.GetStrength(InputControl.GamepadLeftStickRight), tolerance: 0.001f);
        Assert.Equal(0f, window.Input.GetStrength(InputControl.GamepadLeftStickDown));
    }

    [Fact]
    public void TheRightStickSteersForItself()
    {
        using PretendGamepad gamepad = new();
        Read(InputControl.GamepadRightStickSteerUp);

        MoveStick(gamepad, SdlGamepadAxis.RightX, 0.6f, SdlGamepadAxis.RightY, -0.15f);
        window.ProcessEvents();

        Assert.Equal(0.5065f, window.Input.GetStrength(InputControl.GamepadRightStickSteerRight), tolerance: 0.001f);
        Assert.Equal(0.1266f, window.Input.GetStrength(InputControl.GamepadRightStickSteerUp), tolerance: 0.001f);
        Assert.Equal(0f, window.Input.GetStrength(InputControl.GamepadRightStickSteerLeft));
        Assert.Equal(0f, window.Input.GetStrength(InputControl.GamepadRightStickSteerDown));
        Assert.Equal(Vector2.Zero, ReadLeftSteering());
    }

    [Fact]
    public void AShortPushOfAStickSteersForOneStep()
    {
        using PretendGamepad gamepad = new();
        Read(InputControl.GamepadLeftStickSteerUp);

        gamepad.SetAxis(SdlGamepadAxis.LeftX, short.MaxValue);
        window.ProcessEvents();
        gamepad.SetAxis(SdlGamepadAxis.LeftX, 0);

        Assert.Equal(new Vector2(1f, 0f), ReadLeftSteering());
        Assert.Equal(Vector2.Zero, ReadLeftSteering());
    }

    [Fact]
    public void LettingGoOfAStickInACornerDoesNotPushItSomewhereElse()
    {
        using PretendGamepad gamepad = new();
        Read(InputControl.GamepadLeftStickSteerUp);
        MoveStick(gamepad, SdlGamepadAxis.LeftX, 1f, SdlGamepadAxis.LeftY, 1f);
        ReadLeftSteering();

        MoveStick(gamepad, SdlGamepadAxis.LeftX, 0f, SdlGamepadAxis.LeftY, 0f);

        Assert.Equal(Vector2.Zero, ReadLeftSteering());
    }

    [Fact]
    public void AShortPushIntoACornerSteersThereForOneStep()
    {
        using PretendGamepad gamepad = new();
        Read(InputControl.GamepadLeftStickSteerUp);

        MoveStick(gamepad, SdlGamepadAxis.LeftX, 1f, SdlGamepadAxis.LeftY, 1f);
        window.ProcessEvents();
        MoveStick(gamepad, SdlGamepadAxis.LeftX, 0f, SdlGamepadAxis.LeftY, 0f);

        AssertClose(new Vector2(0.7071f, 0.7071f), ReadLeftSteering());
        Assert.Equal(Vector2.Zero, ReadLeftSteering());
    }

    /// <summary>
    /// Someone can play with a real gamepad while the tests run, which would change what they read. This can only fail on a PC
    /// that has one.
    /// </summary>
    [Fact]
    public void TheTestsDoNotSeeRealGamepads()
    {
        List<SdlEventType> events = [];

        while (SdlPlatform.PollEvent(out SdlEvent sdlEvent))
        {
            events.Add(sdlEvent.Type);
        }

        Assert.DoesNotContain(SdlEventType.GamepadAdded, events);
    }

    [Fact]
    public void DisposingTwiceIsSafe()
    {
        window.Input.Dispose();
        window.Input.Dispose();
    }

    private static void MoveStick(PretendGamepad gamepad, SdlGamepadAxis first, float firstPart, SdlGamepadAxis second, float secondPart)
    {
        gamepad.SetAxis(first, (short)(firstPart * short.MaxValue));
        gamepad.SetAxis(second, (short)(secondPart * short.MaxValue));
    }

    private static void AssertClose(Vector2 expected, Vector2 actual)
    {
        Assert.Equal(expected.X, actual.X, tolerance: 0.001f);
        Assert.Equal(expected.Y, actual.Y, tolerance: 0.001f);
    }

    /// <summary>Reads all four directions in one step. X points right and Y points down.</summary>
    private Vector2 ReadLeftSteering()
    {
        window.ProcessEvents();
        InputDevices input = window.Input;
        Vector2 steering = new(
            input.GetStrength(InputControl.GamepadLeftStickSteerRight) - input.GetStrength(InputControl.GamepadLeftStickSteerLeft),
            input.GetStrength(InputControl.GamepadLeftStickSteerDown) - input.GetStrength(InputControl.GamepadLeftStickSteerUp));
        input.EndStep();
        return steering;
    }

    /// <summary>Reads a control the way a simulation step does.</summary>
    private float Read(InputControl control)
    {
        window.ProcessEvents();
        float strength = window.Input.GetStrength(control);
        window.Input.EndStep();
        return strength;
    }
}
