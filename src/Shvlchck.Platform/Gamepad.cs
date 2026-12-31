// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Platform.Sdl3;

namespace Shvlchck.Platform;

/// <summary>One connected gamepad.</summary>
internal sealed unsafe class Gamepad : IDisposable
{
    private readonly ControlStrengths strengths = new();
    private readonly SteeringStick leftStick = new();
    private readonly SteeringStick rightStick = new();

    /// <summary>The sticks and triggers that do nothing until they are let go. The numbers are those of <see cref="SdlGamepadAxis"/>.</summary>
    private readonly bool[] ignoredAxes = new bool[(int)SdlGamepadAxis.RightTrigger + 1];

    /// <summary>Where each stick and trigger was last, by the same numbers.</summary>
    private readonly short[] axisValues = new short[(int)SdlGamepadAxis.RightTrigger + 1];

    private SdlGamepad* handle;

    /// <summary>Starts to listen to a gamepad.</summary>
    /// <param name="id">The number that SDL gave it when it was connected.</param>
    public Gamepad(uint id)
    {
        handle = SdlPlatform.OpenGamepad(id);
    }

    /// <summary>Says how far a control is pressed, from 0 to 1. A tap counts until <see cref="EndStep"/>.</summary>
    public float GetStrength(InputControl control)
    {
        return control switch
        {
            InputControl.GamepadLeftStickSteerLeft => Math.Max(-leftStick.GetSteering().X, 0f),
            InputControl.GamepadLeftStickSteerRight => Math.Max(leftStick.GetSteering().X, 0f),
            InputControl.GamepadLeftStickSteerUp => Math.Max(-leftStick.GetSteering().Y, 0f),
            InputControl.GamepadLeftStickSteerDown => Math.Max(leftStick.GetSteering().Y, 0f),
            InputControl.GamepadRightStickSteerLeft => Math.Max(-rightStick.GetSteering().X, 0f),
            InputControl.GamepadRightStickSteerRight => Math.Max(rightStick.GetSteering().X, 0f),
            InputControl.GamepadRightStickSteerUp => Math.Max(-rightStick.GetSteering().Y, 0f),
            InputControl.GamepadRightStickSteerDown => Math.Max(rightStick.GetSteering().Y, 0f),
            _ => strengths.Get(control),
        };
    }

    /// <summary>Gives what is printed on one of the four large buttons, or null for everything else.</summary>
    public string? FindPrint(InputControl control)
    {
        // SDL and the engine list these four in the same order.
        int button = control - InputControl.GamepadSouth;

        if (button is < 0 or > 3 || handle == null)
        {
            return null;
        }

        return SdlPlatform.GetGamepadButtonLabel(handle, button) switch
        {
            SdlGamepadButtonLabel.A => "A button",
            SdlGamepadButtonLabel.B => "B button",
            SdlGamepadButtonLabel.X => "X button",
            SdlGamepadButtonLabel.Y => "Y button",
            SdlGamepadButtonLabel.Cross => "Cross button",
            SdlGamepadButtonLabel.Circle => "Circle button",
            SdlGamepadButtonLabel.Square => "Square button",
            SdlGamepadButtonLabel.Triangle => "Triangle button",
            _ => null,
        };
    }

    /// <summary>Forgets the taps that the step has seen.</summary>
    public void EndStep()
    {
        strengths.EndStep();
        leftStick.EndStep();
        rightStick.EndStep();
    }

    /// <summary>
    /// Lets nothing that is held now do anything until it is let go. A button that is let go and pressed again counts as always, and a stick
    /// or trigger once it was back in its place.
    /// </summary>
    public void IgnoreWhatIsHeld()
    {
        strengths.Forget();
        leftStick.MoveSideways(0f);
        leftStick.MoveUpOrDown(0f);
        rightStick.MoveSideways(0f);
        rightStick.MoveUpOrDown(0f);

        for (int axis = 0; axis < ignoredAxes.Length; axis++)
        {
            ignoredAxes[axis] = IsHeld(axisValues[axis]);
        }

        EndStep();
    }

    /// <summary>Runs the motors for a short while. A gamepad without motors does nothing.</summary>
    /// <param name="slow">How strongly the slow motor runs, from 0 to 1.</param>
    /// <param name="quick">The same for the quick motor.</param>
    public void Vibrate(float slow, float quick)
    {
        // Long enough to last until the next step, and short enough to end soon when the program hangs.
        const uint Milliseconds = 200;

        if (handle != null)
        {
            SdlPlatform.RumbleGamepad(handle, ToMotor(slow), ToMotor(quick), Milliseconds);
        }
    }

    public void SetButton(SdlGamepadButton button, bool isDown)
    {
        if (ControlTable.Find(button) is InputControl control)
        {
            strengths.Set(control, isDown ? 1f : 0f);
        }
    }

    public void SetAxis(SdlGamepadAxis axis, short value)
    {
        if (IsIgnored(axis, value))
        {
            return;
        }

        switch (axis)
        {
            case SdlGamepadAxis.LeftX:
                SetStick(InputControl.GamepadLeftStickLeft, InputControl.GamepadLeftStickRight, value);
                leftStick.MoveSideways(ToPart(value));
                break;
            case SdlGamepadAxis.LeftY:
                SetStick(InputControl.GamepadLeftStickUp, InputControl.GamepadLeftStickDown, value);
                leftStick.MoveUpOrDown(ToPart(value));
                break;
            case SdlGamepadAxis.RightX:
                SetStick(InputControl.GamepadRightStickLeft, InputControl.GamepadRightStickRight, value);
                rightStick.MoveSideways(ToPart(value));
                break;
            case SdlGamepadAxis.RightY:
                SetStick(InputControl.GamepadRightStickUp, InputControl.GamepadRightStickDown, value);
                rightStick.MoveUpOrDown(ToPart(value));
                break;
            case SdlGamepadAxis.LeftTrigger:
                strengths.Set(InputControl.GamepadLeftTrigger, ToStrength(value));
                break;
            case SdlGamepadAxis.RightTrigger:
                strengths.Set(InputControl.GamepadRightTrigger, ToStrength(value));
                break;
        }
    }

    public void Dispose()
    {
        if (handle == null)
        {
            return;
        }

        SdlPlatform.CloseGamepad(handle);
        handle = null;
    }

    /// <summary>Looks whether a stick or trigger is still held since <see cref="IgnoreWhatIsHeld"/>. The first time that it is not, this ends.</summary>
    private bool IsIgnored(SdlGamepadAxis axis, short value)
    {
        int index = (int)axis;

        if (index >= ignoredAxes.Length)
        {
            return false;
        }

        axisValues[index] = value;
        ignoredAxes[index] &= IsHeld(value);
        return ignoredAxes[index];
    }

    private static bool IsHeld(short value)
    {
        return ToStrength(Math.Abs((int)value)) > 0f;
    }

    private void SetStick(InputControl negative, InputControl positive, short value)
    {
        strengths.Set(negative, ToStrength(-value));
        strengths.Set(positive, ToStrength(value));
    }

    private static ushort ToMotor(float strength)
    {
        return (ushort)MathF.Round(Math.Clamp(strength, 0f, 1f) * ushort.MaxValue);
    }

    private static float ToPart(int value)
    {
        return (float)value / short.MaxValue;
    }

    private static float ToStrength(int value)
    {
        return StickRange.ToStrength(ToPart(value));
    }
}
