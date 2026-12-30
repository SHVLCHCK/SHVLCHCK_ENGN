// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Manuals;

namespace Shvlchck.Menus;

/// <summary>A button of the page with the manual.</summary>
public enum ManualButton
{
    /// <summary>Goes back, and in the end out of the manual.</summary>
    Back,

    /// <summary>Shows the page before.</summary>
    Previous,

    /// <summary>Shows the next page.</summary>
    Next,

    /// <summary>Shows the list of all pages.</summary>
    Contents,
}

/// <summary>What the player did in the manual during one step.</summary>
/// <param name="HasMoved">Whether something else shows or is selected now. This is the moment for a soft sound.</param>
/// <param name="HasChosen">Whether the player followed a link or used a button.</param>
/// <param name="IsLeaving">Whether the player wants to leave the manual. The game then shows what was there before.</param>
/// <param name="AddressToOpen">
/// The page on the web that the player wants to see, and null in every other step. The player was asked already. Give it to
/// <c>GameWindow.ShowWebPage</c>.
/// </param>
public readonly record struct ManualMenuResponse(bool HasMoved, bool HasChosen, bool IsLeaving, string? AddressToOpen);

/// <summary>The page on which players read the manual of the game.</summary>
/// <remarks>
/// Call <see cref="Open"/> when the player wants to read, <see cref="Step"/> in each step while the page is on the screen, and draw it with
/// <see cref="MenuPainter.Draw(Frame, ManualMenu)"/>. It begins with the list of all pages.<br/>
/// The keys for up and down go through the page and select each link on the way, those for left and right turn pages, the one that chooses a
/// line follows a link, and the one for back goes back. A mouse can do all of it too.
/// </remarks>
public sealed class ManualMenu : IDisposable
{
    private const string DefaultKeysHeading = "controls";

    private readonly GameManual manual;
    private readonly SettingsKeeper? settings;
    private readonly ControlsKeeper? controls;
    private float textScale;

    /// <summary>Where the mouse holds the bar, from the top of its full part, or null.</summary>
    private float? heldBarPlace;

    /// <summary>Creates the page. It shows the list of all pages.</summary>
    /// <param name="manual">The manual, which <see cref="GameManual.Open"/> reads.</param>
    /// <param name="screen">The texts, places and colors.</param>
    /// <param name="style">The sizes and colors that all menus of the game share, before the player's text size changes them.</param>
    /// <param name="font">The font, which <see cref="Font.Load"/> reads with the name in <see cref="ManualScreen.Font"/>.</param>
    /// <param name="graphics">The graphics card, which gets the pictures of the page that shows.</param>
    /// <param name="settings">What keeps the settings, for the text size of the player. Without it, texts are of normal size.</param>
    /// <param name="controls">
    /// What keeps the keys and buttons. With it, the manual also has a table with those that the player has now.
    /// </param>
    /// <exception cref="ShvlchckException">
    /// Thrown when the font does not have a character of the manual. The check command finds this too, and all others at once.
    /// </exception>
    public ManualMenu(
        GameManual manual,
        ManualScreen screen,
        MenuStyle style,
        Font font,
        GraphicsDevice graphics,
        SettingsKeeper? settings = null,
        ControlsKeeper? controls = null)
    {
        ArgumentNullException.ThrowIfNull(manual);
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(graphics);
        this.manual = manual;
        this.settings = settings;
        this.controls = controls;
        Screen = screen;
        Style = style;
        Font = font;
        Pictures = new ManualPictures(manual, graphics);
        textScale = settings?.Current.TextScale ?? 1f;
        ManualTexts texts = screen.Texts;
        Reading = new ManualReading(manual, new ReadingTexts(screen.Heading, texts.WebQuestion, texts.OpenWeb, texts.Stay), CreateLook());
        Open();
    }

    /// <summary>Gets the title of the page that shows: a main heading of the manual, or the heading of the list of all pages.</summary>
    public string PageTitle => Reading.Title;

    /// <summary>Gets whether the list of all pages shows.</summary>
    public bool IsInContents => Reading.IsInContents;

    /// <summary>Gets the words of the selected link, or null when none is selected.</summary>
    public string? SelectedLink => Reading.SelectedLink < 0 ? null : FindWords(Reading.SelectedLink);

    /// <summary>Gets the address on the web that the page asks about now, or null.</summary>
    public string? AskedAddress => Reading.AskedAddress;

    internal ManualScreen Screen { get; }

    internal MenuStyle Style { get; }

    internal Font Font { get; }

    internal ManualReading Reading { get; }

    internal ManualPictures Pictures { get; }

    /// <summary>The button below the mouse, or null.</summary>
    internal ManualButton? PointedButton { get; private set; }

    /// <summary>Where the text is.</summary>
    internal MenuBox Page => new(Screen.Left, Screen.Top, Screen.Width, Screen.Height);

    /// <summary>Frees the pictures. Call it when the game makes another page, such as after reading its data again.</summary>
    public void Dispose()
    {
        Pictures.Dispose();
    }

