// 270101_code
// 261231_documentation
using System.Text.Json;
using Shvlchck.Core;
using Shvlchck.Inventory;
using Shvlchck.Menus;

namespace Shvlchck.InventoryViews;

/// <summary>The contents of a file such as <c>bag-page.json</c>: how an <see cref="InventoryPage"/> looks, and what it says.</summary>
public sealed record InventoryLookFile
{
    /// <summary>Gets the format. Read the file with <see cref="Load"/>, which finds more mistakes.</summary>
    public static DataFormat<InventoryLookFile> Format { get; } = new(
        "inventory-look", version: 1, "How a page with grids of things looks, such as a bag and a chest, and what it says.",
        InventoryViewsJson.Default.InventoryLookFile);

    /// <summary>Gets where everything is. The page takes the one that can be drawn largest.</summary>
    [DataValue(
        "Where everything is on the page. The page takes the one that fits best into the window, so there can be one for wide and one for narrow windows.")]
    public required IReadOnlyList<InventoryLayoutLook> Layouts { get; init; }

    /// <summary>Gets the buttons, in the order in which they are on the page.</summary>
    [DataValue("The buttons, in the order in which they are on the page. Somebody with only a mouse can do no more than these.")]
    public required IReadOnlyList<InventoryButton> Buttons { get; init; }

    /// <summary>Gets the colors and texts.</summary>
    [DataValue("The colors of the page, and how large its texts are.")]
    public required InventoryColors Colors { get; init; }

    /// <summary>Gets what the hint says while nothing is chosen.</summary>
    [DataValue("The hint while nothing is chosen.")]
    public required string Nothing { get; init; }

    /// <summary>Gets how to carry things.</summary>
    [DataValue("How to carry things, below the squares while nothing has happened yet. {menu-select} and other actions of input.json become their keys.")]
    public required string Help { get; init; }

    /// <summary>Gets what is written over a grid that is not open, by the name of the grid.</summary>
    [DataValue("What is written over a grid while it is not open, by its name, such as 'chest'. Leave it out when all grids are always open.")]
    public IReadOnlyDictionary<string, string>? Closed { get; init; }

    /// <summary>Gets what the page says when a move is not possible, by the name of the <see cref="MoveAnswer"/>.</summary>
    [DataValue(
        "What the page says when a move is not possible: nothingThere, samePlace, notAccepted, cannotChangePlaces, squareIsFull, noRoom, isNeeded, tooFew, "
            + "cannotBeSorted and notAllowed.")]
    public required IReadOnlyDictionary<string, string> Answers { get; init; }

    /// <summary>Gets how far the mouse can move during a click, as a share of the height of the picture.</summary>
    [DataValue("How far the mouse can move with the button down and still only click, as a share of the height of the picture.", Minimum = 0, Maximum = 0.2)]
    public required float ClickDistance { get; init; }

    /// <summary>Reads the file and finds the mistakes that no schema can find, such as squares on top of each other.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>bag-page.json</c>.</param>
    /// <param name="grids">The grids that the page can show, such as <see cref="ThingGrids.Grids"/>.</param>
    /// <returns>The look.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns.
    /// </exception>
    public static InventoryLookFile Load(GameData data, string fileName, IReadOnlyList<ThingGridRule> grids)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(grids);
        return data.ReadChecked(() =>
        {
            InventoryLookFile file = data.Read(fileName, Format);
            string[] mistakes = [.. InventoryLookCheck.FindMistakes(file, grids, data.ReadBytes(fileName)).Select(mistake => $"{fileName}, {mistake}")];

            return mistakes.Length == 0
                ? file
                : throw new ShvlchckException(InventoryViewsErrorCodes.WrongLook, string.Join(Environment.NewLine, mistakes));
        });
    }

    /// <summary>Gives the text for a move that is not possible.</summary>
    /// <param name="answer">Any answer but <see cref="MoveAnswer.Done"/>.</param>
    /// <returns>The text.</returns>
    public string GetText(MoveAnswer answer)
    {
        return Answers[GetName(answer)];
    }

    internal static string GetName(MoveAnswer answer)
    {
        return JsonNamingPolicy.CamelCase.ConvertName(answer.ToString());
    }
}

/// <summary>Where everything is on the page. All places and sizes are parts of a design, which is made as large as the window allows.</summary>
public sealed record InventoryLayoutLook
{
    /// <summary>Gets the width of the design.</summary>
    [DataValue("The width of the design.", Minimum = 100, Maximum = 4000)]
    public required float Width { get; init; }

    /// <summary>Gets the height of the design.</summary>
    [DataValue("The height of the design.", Minimum = 100, Maximum = 4000)]
    public required float Height { get; init; }

    /// <summary>Gets how large a square is.</summary>
    [DataValue("How large a square is.", Minimum = 10, Maximum = 400)]
    public required float SquareSize { get; init; }

    /// <summary>Gets how far apart squares and buttons are.</summary>
    [DataValue("How far apart squares and buttons are.", Minimum = 0, Maximum = 200)]
    public required float Gap { get; init; }

