// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>The colors of the page with the manual, for data files. It is a part of a <see cref="ManualScreen"/>.</summary>
public sealed record ManualColors
{
    /// <summary>Gets the color of bold words.</summary>
    [DataValue("Bold words. A game has only one font, so they stand out by their color.")]
    public required Color Bold { get; init; }

    /// <summary>Gets the color of code.</summary>
    [DataValue("Code, such as the name of a file.")]
    public required Color Code { get; init; }

    /// <summary>Gets what is behind code that has lines of its own.</summary>
    [DataValue("What is behind code that has lines of its own.")]
    public required Color CodeBack { get; init; }

    /// <summary>Gets the color of links.</summary>
    [DataValue("Links, which also have a line below them. A selected one has the colors of a selected line in a menu.")]
    public required Color Link { get; init; }

    /// <summary>Gets the color of the headings of a table.</summary>
    [DataValue("The headings of a table.")]
    public required Color Label { get; init; }

    /// <summary>Gets the color of lines between the rows of a table, and beside a quote.</summary>
    [DataValue("Lines between the rows of a table and across the page, and the bar beside a quote.")]
    public required Color Line { get; init; }
}

/// <summary>What the page with the manual says, for data files. It is a part of a <see cref="ManualScreen"/>.</summary>
public sealed record ManualTexts
{
    /// <summary>Gets the text of the button that goes back.</summary>
    [DataValue("The button that goes back: to where the last link was, to the list of pages, or out of the manual.")]
    public required string Back { get; init; }

    /// <summary>Gets the text of the button for the page before.</summary>
    [DataValue("The button for the page before. The key for left does the same, so an arrow such as < helps players.")]
    public required string Previous { get; init; }

    /// <summary>Gets the text of the button for the next page.</summary>
    [DataValue("The button for the next page. The key for right does the same, so an arrow such as > helps players.")]
    public required string Next { get; init; }

    /// <summary>Gets the text of the button for the list of pages.</summary>
    [DataValue("The button for the list of all pages.")]
    public required string Contents { get; init; }

    /// <summary>Gets what stands above the table with the player's own keys.</summary>
    [DataValue("What stands above the table with the keys and buttons that the player has now.")]
    public required string YourKeys { get; init; }

    /// <summary>Gets the question before an address on the web is opened.</summary>
    [DataValue("The question before a page on the web is opened. The address stands below it.")]
    public required string WebQuestion { get; init; }

    /// <summary>Gets the answer that opens it.</summary>
    [DataValue("The answer that opens the page on the web.")]
    public required string OpenWeb { get; init; }

    /// <summary>Gets the answer that does not.</summary>
    [DataValue("The answer that stays in the manual.")]
    public required string Stay { get; init; }
}

/// <summary>The page on which players read the manual: the contents of <c>manual-page.json</c>.</summary>
/// <remarks>
/// Give it to a <see cref="ManualMenu"/>. The shade and the colors of what is selected come from the <see cref="MenuStyle"/>, and all places
/// are in its unit. Its schema is <c>schemas/manual-page.schema.json</c>.
/// </remarks>
public sealed record ManualScreen
{
    /// <summary>The name of the file in the game's data folder.</summary>
    public const string FileName = "manual-page.json";

    /// <summary>Gets the format of the file.</summary>
    public static DataFormat<ManualScreen> Format { get; } = new(
        "manual-page", version: 1, "The page on which players read the manual.", MenusJson.Default.ManualScreen);

    /// <summary>Gets the heading of the list of all pages.</summary>
    [DataValue("The heading of the list of all pages, such as \"How to play\".")]
    public required string Heading { get; init; }

    /// <summary>Gets the name of the font's JSON file.</summary>
    [DataValue("The font of the page. The one of the menus fits, when it has every character of the manual.", FileExtension = ".json")]
    public required string Font { get; init; }

    /// <summary>Gets where the left side of the text is.</summary>
    [DataValue("Where the left side of the text is.", Minimum = 0, Maximum = 10000)]
    public required float Left { get; init; }

    /// <summary>Gets where the top of the text is.</summary>
    [DataValue("Where the top of the text is.", Minimum = 0, Maximum = 10000)]
    public required float Top { get; init; }

    /// <summary>Gets the width of the text.</summary>
    [DataValue("The width of the text. The bar that shows how far it is scrolled is to the right of it.", Minimum = 100, Maximum = 10000)]
    public required float Width { get; init; }

    /// <summary>Gets how much of the page shows at once.</summary>
    [DataValue("The height of what shows at once. A longer page scrolls.", Minimum = 100, Maximum = 10000)]
    public required float Height { get; init; }

    /// <summary>Gets where the top of the buttons is.</summary>
    [DataValue("Where the top of the buttons is, which stand beside each other.", Minimum = 0, Maximum = 10000)]
    public required float ButtonsTop { get; init; }

    /// <summary>Gets the height of the buttons.</summary>
    [DataValue("The height of the buttons.", Minimum = 1, Maximum = 1000)]
    public required float ButtonsHeight { get; init; }

    /// <summary>Gets the look of the title of a page.</summary>
    [DataValue("The title of a page. It has the same size for every text size of the player, so make it one and a half times as large as 'text'.")]
    public required TextStyle Title { get; init; }

    /// <summary>Gets the look of a smaller heading.</summary>
    [DataValue("A smaller heading inside a page.")]
    public required TextStyle SmallHeading { get; init; }

    /// <summary>Gets the look of the text.</summary>
    [DataValue("The text, for the text size \"normal\".")]
    public required TextStyle Text { get; init; }

    /// <summary>Gets the colors of everything else.</summary>
    [DataValue("The colors of everything else.")]
    public required ManualColors Colors { get; init; }

    /// <summary>Gets the name of the heading below which the player's own keys are, or null for "controls".</summary>
    [DataValue(
        "The heading below which the page shows the keys and buttons that the player has now, in lowercase and with hyphens, as a link names "
            + "it. \"controls\" if it is left out. In a manual without such a heading, they are on its first page.")]
    public string? KeysHeading { get; init; }

    /// <summary>Gets the texts of the buttons and of the question.</summary>
    [DataValue("The texts of the buttons and of the question.")]
    public required ManualTexts Texts { get; init; }
}
