// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core.Input;

namespace Shvlchck.Core;

/// <summary>What the player does during one simulation step.</summary>
/// <remarks>
/// A game asks for its own actions, such as "move-left", and never for keys or buttons. <c>input.json</c> connects the two.<br/>
/// The engine reuses this object for every step, so do not keep it after the update method returns.
/// </remarks>
public sealed class InputState
{
    /// <summary>How far a stick or trigger must be moved before it counts as pressed.</summary>
    private const float PressedStrength = 0.5f;

    private readonly string[] actionNames;
    private readonly Dictionary<string, int> indexesByName;
    private float[] strengths;
    private float[] previousStrengths;

    /// <param name="actionNames">The names of the game's actions.</param>
    /// <param name="screenSize">The size of the picture before the first step, or null when it does not matter.</param>
    internal InputState(IEnumerable<string> actionNames, ScreenSize? screenSize = null)
    {
        ScreenSize = screenSize ?? new ScreenSize(1, 1);
        this.actionNames = [.. actionNames];
        indexesByName = this.actionNames.Index().ToDictionary(action => action.Item, action => action.Index, StringComparer.Ordinal);
        strengths = new float[this.actionNames.Length];
        previousStrengths = new float[this.actionNames.Length];
    }

    /// <summary>Gets where the mouse is, or null when it has not been over the window yet.</summary>
    /// <remarks>
    /// It is the distance in pixels from the top left corner of the picture. Give it to the camera's <c>ScreenToWorld</c>
    /// or <c>ScreenToGround</c> method, together with <see cref="ScreenSize"/>, to find the place in the world.<br/>
    /// While a mouse button is held, it goes on outside the window. The numbers are then below 0 or beyond <see cref="ScreenSize"/>.
    /// </remarks>
    public Vector2? MousePosition { get; private set; }

    /// <summary>Gets whether the mouse moved since the step before.</summary>
    public bool HasMouseMoved { get; private set; }

    /// <summary>Gets the size of the picture during this step.</summary>
    /// <remarks>Rules must use this one and not the size of the frame, so that a recording gives the same result again.</remarks>
    public ScreenSize ScreenSize { get; private set; }

    /// <summary>Gets whether the window lost the focus since the step before, such as when the player switched to another window.</summary>
    /// <remarks>
    /// It is true in only one step. A game that can be paused should pause then, and go on only when the player asks for it.<br/>
    /// A recording keeps it, so that the game pauses at the same step again.
    /// </remarks>
    public bool WasFocusLost { get; private set; }

    /// <summary>
    /// Gets the files that the player dragged onto the window since the step before, in the order that the system gave them. It is
    /// nearly always empty.
    /// </summary>
    /// <remarks>
    /// Each file is here in only one step. A folder counts as a file, but cannot be read.<br/>
    /// A recording keeps only the paths, so it gives the same game again as long as the files are still there and unchanged.
    /// </remarks>
    public IReadOnlyList<DroppedFile> DroppedFiles { get; private set; } = [];

    /// <summary>
    /// Gets what the player typed since the step before, in order: letters, keys that move through text, shortcuts and pasted text.
    /// </summary>
    /// <remarks>
    /// It is empty until the program sets the <c>Typing</c> property of its window, so a game that does not ask is steered as always. The
    /// <see cref="TypingMode"/> says what arrives.<br/>
    /// A recording keeps all of it, so nobody should type a password while one is made.
    /// </remarks>
    public IReadOnlyList<Keystroke> Keystrokes { get; private set; } = [];

    /// <summary>
    /// Gets how far the mouse wheel was turned since the step before, in notches. Y is above 0 when it was turned away from the player.
    /// </summary>
    /// <remarks>
    /// X is above 0 for wheels and touchpads that also go to the right. A touchpad gives parts of a notch. Unlike actions, the wheel is
    /// not in <c>input.json</c>.
    /// </remarks>
    public Vector2 WheelTurn { get; private set; }

    /// <summary>
    /// Gets the answers that the player gave in the system's windows for files since the step before. It is nearly always empty.
    /// </summary>
    /// <remarks>Each answer to a <see cref="FileQuestion"/> is here in only one step, which can be minutes after the question.</remarks>
    public IReadOnlyList<FileAnswer> FileAnswers { get; private set; } = [];

    /// <summary>
    /// Gets whether the player wanted to close the window since the step before. It is true only in a program that decides this itself.
    /// </summary>
    /// <remarks>
    /// The <c>AsksBeforeClosing</c> property of the program's window turns it on. The program can then ask whether to save, and calls the
    /// window's <c>Close</c> method when it is done.
    /// </remarks>
    public bool WasCloseRequested { get; private set; }

