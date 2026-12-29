// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Core.Input;
using Shvlchck.Platform;

namespace Shvlchck.Engine;

/// <summary>Finds out which key or button the player presses while a game waits for any of them.</summary>
/// <remarks>
/// What is down while it listens does no action until it is let go. Otherwise, the key that was just chosen for jumping would make the
/// player jump, and the one that opened the page would choose itself.
/// </remarks>
/// <param name="devices">The keyboard, the mouse and all gamepads.</param>
internal sealed class ControlListener(InputDevices devices)
{
    /// <summary>The same as for an action: a stick or trigger counts from halfway.</summary>
    private const float PressedStrength = 0.5f;

    /// <summary>Every control once. The steering directions are the same sticks as the plain ones.</summary>
    private static readonly InputControl[] Controls =
        [.. Enum.GetValues<InputControl>().Where(control => !ControlNames.IsSteering(control))];

    private readonly bool[] isIgnored = new bool[Enum.GetValues<InputControl>().Length];
    private bool ignoresSomething;
    private bool wasListening;

    /// <summary>Looks at all controls in one step. Nearly always there is nothing to do.</summary>
    /// <param name="isListening">Whether the game waits for a key or button in this step.</param>
    /// <returns>What went down in this step, or null.</returns>
    public InputControl? Step(bool isListening)
    {
        InputControl? pressed = isListening || ignoresSomething ? LookAtAll(isListening) : null;
        wasListening = isListening;
        return pressed;
    }

    /// <summary>Says whether a control does no action now, because it is still held.</summary>
    public bool Ignores(InputControl control)
    {
        return ignoresSomething && isIgnored[(int)ControlNames.ToPlain(control)];
    }

    private InputControl? LookAtAll(bool isListening)
    {
        InputControl? pressed = null;
        float strongest = 0f;
        ignoresSomething = false;

        foreach (InputControl control in Controls)
        {
            float strength = devices.GetStrength(control);
            bool isDown = strength >= PressedStrength;
            bool wasHeld = isIgnored[(int)control];

            // A stick that is pushed into a corner has two directions, and the stronger one counts.
            if (isListening && wasListening && isDown && !wasHeld && strength > strongest)
            {
                pressed = control;
                strongest = strength;
            }

            isIgnored[(int)control] = isDown && (isListening || wasHeld);
            ignoresSomething |= isIgnored[(int)control];
        }

        return pressed;
    }
}