    /// <summary>Gets where the squares of each grid are, by its name.</summary>
    [DataValue("Where the squares of each grid are, by its name, such as 'bag'. A grid that is not here does not show.")]
    public required IReadOnlyDictionary<string, InventoryGridLook> Grids { get; init; }

    /// <summary>Gets the box with everything about the chosen thing: left, top, width and height.</summary>
    [DataValue("The box with everything about the chosen thing: left, top, width, height.")]
    public required IReadOnlyList<float> Hint { get; init; }

    /// <summary>Gets the left end and the top of the notes of the game, or null when it has none.</summary>
    [DataValue("The left end and the top of what the game writes there, such as how many coins somebody has. Leave it out for nothing.")]
    public IReadOnlyList<float>? Notes { get; init; }

    /// <summary>Gets the middle and the top of the line that says what just happened.</summary>
    [DataValue("The middle and the top of the line that says what just happened.")]
    public required IReadOnlyList<float> Message { get; init; }

    /// <summary>Gets the left upper corner of the first button.</summary>
    [DataValue("The left upper corner of the first button.")]
    public required IReadOnlyList<float> Buttons { get; init; }

    /// <summary>Gets the width and the height of a button.</summary>
    [DataValue("The width and the height of a button.")]
    public required IReadOnlyList<float> ButtonSize { get; init; }

    /// <summary>Gets how many buttons are beside each other.</summary>
    [DataValue("How many buttons are beside each other.", Minimum = 1, Maximum = 10)]
    public required int ButtonColumns { get; init; }
}

/// <summary>Where the squares of one grid are.</summary>
public sealed record InventoryGridLook
{
    /// <summary>Gets the left edge of the first square.</summary>
    [DataValue("The left edge of the first square.", Minimum = 0, Maximum = 4000)]
    public required float Left { get; init; }

    /// <summary>Gets the upper edge of the first square.</summary>
    [DataValue("The upper edge of the first square.", Minimum = 0, Maximum = 4000)]
    public required float Top { get; init; }

    /// <summary>Gets how many squares are beside each other. With one, the words of the places are to the left of them, and otherwise above.</summary>
    [DataValue("How many squares are beside each other. With one, the words of the places are to the left of them, and otherwise above.", Minimum = 1, Maximum = 40)]
    public required int Columns { get; init; }

    /// <summary>Gets the space between two squares, or null for the usual one.</summary>
    [DataValue("The space between two squares, or left out for the usual one.", Minimum = 0, Maximum = 400)]
    public float? Gap { get; init; }

    /// <summary>Gets the word above it.</summary>
    [DataValue("The word above it. It can be empty.")]
    public required string Heading { get; init; }
}

/// <summary>A button of the page.</summary>
public sealed record InventoryButton
{
    /// <summary>Gets what it does.</summary>
    [DataValue("What it does.")]
    public required InventoryCommand Command { get; init; }

    /// <summary>Gets what is written on it.</summary>
    [DataValue("What is written on it. {bag-use} and other actions of input.json become the key or button for them.")]
    public required string Text { get; init; }
}

/// <summary>The colors of the page, and how large its texts are.</summary>
public sealed record InventoryColors
{
    /// <summary>Gets what covers the game behind the page.</summary>
    [DataValue("What covers the game behind the page.")]
    public required Color Shade { get; init; }

    /// <summary>Gets the color behind the squares, the hint and the buttons.</summary>
    [DataValue("Behind the squares, the hint and the buttons.")]
    public required Color Panel { get; init; }

    /// <summary>Gets the edges of the panels and squares.</summary>
    [DataValue("The edges of the panels and squares.")]
    public required Color Edge { get; init; }

    /// <summary>Gets the color of a square.</summary>
    [DataValue("A square.")]
    public required Color Square { get; init; }

    /// <summary>Gets the frame around the chosen square.</summary>
    [DataValue("The frame around the chosen square.")]
    public required Color Chosen { get; init; }

    /// <summary>Gets the frame around a square that accepts what is carried.</summary>
    [DataValue("The frame around a square that accepts what is carried, below the mouse or the keys.")]
    public required Color Accepted { get; init; }

    /// <summary>Gets what covers squares that do not accept what is carried, and grids that are not open.</summary>
    [DataValue("What covers squares that do not accept what is carried, and grids that are not open.")]
    public required Color Closed { get; init; }

    /// <summary>Gets the text of a line that gets better.</summary>
    [DataValue("The text of a line that gets better. Begin such a line with +, so that nobody needs the color.")]
    public required Color Better { get; init; }

    /// <summary>Gets the text of a line that gets worse, and the frame around a square that does not accept what is carried.</summary>
    [DataValue("The text of a line that gets worse, and the frame around a square that does not accept what is carried.")]
    public required Color Worse { get; init; }

    /// <summary>Gets the style of headings and names.</summary>
    [DataValue("Headings and the name of a thing.")]
    public required TextStyle Heading { get; init; }

    /// <summary>Gets the style of all other texts.</summary>
    [DataValue("All other texts.")]
    public required TextStyle Text { get; init; }

    /// <summary>Gets the style of small texts.</summary>
    [DataValue("The words beside places for certain things, the counts in the squares, the lines of a hint, and the buttons.")]
    public required TextStyle Small { get; init; }
}
