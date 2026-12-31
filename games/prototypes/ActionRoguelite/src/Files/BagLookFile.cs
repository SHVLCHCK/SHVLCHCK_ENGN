// 261231_code
// 261231_documentation
using System.Text.Json;
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Inventory;
using Shvlchck.Menus;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>Something that the player can do on the page with the bag, apart from carrying things from square to square.</summary>
[JsonConverter(typeof(DataEnumConverter<BagCommand>))]
internal enum BagCommand
{
    /// <summary>Puts something on, takes it off, or eats it.</summary>
    Use,

    /// <summary>Sends everything in a square from the bag into the chest, or back.</summary>
    Send,
    Halve,
    Sort,

    /// <summary>Lays it on the ground.</summary>
    PutDown,
    Close,
}

/// <summary>The contents of <c>bag-look.json</c>: the page with the bag, and what the game says about things.</summary>
internal sealed record BagLookFile
{
    public const string FileName = "bag-look.json";

    public static DataFormat<BagLookFile> Format { get; } = new(
        "bag-look", version: 1, "How the page with the bag looks, and what the game says about things.", GameJson.Default.BagLookFile);

    [DataValue(
        "Where everything is on the page. The game takes the one that fits best into the window, so there can be one for wide and one for narrow windows.")]
    public required IReadOnlyList<BagLayoutLook> Layouts { get; init; }

    [DataValue("The buttons, in the order in which they are on the page.")]
    public required IReadOnlyList<BagButton> Buttons { get; init; }

    [DataValue("The colors of the page.")]
    public required BagColors Colors { get; init; }

    [DataValue("The texts of the page.")]
    public required BagTexts Texts { get; init; }

    [DataValue(
        "What the page answers to a move that is not possible: nothingThere, samePlace, notAccepted, cannotChangePlaces, squareIsFull, noRoom, isNeeded, "
            + "tooFew and cannotBeSorted.")]
    public required IReadOnlyDictionary<string, string> Answers { get; init; }

    [DataValue(
        "What the game says while playing: took, bagIsFull, ate, noCake, notHungry, noOtherTool, noOtherJar and fightGoesOn. {thing} becomes what it is "
            + "about, {cakes} how many honey cakes are left, and {bag} the key for the bag.")]
    public required IReadOnlyDictionary<string, string> News { get; init; }

    [DataValue("How long one of these texts stays, in seconds.", Minimum = 0.5, Maximum = 20)]
    public required float NewsSeconds { get; init; }

    [DataValue("How far the mouse can move with the button down and still only click, as a share of the height of the picture.", Minimum = 0, Maximum = 0.2)]
    public required float ClickDistance { get; init; }

    [DataValue("How high things are that lie on the ground, in tiles.", Minimum = 0.1, Maximum = 5)]
    public required float TilesOnGround { get; init; }

    [DataValue("The sounds.")]
    public required BagSounds Sounds { get; init; }

    /// <summary>Gives the text for an answer.</summary>
    public string GetText(MoveAnswer answer)
    {
        return Answers[GetName(answer)];
    }

    /// <summary>Gives the text for a piece of news, with names in braces.</summary>
    public string GetText(CarryingNewsKind kind)
    {
        return News[GetName(kind)];
    }

    /// <summary>Reads the file, and checks that no text and no button is missing.</summary>
    /// <exception cref="ShvlchckException">Thrown when the file has a mistake.</exception>
    public static BagLookFile Load(GameData data)
    {
        BagLookFile file = data.Read(FileName, Format);
        string? missing =
            Enum.GetValues<MoveAnswer>().Where(answer => answer != MoveAnswer.Done).Select(GetName).FirstOrDefault(name => !file.Answers.ContainsKey(name)) is string answer
                ? $"'answers' needs '{answer}'."
            : Enum.GetValues<CarryingNewsKind>().Where(kind => kind != CarryingNewsKind.None).Select(GetName).FirstOrDefault(name => !file.News.ContainsKey(name)) is string news
                ? $"'news' needs '{news}'."
            : Enum.GetValues<BagCommand>().Any(command => file.Buttons.Count(button => button.Command == command) != 1)
                ? $"'buttons' needs exactly one for each of {string.Join(", ", Enum.GetValues<BagCommand>().Select(GetName))}, or somebody with only a mouse could not do it."
            : file.Layouts.Count == 0
                ? "'layouts' needs at least one."
            : null;
        return missing is null ? file : throw DataMistake.In(FileName, missing);
    }

    private static string GetName<T>(T value)
        where T : struct, Enum
    {
        return JsonNamingPolicy.CamelCase.ConvertName(value.ToString());
    }
}

/// <summary>Where everything is on the page. All places and sizes are parts of a design of this size, which is made as large as the window allows.</summary>
internal sealed record BagLayoutLook
{
    [DataValue("The width of the design.", Minimum = 100, Maximum = 4000)]
    public required float Width { get; init; }

    [DataValue("The height of the design.", Minimum = 100, Maximum = 4000)]
    public required float Height { get; init; }

    [DataValue("How large a square is.", Minimum = 10, Maximum = 400)]
    public required float SquareSize { get; init; }

    [DataValue("How far apart squares are.", Minimum = 0, Maximum = 200)]
    public required float Gap { get; init; }

    [DataValue("The squares of the bag.")]
    public required BagGridLook Bag { get; init; }

    [DataValue("The squares of the storage chest.")]
    public required BagGridLook Chest { get; init; }

    [DataValue("The squares of what she wears. With one column, their words are to the left of them, and otherwise above.")]
    public required BagGridLook Worn { get; init; }

