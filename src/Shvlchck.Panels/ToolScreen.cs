// 261230_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Panels;

/// <summary>The controls of a program such as an editor: buttons, sliders, fields and lists in areas side by side.</summary>
/// <remarks>
/// The program describes all its controls anew in every step, between <see cref="Begin"/> and <see cref="End"/>, and gets the answers at
/// once: <c>if (screen.Button("Save")) { Save(); }</c>. Nothing has to be created before or removed later, and the values stay in the
/// program. <see cref="Draw"/> then shows what the last step described.<br/>
/// The name of a control says which one it is, so each name can be there only once in an area. Everything from <c>##</c> on is not shown:
/// <c>"Delete##lamp"</c> is a second button with the word Delete.<br/>
/// Sizes that the program gives are in units, which are pixels of a screen at 100 percent. Areas that it gets back are in pixels of the
/// real screen, because pictures are drawn in them.
/// </remarks>
public sealed partial class ToolScreen : IDisposable
{
    private const float SmallestZoom = 0.5f;

    private const float LargestZoom = 3f;

    /// <summary>Two clicks count as one double click when they are not farther apart, in seconds.</summary>
    private const float DoubleClickSeconds = 0.4f;

    /// <summary>A hand moves the mouse a little between the two clicks, but not farther than this, in units.</summary>
    private const float DoubleClickDistance = 5f;

    private readonly GameData data;
    private readonly GraphicsDevice? graphics;
    private readonly string pressAction;
    private readonly Painter painter = new();
    private readonly PendingKeystrokes keys = new();

    /// <summary>All controls of this step, in the order in which the Tab key goes through them.</summary>
    private readonly List<ShownControl> controls = [];

    private readonly HashSet<uint> usedIds = [];
    private readonly Dictionary<string, string> shownNames = new(StringComparer.Ordinal);
    private readonly Region wholeScreen = new(1, "");

    /// <summary>The fonts and shapes of the scale before, which the last picture may still need until this step has a new one.</summary>
    private ToolLook? look;

    private ScreenArea screenArea;
    private StepTime time;
    private bool isBetweenBeginAndEnd;

    private Vector2 mouse;
    private bool wasMousePressed;
    private bool isMouseDown;
    private bool wasPressTaken;
    private float wheelTurn;

    /// <summary>The control that the mouse button went down on, or 0.</summary>
    private uint heldId;

    private uint lastPressedId;
    private long lastPressStep = long.MinValue / 2;
    private Vector2 lastPressPlace;

    /// <summary>The control that the keyboard steers, or 0.</summary>
    private uint focusId;

    private bool isFocusAField;

    /// <summary>The line around a control appears only when the keyboard is used, because it would disturb with the mouse.</summary>
    private bool isFocusShown;

    /// <summary>The control that has to be scrolled into sight, or 0.</summary>
    private uint revealId;

    private int disabledDepth;
    private float? nextWidth;
    private float nextRoomRight;
    private float? nextNameWidth;
    private Touch last;

    /// <summary>Creates a screen without controls.</summary>
    /// <param name="style">The fonts, sizes and colors, from the program's <c>panels.json</c>.</param>
    /// <param name="data">The program's data, which has the fonts.</param>
    /// <param name="graphics">The graphics card, or null for a screen that is not drawn, such as in a test.</param>
    /// <param name="pressAction">
    /// The action for pressing a control in the program's <c>input.json</c>. It needs the left mouse button, and nothing else.
    /// </param>
    public ToolScreen(PanelStyle style, GameData data, GraphicsDevice? graphics, string pressAction = "press")
    {
        ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(data);
        ArgumentException.ThrowIfNullOrWhiteSpace(pressAction);
        Style = style;
        this.data = data;
        this.graphics = graphics;
        this.pressAction = pressAction;
    }

    /// <summary>Gets the fonts, sizes and colors.</summary>
    public PanelStyle Style { get; }

    /// <summary>Gets or sets how much larger the player wants everything, from 0.5 to 3. It comes on top of the setting of the system.</summary>
    public float Zoom
    {
        get;
        set
        {
            NumberCheck.ThrowIfOutside(value, SmallestZoom, LargestZoom, nameof(Zoom));
            field = value;
        }
    } = 1f;

    /// <summary>
    /// Gets or sets whether the names beside fields and other controls stand against their control, as in a form, and not at the left
    /// side of the line. It counts for the controls that are described after it.
    /// </summary>
    public bool AlignsNamesRight { get; set; }

    /// <summary>Gets how many pixels one unit is.</summary>
    public float Scale => look?.Scale ?? Zoom;

    /// <summary>Gets what the keyboard has to do next. Give it to the <c>Typing</c> property of the window after every step.</summary>
    public TypingMode Typing => isFocusAField ? TypingMode.Text : TypingMode.Controls;

    /// <summary>
    /// Gets the text that the player copied in this step, or null. Give it to the <c>CopyText</c> method of the window.
    /// </summary>
    public string? CopiedText { get; private set; }

    /// <summary>
    /// Gets whether the player is in the middle of changing a value, such as while dragging a slider or typing. Everything until it is
    /// false again belongs together, for undo and for saving.
    /// </summary>
    public bool IsChanging { get; private set; }

