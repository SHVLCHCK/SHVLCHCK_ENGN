// 270101_code
// 270101_documentation
using Shvlchck.Platform.Sdl3;

namespace Shvlchck.Platform;

/// <summary>A gamepad that exists only inside SDL, for tests. Disposing it unplugs it.</summary>
/// <remarks>What it does arrives as the events of a real one, when SDL looks for events the next time.</remarks>
internal sealed unsafe class PretendGamepad : IDisposable
{
    private const ushort GamepadType = 1;

    private readonly uint id;
    private readonly nint joystick;
    private bool isDisposed;

    /// <summary>Plugs it in. The part of SDL for gamepads has to run already, which every <see cref="InputDevices"/> starts.</summary>
    public PretendGamepad()
    {
        SdlVirtualJoystick description = new()
        {
            Version = (uint)sizeof(SdlVirtualJoystick),
            Type = GamepadType,
            AxisCount = (ushort)(SdlGamepadAxis.RightTrigger + 1),
            ButtonCount = (ushort)(SdlGamepadButton.DpadRight + 1),
        };
        id = SdlPretend.AttachVirtualJoystick(in description);
        ThrowIfNot(id != 0);
        joystick = SdlPretend.OpenJoystick(id);
        ThrowIfNot(joystick != 0);

        // The triggers of a pretend gamepad would otherwise start half pressed.
        SetAxis(SdlGamepadAxis.LeftTrigger, short.MinValue);
        SetAxis(SdlGamepadAxis.RightTrigger, short.MinValue);
    }

    public void SetButton(SdlGamepadButton button, bool isDown)
    {
        ThrowIfNot(SdlPretend.SetVirtualButton(joystick, (int)button, isDown));
    }

    /// <param name="axis">The stick or trigger.</param>
    /// <param name="value">Where it is, from -32768 to 32767. A trigger rests at the lowest number, and a stick at 0.</param>
    public void SetAxis(SdlGamepadAxis axis, short value)
    {
        ThrowIfNot(SdlPretend.SetVirtualAxis(joystick, (int)axis, value));
    }

    public void Dispose()
    {
        if (isDisposed)
        {
            return;
        }

        isDisposed = true;
        SdlPretend.CloseJoystick(joystick);
        ThrowIfNot(SdlPretend.DetachVirtualJoystick(id));
    }

    private static void ThrowIfNot(bool isDone)
    {
        if (!isDone)
        {
            throw SdlError.Create("The pretend gamepad does not work.");
        }
    }
}
