// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Core.Input;
using Shvlchck.Walk.Playing;

namespace Shvlchck.Walk.Walks;

/// <summary>Finds the key or button that a person with a device presses for an action of the game.</summary>
internal static class Buttons
{
    /// <summary>Finds it among the keys and buttons of a game.</summary>
    /// <param name="controls">The keys and buttons.</param>
    /// <param name="action">The action, such as <c>jump</c>.</param>
    /// <param name="manner">The device. For an action that it does not have, the keyboard takes its place.</param>
    /// <exception cref="LostException">Thrown when nothing does the action.</exception>
    public static InputControl Find(ChosenControls controls, string action, Manner manner)
    {
        IReadOnlyList<InputControl> all = controls.GetControls(action);

        if (all.Count == 0)
        {
            throw new LostException($"No key or button does '{action}'.");
        }

        InputControl[] fitting = [.. all.Where(control => ControlNames.FindDevice(control) == GetDevice(manner))];
        InputControl[] keys = [.. all.Where(control => ControlNames.FindDevice(control) == ControlDevice.Keyboard)];

        // For walking, the last control is the stick of the gamepad, or one of W, A, S and D. The menus are used with the first one.
        return fitting.Length > 0 ? (IsWalking(action) ? fitting[^1] : fitting[0])
            : keys.Length > 0 ? keys[0]
            : all[0];
    }

    /// <summary>Whether an action steers something for as long as it is held.</summary>
    public static bool IsWalking(string action)
    {
        return action.StartsWith("move-", StringComparison.Ordinal);
    }

    private static ControlDevice GetDevice(Manner manner)
    {
        return manner switch
        {
            Manner.Mouse => ControlDevice.Mouse,
            Manner.Gamepad => ControlDevice.Gamepad,
            _ => ControlDevice.Keyboard,
        };
    }
}