    /// <summary>Gets whether a question, a list or a color choice is open over the other controls.</summary>
    public bool HasPopup => popups.Count > 0;

    private ToolLook Look => look ?? throw new ShvlchckException(
        PanelsErrorCodes.WrongOrder, "A control was described before the step began. Call Begin first in every step.");

    private Region Current => regions.Count > 0 ? regions[^1] : throw new ShvlchckException(
        PanelsErrorCodes.WrongOrder,
        "A control was described outside of a step. Describe all controls between Begin and End, in the Update method.");

    private int StepsPerSecond => time.StepsPerSecond;

    /// <summary>Begins a step. Everything that the last one described is forgotten, but not what is typed, scrolled or open.</summary>
    /// <param name="stepTime">The time of the step.</param>
    /// <param name="input">What the player does.</param>
    /// <exception cref="ShvlchckException">
    /// Thrown when <see cref="End"/> is missing, the action for pressing is not in <c>input.json</c>, or a font is missing or damaged.
    /// </exception>
    public void Begin(StepTime stepTime, InputState input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (isBetweenBeginAndEnd)
        {
            throw new ShvlchckException(PanelsErrorCodes.WrongOrder, "Begin was called twice. Call End after the last control of a step.");
        }

        isBetweenBeginAndEnd = true;
        time = stepTime;
        screenArea = new ScreenArea(0f, 0f, input.ScreenSize.Width, input.ScreenSize.Height);
        FitLook(input.ScreenSize.DisplayScale * Zoom);
        ReadMouse(input);
        keys.Begin(input.Keystrokes, isFocusAField);
        CloseWithClickBeside();

        CopiedText = null;
        IsChanging = false;
        controls.Clear();
        usedIds.Clear();
        nextWidth = null;
        nextRoomRight = 0f;
        nextNameWidth = null;
        last = default;
        painter.Begin(Look, screenArea);
        layer = 0;
        topLayer = popups.Count;
        wholeScreen.Begin(screenArea, screenArea, padding: 0, Look.Spacing, scrollBarWidth: 0);
        regions.Add(wholeScreen);
    }

    /// <summary>Ends a step. The keys that no control used now go to the next control.</summary>
    /// <exception cref="ShvlchckException">
    /// Thrown when an area, a group of names or a disabled part is not ended, or <see cref="Begin"/> is missing.
    /// </exception>
    public void End()
    {
        // Also a part that was begun with BeginDisabled(false) has to be ended, although it disables nothing.
        if (!isBetweenBeginAndEnd || regions.Count != 1 || scopes.Count > 0 || disabledParts.Count > 0)
        {
            throw CreateEndError();
        }

        regions.Clear();
        isBetweenBeginAndEnd = false;
        MoveWithKeys();
        RemoveOldPopups();
        KeepFocusSensible();
        PaintHint();

        if (!isMouseDown)
        {
            heldId = 0;
        }
    }

    /// <summary>Draws the controls of the last step, over everything that was drawn before.</summary>
    /// <param name="frame">The picture.</param>
    public void Draw(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        painter.Draw(frame);
    }

    /// <summary>Says whether the player pressed a letter or digit together with Control, or with Command on a Mac.</summary>
    /// <remarks>
    /// It is false while a question is open, and for the shortcuts that the field with the keyboard needs itself, such as Control and Z
    /// while there is something to undo in it.
    /// </remarks>
    /// <param name="letter">The small letter or the digit.</param>
    /// <param name="hasShift">Whether Shift has to be held too.</param>
    /// <returns>True in one step.</returns>
    public bool WasShortcutPressed(char letter, bool hasShift = false)
    {
        return popups.Count == 0 && !DoesFieldNeed(letter) && keys.TakeShortcut(letter, hasShift);
    }

    /// <summary>Says whether the player pressed a key that no control used. Ask after all controls.</summary>
    /// <param name="key">The key, such as Delete for removing what is chosen.</param>
    /// <returns>True in one step.</returns>
    public bool WasKeyPressed(EditingKey key)
    {
        return popups.Count == 0 && keys.Take(key, out _);
    }