    /// <summary>Opens the manual anew, with the keys and buttons that the player has now.</summary>
    /// <param name="page">
    /// The page, as a link would name it from <c>README.md</c>, such as "#tips" or "Keys.md#mouse". Without it, the list of all pages shows.
    /// </param>
    /// <exception cref="ArgumentException">Thrown when the manual does not have the page.</exception>
    public void Open(string? page = null)
    {
        ManualGoal? goal = page is null ? null : manual.FindPage(page) ?? throw new ArgumentException($"The manual has no page '{page}'.", nameof(page));
        FollowTextSize();
        Reading.SetExtra(controls is null ? null : new ExtraTable(Screen.KeysHeading ?? DefaultKeysHeading, Screen.Texts.YourKeys, CreateKeysTable(controls)));
        Reading.Open(goal);
        heldBarPlace = null;
        PointedButton = null;
    }

    /// <summary>Lets the player use the page for one step.</summary>
    /// <param name="time">How long the step is.</param>
    /// <param name="input">What the player does. The game's <c>input.json</c> needs the same actions as for every menu.</param>
    /// <returns>What happened.</returns>
    public ManualMenuResponse Step(StepTime time, InputState input)
    {
        ArgumentNullException.ThrowIfNull(input);
        MenuInput menuInput = MenuInput.Read(input);
        FollowTextSize();
        Vector2? pointer = FindPlace(menuInput);

        if (menuInput.HasMouseMoved || menuInput.IsClickPressed)
        {
            PointedButton = FindButton(pointer);
        }

        if (HoldBar(menuInput, pointer))
        {
            return default;
        }

        if (menuInput.IsClickPressed && PointedButton is ManualButton button)
        {
            return Use(button);
        }

        ReadingResponse response = Reading.Step(
            new ReadingInput
            {
                IsUpDown = input.IsDown("menu-up"),
                IsDownDown = input.IsDown("menu-down"),
                IsPreviousPressed = menuInput.IsLeftPressed,
                IsNextPressed = menuInput.IsRightPressed,
                IsSelectPressed = menuInput.IsSelectPressed,
                IsBackPressed = menuInput.IsBackPressed || menuInput.IsPausePressed,
                WheelTurn = input.WheelTurn.Y,
                Pointer = pointer is Vector2 place && Page.Contains(place) ? place - new Vector2(Page.Left, Page.Top) : null,
                HasPointerMoved = menuInput.HasMouseMoved,
                IsClicked = menuInput.IsClickPressed,
            },
            time.StepSeconds);
        return new ManualMenuResponse(response.HasMoved, response.HasChosen, response.IsLeaving, response.AddressToOpen);
    }

    /// <summary>Gives the area of a link that shows now, such as to click on it in a test.</summary>
    /// <param name="words">What the link says.</param>
    /// <returns>The area of its first line, in the unit of <see cref="MenuStyle.DesignWidth"/>.</returns>
    /// <exception cref="ArgumentException">Thrown when the page does not have the link. It can be above or below what shows.</exception>
    public MenuBox GetLink(string words)
    {
        for (int link = 0; link < Reading.Layout.Links.Length; link++)
        {
            if (FindWords(link) == words)
            {
                return ToScreen(Reading.Layout.Links[link].Areas[0]);
            }
        }

        throw new ArgumentException($"The page \"{PageTitle}\" has no link \"{words}\".", nameof(words));
    }

    /// <summary>Gives the area of a button.</summary>
    /// <param name="button">The button.</param>
    /// <returns>The area, in the unit of <see cref="MenuStyle.DesignWidth"/>.</returns>
    public MenuBox GetButton(ManualButton button)
    {
        float width = Screen.Width / 4f;
        int place = button switch
        {
            ManualButton.Back => 0,
            ManualButton.Previous => 1,
            ManualButton.Next => 2,
            _ => 3,
        };
        return new MenuBox(Screen.Left + (place * width), Screen.ButtonsTop, width, Screen.ButtonsHeight);
    }

