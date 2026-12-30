// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Core.Input;

namespace Shvlchck.Menus;

/// <summary>A key or button that does two things.</summary>
/// <param name="Control">The key or button.</param>
/// <param name="OtherAction">The name of the other action in <c>input.json</c>.</param>
public readonly record struct DoubleUse(InputControl Control, string OtherAction);

/// <summary>Keeps the keys and buttons that the player chose, so that they are still there after a restart.</summary>
/// <remarks>
/// Make one when the game starts, and the player's choices count from the first step on. They are in <c>controls.json</c> among the
/// player's files, and <c>input.json</c> never changes. What no longer fits the game is left out, and a damaged file counts as none.
/// </remarks>
public sealed class ControlsKeeper
{
    private const string MenuActionStart = "menu-";
    private const string PauseAction = "pause";

    /// <summary>What a menu cannot do without. Going back is not here, because pausing leaves a menu too.</summary>
    private static readonly string[] NeededMenuActions =
        ["menu-up", "menu-down", "menu-left", "menu-right", "menu-select", "menu-click"];

    private readonly SafePlayerFiles files;

    /// <summary>Reads what the player chose, and lets it count from now on.</summary>
    /// <param name="files">Where the choices are kept.</param>
    /// <param name="controls">The controls of the game, which a game gets as <c>start.Controls</c>.</param>
    /// <param name="screen">The page, which says what can be changed.</param>
    /// <exception cref="ShvlchckException">
    /// Thrown when the page has no actions, one that the game does not have, one twice, or one that all menus need.
    /// </exception>
    public ControlsKeeper(SafePlayerFiles files, ChosenControls controls, ControlsScreen screen)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(controls);
        ArgumentNullException.ThrowIfNull(screen);

        if (FindMistake(screen, controls) is string mistake)
        {
            throw new ShvlchckException(MenuErrorCodes.MistakeInMenu, $"The page \"{screen.Heading}\" {mistake}");
        }