    /// <summary>Gives the keyboard to a control, such as to the field for searching after Control and F.</summary>
    /// <param name="name">The name of the control, with everything after <c>##</c>. It must be on the screen in the step before.</param>
    /// <returns>False when there is no such control at the moment.</returns>
    public bool GiveKeyboardTo(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        foreach (ShownControl control in shownBefore)
        {
            if (control.Name == name)
            {
                SetFocus(control, isShown: true);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Adds what is on the screen to the state of the program: which control has the keyboard, and the name and middle of each one that
    /// can be used. A script for the <c>run</c> command can then point at them.
    /// </summary>
    /// <param name="state">The group that gets the values, such as <c>state.AddGroup("controls")</c>.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Add("keyboard", FindName(focusId));
        state.Add("isTyping", isFocusAField);
        state.Add("openPopups", popups.Count);
        int usableLayer = popups.Count;
        state.AddList(
            "usable",
            controls.Where(control => control.Layer == usableLayer && !control.Visible.IsEmpty),
            (group, control) =>
            {
                group.Add("name", control.Name);
                group.Add("kind", control.Kind);
                group.Add("place", control.Visible.Center);
            });
    }

    /// <summary>Frees the fonts and shapes on the graphics card. The engine does it too when the program ends.</summary>
    public void Dispose()
    {
        look?.Dispose();
        look = null;
    }

    /// <summary>All controls of the last step, for tests.</summary>
    internal IReadOnlyList<ShownControl> Controls => controls;

    /// <summary>How many things the next picture has, for tests.</summary>
    internal int PaintedCount => painter.Count;

    /// <summary>Says whether a control has the keyboard, for tests.</summary>
    internal bool HasKeyboard(in ShownControl control)
    {
        return control.Id == focusId;
    }

    /// <summary>Finds a control of the last step, for tests.</summary>
    internal ShownControl? FindControl(string name)
    {
        foreach (ShownControl control in controls)
        {
            if (control.Name == name)
            {
                return control;
            }
        }

        return null;
    }

    private void FitLook(float scale)
    {
        if (look?.Scale == scale)
        {
            return;
        }

        look?.Dispose();
        look = new ToolLook(Style, data, graphics, scale);
    }

    private void ReadMouse(InputState input)
    {
        mouse = input.MousePosition ?? new Vector2(float.NegativeInfinity);
        wasMousePressed = input.WasPressed(pressAction);
        isMouseDown = input.IsDown(pressAction);
        wheelTurn = input.WheelTurn.Y;
        wasPressTaken = false;

        // Whatever the mouse was dragging stays where it is, and letting go counts for nothing.
        if (input.WasFocusLost)
        {
            heldId = 0;
        }
    }

    /// <summary>Takes a place on the screen for a control, and finds out what the player does with it.</summary>
    private Touch AddControl(uint id, string name, ControlKind kind, ScreenArea area)
    {
        if (!usedIds.Add(id))
        {
            throw new ShvlchckException(
                PanelsErrorCodes.SameNameTwice,
                $"Two controls of the area '{Current.Name}' are called '{name}', so they cannot be told apart. Add ## and something of its "
                    + $"own to one of them, such as \"{name}##2\", or put BeginNames and EndNames around each part of a list.");
        }

        ScreenArea visible = area.Intersect(painter.Clip);
        bool isUsable = disabledDepth == 0 && layer == topLayer;

        if (disabledDepth == 0 && kind != ControlKind.ScrollBar)
        {
            controls.Add(new ShownControl(id, name, kind, area, visible, layer, Current.Id));
        }

        bool isUnderMouse = isUsable && visible.Contains(mouse);
        bool wasPressed = isUnderMouse && wasMousePressed && !wasPressTaken;
        bool wasDoubleClicked = wasPressed && TakePress(id, kind);
        bool isHeld = heldId == id;

        if (revealId == id)
        {
            Reveal(area);
        }

        last = new Touch(
            id,
            area,
            isUnderMouse && (heldId == 0 || isHeld),
            wasPressed,
            isHeld && isMouseDown,
            isHeld && !isMouseDown && isUnderMouse,
            wasDoubleClicked,
            isUsable && focusId == id,
            disabledDepth > 0 && layer == topLayer && heldId == 0 && visible.Contains(mouse));
        return last;
    }

    /// <summary>Remembers which control the mouse button went down on.</summary>
    /// <returns>True for the second one of two quick clicks.</returns>
    private bool TakePress(uint id, ControlKind kind)
    {
        wasPressTaken = true;
        heldId = id;
        bool isDouble = lastPressedId == id
            && time.StepNumber - lastPressStep <= DoubleClickSeconds * StepsPerSecond
            && Vector2.Distance(mouse, lastPressPlace) <= DoubleClickDistance * Look.Scale;
        lastPressedId = isDouble ? 0 : id;
        lastPressStep = time.StepNumber;
        lastPressPlace = mouse;

        if (kind != ControlKind.ScrollBar)
        {
            focusId = id;
            isFocusAField = kind == ControlKind.Field;
            isFocusShown = false;
        }

        return isDouble;
    }

    /// <summary>Paints the line around the control that has the keyboard.</summary>
    private void PaintFocus(in Touch touch)
    {
        if (touch.HasFocus && (isFocusShown || isFocusAField))
        {
            painter.AddFocus(touch.Area, Style.Colors.Focus);
        }
    }

    private Color FindFill(in Touch touch, Color still)
    {
        if (touch.IsHeld)
        {
            return Style.Colors.Pressed;
        }

        return touch.IsHovered ? Style.Colors.Hovered : still;
    }

    private ShvlchckException CreateEndError()
    {
        string problem = this switch
        {
            { isBetweenBeginAndEnd: false } => "Begin was not called before End.",
            { regions.Count: > 1 } => $"The area '{Current.Name}' was not ended. Call EndArea after its last control.",
            { scopes.Count: > 0 } => "BeginNames was called more often than EndNames.",
            _ => "BeginDisabled was called more often than EndDisabled.",
        };
        return new ShvlchckException(PanelsErrorCodes.WrongOrder, problem);
    }
}