    /// <summary>Adds what the player sees to what a game reports about itself.</summary>
    /// <param name="state">What the game adds the rest to.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Add("manualPage", PageTitle);
        state.Add("selectedLink", SelectedLink);
        state.Add("askedAddress", AskedAddress);
    }

    internal bool IsAvailable(ManualButton button)
    {
        return button switch
        {
            ManualButton.Previous => Reading.HasPrevious,
            ManualButton.Next => Reading.HasNext,
            ManualButton.Contents => !Reading.IsInContents,
            _ => true,
        };
    }

    internal string GetText(ManualButton button)
    {
        ManualTexts texts = Screen.Texts;
        return button switch
        {
            ManualButton.Back => texts.Back,
            ManualButton.Previous => texts.Previous,
            ManualButton.Next => texts.Next,
            _ => texts.Contents,
        };
    }

    /// <summary>Gives the place of a piece of the page as it is scrolled now.</summary>
    internal MenuBox ToScreen(in PageArea area)
    {
        return new MenuBox(Page.Left + area.Left, Page.Top + area.Top - Reading.ShownScroll, area.Width, area.Height);
    }

    /// <summary>Gives the bar that shows how far the page is scrolled, or null for a page that shows completely.</summary>
    internal (MenuBox Whole, MenuBox Full)? FindBar()
    {
        if (Reading.LastScroll <= 0f)
        {
            return null;
        }

        MenuBox whole = new(Page.Right + (Style.RowMargin / 2f), Page.Top, Style.RowMargin / 3f, Page.Height);
        float height = whole.Height * Page.Height / Reading.Layout.Height;

        // On a very long page, the full part would get too small for a mouse.
        height = MathF.Max(height, MathF.Min(whole.Height / 2f, Style.RowHeight / 2f));
        return (whole, whole with { Top = whole.Top + ((whole.Height - height) * Reading.ShownScroll / Reading.LastScroll), Height = height });
    }

    private ReadingLook CreateLook()
    {
        return new ReadingLook(new ManualLetters(Font, Screen, textScale), Pictures.Measure, Screen.Width, Screen.Height);
    }

    private void FollowTextSize()
    {
        float scale = settings?.Current.TextScale ?? 1f;

        if (scale != textScale)
        {
            textScale = scale;
            Reading.SetLook(CreateLook());
        }
    }

    /// <summary>Lets the mouse drag the bar. The bar is thin, so the mouse can also be a bit beside it.</summary>
    private bool HoldBar(in MenuInput input, Vector2? pointer)
    {
        if (!input.IsClickDown || pointer is not Vector2 place || FindBar() is not (MenuBox whole, MenuBox full))
        {
            heldBarPlace = null;
            return false;
        }

        if (input.IsClickPressed && (whole with { Left = Page.Right, Width = Style.RowMargin * 1.5f }).Contains(place))
        {
            bool isOnFullPart = place.Y >= full.Top && place.Y < full.Bottom;
            heldBarPlace = isOnFullPart ? place.Y - full.Top : full.Height / 2f;
        }

        if (heldBarPlace is not float held)
        {
            return false;
        }

        Reading.ScrollTo((place.Y - held - whole.Top) / (whole.Height - full.Height) * Reading.LastScroll);
        return true;
    }

    private ManualMenuResponse Use(ManualButton button)
    {
        if (!IsAvailable(button))
        {
            return default;
        }

        bool isLeaving = false;

        switch (button)
        {
            case ManualButton.Back:
                isLeaving = !Reading.GoBack();
                break;
            case ManualButton.Contents:
                Reading.ShowContents();
                break;
            default:
                Reading.TurnPage(button == ManualButton.Next ? 1 : -1);
                break;
        }

        return new ManualMenuResponse(HasMoved: !isLeaving, HasChosen: true, isLeaving, AddressToOpen: null);
    }

    private ManualButton? FindButton(Vector2? pointer)
    {
        if (pointer is Vector2 place)
        {
            for (ManualButton button = ManualButton.Back; button <= ManualButton.Contents; button++)
            {
                if (GetButton(button).Contains(place))
                {
                    return button;
                }
            }
        }

        return null;
    }

    private Vector2? FindPlace(in MenuInput input)
    {
        return input.Pointer is Vector2 pixel
            ? DesignFit.Create(Style.DesignWidth, Style.DesignHeight, input.ScreenSize).FromScreen(pixel)
            : null;
    }

    private string FindWords(int link)
    {
        return string.Join(' ', Reading.Layout.Texts.Where(text => text.Link == link).Select(text => text.Content));
    }

    /// <summary>Lists the keys and buttons that the player has now, in the order of the page for them.</summary>
    private TableBlock CreateKeysTable(ControlsKeeper keeper)
    {
        ControlsTexts texts = keeper.Screen.Texts;
        List<IReadOnlyList<IReadOnlyList<MarkdownText>>> rows = [[[], CreateCell(texts.Keyboard), CreateCell(texts.Mouse), CreateCell(texts.Gamepad)]];

        foreach (ChangeableAction action in keeper.Screen.Actions)
        {
            rows.Add([
                CreateCell(action.Text),
                CreateCell(DescribeControls(keeper.Controls, action.Action, ControlDevice.Keyboard)),
                CreateCell(DescribeControls(keeper.Controls, action.Action, ControlDevice.Mouse)),
                CreateCell(DescribeControls(keeper.Controls, action.Action, ControlDevice.Gamepad)),
            ]);
        }

        // A column in which every cell is empty, such as for the mouse, only takes room from the others.
        int[] columns = [.. Enumerable.Range(0, rows[0].Count).Where(column => rows.Skip(1).Any(row => row[column].Count > 0))];
        return new TableBlock(
            [.. columns.Select(_ => ColumnAlignment.None)],
            [.. rows.Select(row => (IReadOnlyList<IReadOnlyList<MarkdownText>>)[.. columns.Select(column => row[column])])],
            Line: 0);
    }

    private string DescribeControls(ChosenControls chosen, string action, ControlDevice device)
    {
        return string.Join(
            ", ", chosen.GetControls(action).Where(control => ChosenControls.FindDevice(control) == device).Select(control => chosen.Describe(control, Font.CanDraw)));
    }

    private static IReadOnlyList<MarkdownText> CreateCell(string words)
    {
        return words.Length == 0 ? [] : [new PlainText(words, 0)];
    }
}
