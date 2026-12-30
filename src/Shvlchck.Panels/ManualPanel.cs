// 261229_code
// 261229_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Manuals;

namespace Shvlchck.Panels;

/// <summary>The words around the manual. Each one is English until the program gives another one.</summary>
public sealed record ManualPanelTexts
{
    /// <summary>Gets the heading of the list of all pages.</summary>
    public string Heading { get; init; } = "Manual";

    /// <summary>Gets the button that goes back, and in the end out of the manual.</summary>
    public string Back { get; init; } = "Back";

    /// <summary>Gets the button for the list of all pages.</summary>
    public string Contents { get; init; } = "All pages";

    /// <summary>Gets the button for the page before.</summary>
    public string Previous { get; init; } = "< Previous";

    /// <summary>Gets the button for the next page.</summary>
    public string Next { get; init; } = "Next >";

    /// <summary>Gets the question before an address on the web is opened.</summary>
    public string WebQuestion { get; init; } = "Open this page in your browser?";

    /// <summary>Gets the answer that opens it.</summary>
    public string OpenWeb { get; init; } = "Open it";

    /// <summary>Gets the answer that does not.</summary>
    public string Stay { get; init; } = "Stay here";
}

/// <summary>What the player did in the manual during one step.</summary>
/// <param name="IsLeaving">Whether the player wants to leave the manual. The program then shows what was there before.</param>
/// <param name="AddressToOpen">
/// The page on the web that the player wants to see, and null in every other step. The player was asked already. Give it to
/// <c>GameWindow.ShowWebPage</c>.
/// </param>
public readonly record struct ManualPanelResponse(bool IsLeaving, string? AddressToOpen);

/// <summary>The manual of a program such as an editor. <see cref="ToolScreen.Manual"/> shows it and lets the player use it.</summary>
/// <remarks>The game uses <c>ManualMenu</c> of <c>Shvlchck.Menus</c> instead, which looks like its menus and works with a gamepad.</remarks>
public sealed class ManualPanel : IDisposable
{
    private readonly GameManual manual;
    private (ToolLook Look, float Width, float Height)? fitted;
    private ManualGoal? goal;
    private (int Page, string Text) numbers = (0, "");

    /// <summary>Creates the panel. It shows the list of all pages.</summary>
    /// <param name="manual">The manual, which <see cref="GameManual.Open"/> reads.</param>
    /// <param name="graphics">The graphics card, which gets the pictures of the page that shows.</param>
    /// <param name="texts">The words around the manual, or null for the English ones.</param>
    public ManualPanel(GameManual manual, GraphicsDevice graphics, ManualPanelTexts? texts = null)
    {
        ArgumentNullException.ThrowIfNull(manual);
        ArgumentNullException.ThrowIfNull(graphics);
        this.manual = manual;
        Texts = texts ?? new ManualPanelTexts();
        Pictures = new ManualPictures(manual, graphics);
    }

    /// <summary>Gets the title of the page that shows, or null before the panel was on the screen.</summary>
    public string? PageTitle => Reading?.Title;

    /// <summary>Gets the words of the selected link, or null when none is selected.</summary>
    public string? SelectedLink => Reading is { SelectedLink: >= 0 } reading ? FindWords(reading, reading.SelectedLink) : null;

    /// <summary>Gets the address on the web that the page asks about now, or null.</summary>
    public string? AskedAddress => Reading?.AskedAddress;

    internal ManualPanelTexts Texts { get; }

    internal ManualPictures Pictures { get; }

    internal Scroller Scroller { get; } = new();

    /// <summary>Null until the first step in which the panel is on the screen, because only then is its size known.</summary>
    internal ManualReading? Reading { get; private set; }

    /// <summary>Whether the page has to get the keyboard, because it was just opened.</summary>
    internal bool WantsKeyboard { get; set; } = true;

    /// <summary>Where the mouse was in the step before. A page that scrolls below a still mouse selects nothing.</summary>
    internal Vector2 LastMouse { get; set; }

    /// <summary>The numbers of the page that shows, which are written only once.</summary>
    internal string PageNumbers
    {
        get
        {
            (int page, int count) = Reading is ManualReading reading ? (reading.Page + 1, reading.PageCount) : (0, 0);

            if (numbers.Page != page)
            {
                numbers = (page, page == 0 ? "" : string.Create(CultureInfo.InvariantCulture, $"{page} / {count}"));
            }

            return numbers.Text;
        }
    }

    /// <summary>Frees the pictures.</summary>
    public void Dispose()
    {
        Pictures.Dispose();
    }

    /// <summary>Opens the manual anew, such as with F1. It gets the keyboard in the next step.</summary>
    /// <param name="page">
    /// The page, as a link would name it from <c>README.md</c>, such as "#tips" or "Keys.md#mouse". Without it, the list of all pages shows.
    /// </param>
    /// <exception cref="ArgumentException">Thrown when the manual does not have the page.</exception>
    public void Open(string? page = null)
    {
        goal = page is null ? null : manual.FindPage(page) ?? throw new ArgumentException($"The manual has no page '{page}'.", nameof(page));
        Reading?.Open(goal);
        WantsKeyboard = true;
    }

    /// <summary>Adds what the player sees to what a program reports about itself.</summary>
    /// <param name="state">What the program adds the rest to.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Add("manualPage", PageTitle);
        state.Add("selectedLink", SelectedLink);
        state.Add("askedAddress", AskedAddress);
    }

    /// <summary>Lays the page out for the room that it has now. This costs something only when the room or the letters changed.</summary>
    internal ManualReading Fit(ToolLook look, float width, float height)
    {
        if (Reading is null || fitted != (look, width, height))
        {
            fitted = (look, width, height);
            ReadingLook readingLook = CreateReadingLook(look, width, height);

            if (Reading is null)
            {
                Reading = new ManualReading(manual, new ReadingTexts(Texts.Heading, Texts.WebQuestion, Texts.OpenWeb, Texts.Stay), readingLook);
                Reading.Open(goal);
            }
            else
            {
                Reading.SetLook(readingLook);
            }
        }

        return Reading;
    }

    /// <summary>Finds the middle of a link that shows now, in pixels from the corner of the page, for tests.</summary>
    internal Vector2 FindLink(string words)
    {
        ManualReading reading = Reading!;

        for (int link = 0; link < reading.Layout.Links.Length; link++)
        {
            if (FindWords(reading, link) == words)
            {
                PageArea area = reading.Layout.Links[link].Areas[0];
                return new Vector2(area.Left + (area.Width / 2f), area.Top + (area.Height / 2f) - reading.ShownScroll);
            }
        }

        throw new ArgumentException($"The page \"{PageTitle}\" has no link \"{words}\".", nameof(words));
    }

    /// <summary>It is not a part of <see cref="Fit"/>, because the function in it makes garbage even in a step that changes nothing.</summary>
    private ReadingLook CreateReadingLook(ToolLook look, float width, float height)
    {
        return new ReadingLook(new PanelLetters(look), (file, picture) => Measure(file, picture, look.Scale), width, height);
    }

    private (float Width, float Height) Measure(ManualPage file, PictureText picture, float scale)
    {
        (float width, float height) = Pictures.Measure(file, picture);
        return (width * scale, height * scale);
    }

    private static string FindWords(ManualReading reading, int link)
    {
        return string.Join(' ', reading.Layout.Texts.Where(text => text.Link == link).Select(text => text.Content));
    }
}