    [DataValue("The box with everything about the chosen thing: left, top, width, height.")]
    public required IReadOnlyList<float> Hint { get; init; }

    [DataValue("The left end of the lines with her hearts and bricks, and their top.")]
    public required IReadOnlyList<float> Notes { get; init; }

    [DataValue("The middle and the top of the line that says what just happened.")]
    public required IReadOnlyList<float> Message { get; init; }

    [DataValue("The left upper corner of the first button.")]
    public required IReadOnlyList<float> Buttons { get; init; }

    [DataValue("The width and the height of a button.")]
    public required IReadOnlyList<float> ButtonSize { get; init; }

    [DataValue("How many buttons are beside each other.", Minimum = 1, Maximum = 10)]
    public required int ButtonColumns { get; init; }
}

/// <summary>Where the squares of one grid are.</summary>
internal sealed record BagGridLook
{
    [DataValue("The left edge of the first square.", Minimum = 0, Maximum = 4000)]
    public required float Left { get; init; }

    [DataValue("The upper edge of the first square.", Minimum = 0, Maximum = 4000)]
    public required float Top { get; init; }

    [DataValue("How many squares are beside each other.", Minimum = 1, Maximum = 40)]
    public required int Columns { get; init; }

    [DataValue("The space between two squares, or left out for the usual one.", Minimum = 0, Maximum = 400)]
    public float? Gap { get; init; }

    [DataValue("The word above it.")]
    public required string Heading { get; init; }
}

/// <summary>A button of the page.</summary>
internal sealed record BagButton
{
    [DataValue("What it does.")]
    public required BagCommand Command { get; init; }

    [DataValue("What is written on it. {bag-use} and the other actions of input.json become the key or button for them.")]
    public required string Text { get; init; }
}

/// <summary>The colors of the page.</summary>
internal sealed record BagColors
{
    [DataValue("What covers the room behind the page.")]
    public required Color Shade { get; init; }

    [DataValue("Behind the squares, the hint and the buttons.")]
    public required Color Panel { get; init; }

    [DataValue("The edges of the panels and squares.")]
    public required Color Edge { get; init; }

    [DataValue("A square.")]
    public required Color Square { get; init; }

    [DataValue("The frame around the chosen square.")]
    public required Color Chosen { get; init; }

    [DataValue("The frame around a square that accepts what is carried, below the mouse or the keys.")]
    public required Color Accepted { get; init; }

    [DataValue("What covers squares that do not accept what is carried, and the chest while it is shut.")]
    public required Color Closed { get; init; }

    [DataValue("The text of a line that gets better. It also begins with +.")]
    public required Color Better { get; init; }

    [DataValue("The text of a line that gets worse. It also begins with -.")]
    public required Color Worse { get; init; }

    [DataValue("Headings and the name of a thing.")]
    public required TextStyle Heading { get; init; }

    [DataValue("All other texts.")]
    public required TextStyle Text { get; init; }

    [DataValue("The words beside what she wears, the counts in the squares, and the buttons.")]
    public required TextStyle Small { get; init; }
}

/// <summary>The texts of the page.</summary>
internal sealed record BagTexts
{
    [DataValue("What is written over the chest while it is shut.")]
    public required string ChestIsShut { get; init; }

    [DataValue("What the page says when she wants to lay something down where there is no ground for it.")]
    public required string NotHere { get; init; }

    [DataValue("Her hearts and bricks. {hearts}, {most}, {bricks} and {kept} become numbers.")]
    public required string Notes { get; init; }

    [DataValue("The hint while nothing is chosen.")]
    public required string Nothing { get; init; }

    [DataValue("How to carry things, below the hint while nothing has happened yet.")]
    public required string Help { get; init; }

    [DataValue("Before the changes, when she wears something else in that place. {thing} is that.")]
    public required string InsteadOf { get; init; }

    [DataValue("Before the changes, when she wears nothing in that place.")]
    public required string InsteadOfNothing { get; init; }

    [DataValue("Before the changes, when she wears the thing.")]
    public required string IsWorn { get; init; }

    [DataValue("After putting something on the ground.")]
    public required string PutDown { get; init; }

    [DataValue("When somebody wants to use what can only be kept.")]
    public required string NoUse { get; init; }

    [DataValue("What a honey cake does. {hearts} becomes how many.")]
    public required string Cake { get; init; }

    [DataValue("Above a thing on the ground for which the bag has no room.")]
    public required string NoRoom { get; init; }

    [DataValue("A number of a tool or a jar: the damage of one hit.")]
    public required string Damage { get; init; }

    [DataValue("How often one swing hits.")]
    public required string Hits { get; init; }

    [DataValue("How far it reaches.")]
    public required string Reach { get; init; }

    [DataValue("How wide a swing is.")]
    public required string Width { get; init; }

    [DataValue("How long a swing takes.")]
    public required string Time { get; init; }

    [DataValue("How many things fly out of a jar.")]
    public required string Count { get; init; }

    [DataValue("How long what a jar leaves stays.")]
    public required string Stays { get; init; }
}

/// <summary>The sounds of things.</summary>
internal sealed record BagSounds
{
    [DataValue("Something goes into another square.", FileExtension = ".wav")]
    public required string Move { get; init; }

    [DataValue("Something is not possible, such as when the bag is full.", FileExtension = ".wav")]
    public required string Refuse { get; init; }

    [DataValue("She picks something up.", FileExtension = ".wav")]
    public required string Take { get; init; }

    [DataValue("She eats a honey cake.", FileExtension = ".wav")]
    public required string Eat { get; init; }
}