    /// <summary>
    /// Gets the key, button or direction of a stick that went down since the step before, or null. It is there only after
    /// <see cref="ChosenControls.ListenInNextStep"/>.
    /// </summary>
    /// <remarks>
    /// It is for a page on which players choose their keys. A stick has its plain direction here, such as
    /// <see cref="InputControl.GamepadLeftStickLeft"/>.
    /// </remarks>
    public InputControl? PressedControl { get; private set; }

    internal IReadOnlyList<string> ActionNames => actionNames;

    internal ReadOnlySpan<float> Strengths => strengths;

    /// <summary>Says whether the player is doing an action, such as holding its key down.</summary>
    /// <param name="action">The name of the action in <c>input.json</c>.</param>
    /// <returns>True when a key or button is down, or a stick or trigger is moved at least halfway.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when there is no action with this name.
    /// </exception>
    public bool IsDown(string action)
    {
        return strengths[FindIndex(action)] >= PressedStrength;
    }

    /// <summary>Says whether the player started an action in this step. Holding a key down counts once.</summary>
    /// <param name="action">The name of the action in <c>input.json</c>.</param>
    /// <returns>True in the first step of each press.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when there is no action with this name.
    /// </exception>
    public bool WasPressed(string action)
    {
        int index = FindIndex(action);
        return strengths[index] >= PressedStrength && previousStrengths[index] < PressedStrength;
    }

    /// <summary>Says whether the player stopped an action in this step, such as by letting go of its key or mouse button.</summary>
    /// <remarks>
    /// Losing the focus lets go of everything too. A game in which letting go does something, such as putting down what the mouse
    /// carries, looks at <see cref="WasFocusLost"/> first.
    /// </remarks>
    /// <param name="action">The name of the action in <c>input.json</c>.</param>
    /// <returns>True in the first step after each press.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when there is no action with this name.
    /// </exception>
    public bool WasReleased(string action)
    {
        int index = FindIndex(action);
        return strengths[index] < PressedStrength && previousStrengths[index] >= PressedStrength;
    }

    /// <summary>Says how strongly the player does an action, for movement that a stick can control.</summary>
    /// <param name="action">The name of the action in <c>input.json</c>.</param>
    /// <returns>0 for not at all, up to 1 for fully. A key or button is always one or the other.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when there is no action with this name.
    /// </exception>
    public float GetStrength(string action)
    {
        return strengths[FindIndex(action)];
    }

    /// <summary>Reads which way the player wants to go, from four keys or from a stick.</summary>
    /// <param name="left">The name of the action in <c>input.json</c> that leads to the left, such as <c>move-left</c>.</param>
    /// <param name="right">The same for the right.</param>
    /// <param name="down">The same for down.</param>
    /// <param name="up">The same for up.</param>
    /// <returns>The way, where Y points up. It is at most one long, so that nobody is faster diagonally.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when there is no action with one of the names.
    /// </exception>
    public Vector2 GetDirection(string left, string right, string down, string up)
    {
        Vector2 way = new(GetStrength(right) - GetStrength(left), GetStrength(up) - GetStrength(down));
        return way.Length() > 1f ? Vector2.Normalize(way) : way;
    }

    /// <summary>Moves on to the next step.</summary>
    /// <param name="newStrengths">One strength for each action, in the order of <see cref="ActionNames"/>.</param>
    /// <param name="mousePosition">Where the mouse is.</param>
    /// <param name="screenSize">The size of the picture.</param>
    /// <param name="wasFocusLost">Whether the window lost the focus since the step before.</param>
    /// <param name="droppedFiles">The files that were dragged onto the window since the step before, or null for none.</param>
    /// <param name="toolInput">What was typed and answered since the step before, or null for nothing.</param>
    internal void Advance(
        ReadOnlySpan<float> newStrengths,
        Vector2? mousePosition,
        ScreenSize screenSize,
        bool wasFocusLost = false,
        IReadOnlyList<DroppedFile>? droppedFiles = null,
        ToolInput? toolInput = null)
    {
        toolInput ??= ToolInput.Nothing;
        Keystrokes = toolInput.Keystrokes;
        WheelTurn = toolInput.WheelTurn;
        FileAnswers = toolInput.FileAnswers;
        WasCloseRequested = toolInput.IsCloseRequested;
        PressedControl = toolInput.PressedControl;
        DroppedFiles = droppedFiles ?? [];
        WasFocusLost = wasFocusLost;
        (previousStrengths, strengths) = (strengths, previousStrengths);
        newStrengths.CopyTo(strengths);
        HasMouseMoved = MousePosition is not null && mousePosition != MousePosition;
        MousePosition = mousePosition;
        ScreenSize = screenSize;
    }

    private int FindIndex(string action)
    {
        ArgumentNullException.ThrowIfNull(action);
        return indexesByName.TryGetValue(action, out int index) ? index : throw UnknownAction.CreateError(action, actionNames);
    }
}
