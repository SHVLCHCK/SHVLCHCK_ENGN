// 261229_code
// 261229_documentation
using Shvlchck.Core.Input;

namespace Shvlchck.Core;

/// <summary>The keys and buttons that do each action now. A game gets it as <c>start.Controls</c>.</summary>
/// <remarks>
/// It begins with what <c>input.json</c> says. The library <c>Shvlchck.Menus</c> has a page on which players change it, and keeps their
/// choices. A game that does nothing with it is steered as <c>input.json</c> says.<br/>
/// Use <see cref="GetName"/> for help lines, such as "Space jumps". Never let the rules of a game depend on anything here, because a
/// recording has the actions and not the keys.
/// </remarks>
public sealed class ChosenControls
{
    private readonly string[] actionNames;
    private readonly InputControl[][] firstControls;
    private readonly InputControl[][] controls;

    /// <param name="file">The game's actions, or null when the player controls nothing.</param>
    internal ChosenControls(InputFile? file)
    {
        actionNames = file is null ? [] : [.. file.Actions.Keys];
        firstControls = file is null ? [] : [.. file.Actions.Values.Select(list => list.ToArray())];
        controls = [.. firstControls];
    }

    /// <summary>Gets the names of the game's actions, in the order of <c>input.json</c>.</summary>
    public IReadOnlyList<string> ActionNames => actionNames;

    /// <summary>Gets whether the player last pressed something on a gamepad, and not on the keyboard or the mouse.</summary>
    /// <remarks>It is false in a run without a window and while a recording plays. Use it only for what is drawn.</remarks>
    public bool IsGamepadInUse => FindGamepadUse?.Invoke() ?? false;

    /// <summary>Tells which device is in use, or is null when nobody is there.</summary>
    internal Func<bool>? FindGamepadUse { get; set; }

    /// <summary>
    /// Finds what is printed on a key or button of the player, such as "Z" where a US keyboard has a Y. It gives null when it does not
    /// know, and is null when nobody is there.
    /// </summary>
    internal Func<InputControl, string?>? FindPrint { get; set; }

    /// <summary>The controls of each action, in the order of <see cref="ActionNames"/>.</summary>
    internal IReadOnlyList<InputControl[]> ControlsByAction => controls;

    /// <summary>Whether the next step looks for any key or button.</summary>
    internal bool IsListening { get; private set; }

    /// <summary>Says to which device a key or button belongs.</summary>
    /// <param name="control">The key, button or direction of a stick.</param>
    /// <returns>The device.</returns>
    public static ControlDevice FindDevice(InputControl control)
    {
        return ControlNames.FindDevice(control);
    }

    /// <summary>Gives everything that does an action now.</summary>
    /// <param name="action">The name of the action in <c>input.json</c>.</param>
    /// <returns>The keys, buttons and directions of sticks.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when there is no action with this name.
    /// </exception>
    public IReadOnlyList<InputControl> GetControls(string action)
    {
        return controls[FindIndex(action)];
    }

    /// <summary>Gives what does an action before the player changes anything.</summary>
    /// <param name="action">The name of the action in <c>input.json</c>.</param>
    /// <returns>The keys, buttons and directions of sticks in <c>input.json</c>.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when there is no action with this name.
    /// </exception>
    public IReadOnlyList<InputControl> GetFirstControls(string action)
    {
        return firstControls[FindIndex(action)];
    }

    /// <summary>Says whether an action has other controls than in <c>input.json</c>.</summary>
    /// <param name="action">The name of the action in <c>input.json</c>.</param>
    /// <returns>True when something is different on at least one device.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when there is no action with this name.
    /// </exception>
    public bool IsChanged(string action)
    {
        int index = FindIndex(action);
        return !controls[index].SequenceEqual(firstControls[index]);
    }