        this.files = files;
        Controls = controls;
        Screen = screen;
        UseKeptChoices();
    }

    /// <summary>Gets the controls of the game with everything that the player chose.</summary>
    public ChosenControls Controls { get; }

    internal ControlsScreen Screen { get; }

    /// <summary>
    /// Lets a key or button do an action, in place of all others of the same device, and keeps that for the player. The other devices stay
    /// as they are.
    /// </summary>
    /// <param name="action">The name of the action in <c>input.json</c>.</param>
    /// <param name="control">The key, button or direction of a stick.</param>
    /// <returns>
    /// False when it cannot be, because the action is <c>pause</c> and menus need the key or button for something else. Nothing changed then.
    /// </returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when there is no such action on the page.
    /// </exception>
    public bool Choose(string action, InputControl control)
    {
        ThrowIfNotOnPage(action);

        if (IsNeededInMenus(action, control))
        {
            return false;
        }

        // An action that steers freely goes on to do so with another stick.
        bool steers = Controls.GetFirstControls(action).Any(ControlNames.IsSteering);
        Controls.Change(action, ChosenControls.FindDevice(control), [steers ? ControlNames.ToSteering(control) : control]);
        Save();
        return true;
    }

    /// <summary>Gives an action the controls of <c>input.json</c> again.</summary>
    /// <param name="action">The name of the action in <c>input.json</c>.</param>
    /// <exception cref="ShvlchckException">
    /// Thrown when there is no such action on the page.
    /// </exception>
    public void Reset(string action)
    {
        ThrowIfNotOnPage(action);
        Controls.Reset(action);
        Save();
    }

    /// <summary>Gives all actions of the page the controls of <c>input.json</c> again.</summary>
    public void ResetAll()
    {
        foreach (ChangeableAction action in Screen.Actions)
        {
            Controls.Reset(action.Action);
        }

        Save();
    }

    /// <summary>Finds a key or button of an action that also does another one.</summary>
    /// <remarks>
    /// Menus do not count, because nobody plays while one is open. What the game itself uses twice in <c>input.json</c> is no mistake
    /// either.
    /// </remarks>
    /// <param name="action">The name of the action in <c>input.json</c>.</param>
    /// <returns>The first one, or null when there is none.</returns>
    public DoubleUse? FindDoubleUse(string action)
    {
        foreach (InputControl control in Controls.GetControls(action))
        {
            foreach (string other in Controls.ActionNames)
            {
                if (other != action && !IsForMenus(other) && Does(Controls.GetControls(other), control)
                    && !(Does(Controls.GetFirstControls(action), control) && Does(Controls.GetFirstControls(other), control)))
                {
                    return new DoubleUse(control, other);
                }
            }
        }

        return null;
    }

    /// <summary>Adds the controls of each action on the page to what a game reports about itself.</summary>
    /// <param name="state">The group for them, such as <c>state.AddGroup("controls")</c>.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        foreach (ChangeableAction action in Screen.Actions)
        {
            state.Add(action.Action, string.Join(", ", Controls.GetControls(action.Action).Select(ControlNames.GetNameInFiles)));
        }
    }

    private static bool IsForMenus(string action)
    {
        return action.StartsWith(MenuActionStart, StringComparison.Ordinal);
    }

    /// <summary>The steering and the plain direction are the same movement of a stick.</summary>
    private static bool Does(IReadOnlyList<InputControl> controls, InputControl control)
    {
        return controls.Any(other => ControlNames.ToPlain(other) == ControlNames.ToPlain(control));
    }

    private static string? FindMistake(ControlsScreen screen, ChosenControls controls)
    {
        if (screen.Actions.Count == 0)
        {
            return "has no 'actions', so there is nothing to change. Add at least one.";
        }

        HashSet<string> seen = [];

        foreach (string action in screen.Actions.Select(changeable => changeable.Action))
        {
            if (IsForMenus(action))
            {
                return $"has the action '{action}', which all menus need. Remove it, so that nobody can lock themselves out.";
            }

            if (!controls.ActionNames.Contains(action))
            {
                return $"has the action '{action}', which is not in {InputFile.FileName}. Add it there, or correct the name.";
            }

            if (!seen.Add(action))
            {
                return $"has the action '{action}' twice. Remove one of them.";
            }
        }

        return null;
    }

    private void ThrowIfNotOnPage(string action)
    {
        if (!Screen.Actions.Any(changeable => changeable.Action == action))
        {
            throw new ShvlchckException(
                MenuErrorCodes.MistakeInMenu,
                $"The page \"{Screen.Heading}\" does not have the action '{action}'. Add it to its 'actions', or correct the name.");
        }
    }

    /// <summary>
    /// A game looks at <c>pause</c> also in its menus. If it had the key that chooses a line, no line could be chosen any more.
    /// </summary>
    private bool IsNeededInMenus(string action, InputControl control)
    {
        return action == PauseAction
            && !Does(Controls.GetFirstControls(PauseAction), control)
            && NeededMenuActions.Any(needed => Controls.ActionNames.Contains(needed) && Does(Controls.GetControls(needed), control));
    }

    private void UseKeptChoices()
    {
        if (files.Read(ControlsFile.FileName, ControlsFile.Format) is not ControlsFile kept)
        {
            return;
        }

        foreach (string action in Screen.Actions.Select(changeable => changeable.Action))
        {
            if (kept.Actions.TryGetValue(action, out ChosenKeys? keys))
            {
                UseKeptChoice(action, keys);
            }
        }
    }

    private void UseKeptChoice(string action, ChosenKeys keys)
    {
        foreach (ControlDevice device in Enum.GetValues<ControlDevice>())
        {
            InputControl[] fitting =
            [
                .. (keys.Get(device) ?? [])
                    .Select(ControlNames.FindByNameInFiles)
                    .OfType<InputControl>()
                    .Where(control => ChosenControls.FindDevice(control) == device && !IsNeededInMenus(action, control)),
            ];

            if (fitting.Length > 0)
            {
                Controls.Change(action, device, fitting);
            }
        }
    }

    private void Save()
    {
        Dictionary<string, ChosenKeys> changed = Screen.Actions
            .Select(changeable => changeable.Action)
            .Where(Controls.IsChanged)
            .ToDictionary(action => action, DescribeChoice);
        files.Write(ControlsFile.FileName, new ControlsFile { Actions = changed }, ControlsFile.Format);
    }

    private ChosenKeys DescribeChoice(string action)
    {
        return new ChosenKeys
        {
            Keyboard = DescribeChoice(action, ControlDevice.Keyboard),
            Mouse = DescribeChoice(action, ControlDevice.Mouse),
            Gamepad = DescribeChoice(action, ControlDevice.Gamepad),
        };
    }

    /// <summary>Gives the names for one device, or null when the player did not change it.</summary>
    private string[]? DescribeChoice(string action, ControlDevice device)
    {
        InputControl[] now = Select(Controls.GetControls(action), device);
        return now.SequenceEqual(Select(Controls.GetFirstControls(action), device)) ? null : [.. now.Select(ControlNames.GetNameInFiles)];
    }

    private static InputControl[] Select(IReadOnlyList<InputControl> controls, ControlDevice device)
    {
        return [.. controls.Where(control => ChosenControls.FindDevice(control) == device)];
    }
}