    /// <summary>Changes what does an action on one device. The other devices stay as they are.</summary>
    /// <param name="action">The name of the action in <c>input.json</c>.</param>
    /// <param name="device">The device.</param>
    /// <param name="newControls">What does the action on this device from the next step on. There must be at least one.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when there are no controls, or when one belongs to another device.
    /// </exception>
    /// <exception cref="ShvlchckException">
    /// Thrown when there is no action with this name.
    /// </exception>
    public void Change(string action, ControlDevice device, IReadOnlyList<InputControl> newControls)
    {
        ArgumentNullException.ThrowIfNull(newControls);
        int index = FindIndex(action);

        if (newControls.Count == 0 || newControls.Any(control => FindDevice(control) != device))
        {
            throw new ArgumentException($"Give at least one control, and only those of the {device}.", nameof(newControls));
        }

        // A help line names the first one, so the new ones take the place of the old ones.
        List<InputControl> changed = [.. controls[index]];
        int place = changed.FindIndex(control => FindDevice(control) == device);
        changed.RemoveAll(control => FindDevice(control) == device);
        changed.InsertRange(place < 0 ? changed.Count : place, newControls.Distinct());
        controls[index] = [.. changed];
    }

    /// <summary>Gives an action the controls of <c>input.json</c> again.</summary>
    /// <param name="action">The name of the action in <c>input.json</c>.</param>
    /// <exception cref="ShvlchckException">
    /// Thrown when there is no action with this name.
    /// </exception>
    public void Reset(string action)
    {
        int index = FindIndex(action);
        controls[index] = firstControls[index];
    }

    /// <summary>Asks for any key or button in the next step, which <see cref="InputState.PressedControl"/> then has.</summary>
    /// <remarks>
    /// Call it in every step for as long as you wait for one. Meanwhile, nothing does an action, and what was pressed does none until it is
    /// let go. What is held already when you begin does not count. The page in <c>Shvlchck.Menus</c> does all this.
    /// </remarks>
    public void ListenInNextStep()
    {
        IsListening = true;
    }

    /// <summary>Gives the name of the key or button that does an action now, for a help line.</summary>
    /// <remarks>
    /// Ask again in every picture, because the player can change it, or take the gamepad into their hands. While a gamepad is in use, it is
    /// the name of a button. When the device in use has none for this action, it is that of another device.
    /// </remarks>
    /// <param name="action">The name of the action in <c>input.json</c>.</param>
    /// <param name="canDraw">See <see cref="Describe"/>.</param>
    /// <returns>The name, such as "Space" or "A button". It is "none" for an action without any control.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when there is no action with this name.
    /// </exception>
    public string GetName(string action, Func<string, bool>? canDraw = null)
    {
        InputControl[] all = controls[FindIndex(action)];

        if (all.Length == 0)
        {
            return "none";
        }

        bool isGamepadInUse = IsGamepadInUse;

        foreach (InputControl control in all)
        {
            if (FindDevice(control) == ControlDevice.Gamepad == isGamepadInUse)
            {
                return Describe(control, canDraw);
            }
        }

        return Describe(all[0], canDraw);
    }

    /// <summary>Gives the name of a key or button, as it is printed on the player's own keyboard or gamepad where that is known.</summary>
    /// <param name="control">The key, button or direction of a stick.</param>
    /// <param name="canDraw">
    /// Says whether the font has a text, such as <c>font.CanDraw</c>. Without it, letters outside A to Z are not used, and the key has the
    /// name that it has on a US keyboard.
    /// </param>
    /// <returns>The name, in English.</returns>
    public string Describe(InputControl control, Func<string, bool>? canDraw = null)
    {
        if (FindPrint?.Invoke(control) is not { Length: > 0 } print)
        {
            return ControlNames.GetUsualName(control);
        }

        string name = ControlNames.GetNameOfPrint(print);
        bool isDrawable = canDraw?.Invoke(name) ?? System.Text.Ascii.IsValid(name);
        return isDrawable ? name : ControlNames.GetUsualName(control);
    }

    /// <summary>Says whether the coming step listens, and forgets it, so that a page that is left cannot take the keys away.</summary>
    internal bool TakeListening()
    {
        bool isListening = IsListening;
        IsListening = false;
        return isListening;
    }

    private int FindIndex(string action)
    {
        ArgumentNullException.ThrowIfNull(action);
        int index = Array.IndexOf(actionNames, action);
        return index >= 0 ? index : throw UnknownAction.CreateError(action, actionNames);
    }
}
