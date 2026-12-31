// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>The contents of <c>upgrade-look.json</c>: the page with the cards, the list of what she has, and her jars and bricks while playing.</summary>
internal sealed record UpgradeLookFile
{
    public const string FileName = "upgrade-look.json";

    public static DataFormat<UpgradeLookFile> Format { get; } = new(
        "upgrade-look", version: 1, "How upgrades, jars and bricks look.", GameJson.Default.UpgradeLookFile);

    [DataValue("The page on which she chooses an upgrade.")]
    public required CardsLook Cards { get; init; }

    [DataValue("The page that lists what she has, which opens from the pause.")]
    public required BelongingsLook Belongings { get; init; }

    [DataValue("Her jars and bricks at the edge of the picture while playing.")]
    public required SupplyLook Supply { get; init; }
}

/// <summary>How the page with the cards looks. Places are in the design of the menus.</summary>
internal sealed record CardsLook
{
    [DataValue("The line at the top after a fight.")]
    public required string Heading { get; init; }

    [DataValue("The line at the top at a chest.")]
    public required string HeadingOfChest { get; init; }

    [DataValue("The line below the cards.")]
    public required string Help { get; init; }

    [DataValue("What a card says about an upgrade that she has already. {count} is how often, and {most} how often she can.")]
    public required string Owned { get; init; }

    [DataValue("What a card says about an upgrade that she does not have.")]
    public required string New { get; init; }

    [DataValue("The height and the color of the lines at the top and below the cards.")]
    public required TextStyle Text { get; init; }

    [DataValue("The name on a card.")]
    public required TextStyle Name { get; init; }

    [DataValue("The sentence on a card.")]
    public required TextStyle Sentence { get; init; }

    [DataValue("The numbers on a card.")]
    public required TextStyle Numbers { get; init; }

    [DataValue("How far the line at the top is from the upper edge.", Minimum = 0, Maximum = 2000)]
    public required float HeadingTop { get; init; }

    [DataValue("How far the line below the cards is from the upper edge.", Minimum = 0, Maximum = 2000)]
    public required float HelpTop { get; init; }

    [DataValue("How wide and how high a card is.")]
    public required IReadOnlyList<float> CardSize { get; init; }

    [DataValue("How far the cards are from the upper edge.", Minimum = 0, Maximum = 2000)]
    public required float CardsTop { get; init; }

    [DataValue("How far two cards are apart.", Minimum = 0, Maximum = 500)]
    public required float Gap { get; init; }

    [DataValue("How far the selected card is raised.", Minimum = 0, Maximum = 200)]
    public required float Raised { get; init; }

    [DataValue("How high the dark field behind the picture is.", Minimum = 10, Maximum = 1000)]
    public required float PictureHeight { get; init; }

    [DataValue(
        "How long nothing can be chosen after the page opens, in seconds. Without it, somebody who still swings would choose by mistake.",
        Minimum = 0,
        Maximum = 5)]
    public required float SecondsUntilChosen { get; init; }

    [DataValue("The color over the room.")]
    public required Color Shade { get; init; }

    [DataValue("The color of a card.")]
    public required Color Card { get; init; }

    [DataValue("The color of its edge.")]
    public required Color Edge { get; init; }

    [DataValue("The color around the selected card.")]
    public required Color Selected { get; init; }

    [DataValue("The color behind the picture.")]
    public required Color BehindPicture { get; init; }

    [DataValue("The color behind the numbers.")]
    public required Color BehindNumbers { get; init; }

    [DataValue("The button that swaps the three upgrades. {swap} becomes its key.")]
    public required string Swap { get; init; }

    [DataValue("How far from the top the button that swaps is, in the design.")]
    public required float SwapTop { get; init; }

    [DataValue("The width and height of the button that swaps, in the design.")]
    public required IReadOnlyList<float> SwapSize { get; init; }

    [DataValue("The sound when another card is selected.", FileExtension = ".wav")]
    public required string SelectSound { get; init; }

    [DataValue("The sound when a card is chosen.", FileExtension = ".wav")]
    public required string ChooseSound { get; init; }
}

/// <summary>How the list of what she has looks. Places are in the design of the menus.</summary>
internal sealed record BelongingsLook
{
    [DataValue("The line at the top.")]
    public required string Heading { get; init; }

    [DataValue("The line below it. {tool}, {jar}, {jars}, {bricks} and {kept} become what she has now, and {kept} is how many bricks are at home.")]
    public required string Note { get; init; }

    [DataValue("What it says while she has no upgrades.")]
    public required string Nothing { get; init; }

    [DataValue("The line at the lower edge.")]
    public required string Help { get; init; }

    [DataValue("The names.")]
    public required TextStyle Name { get; init; }

    [DataValue("The numbers below the names.")]
    public required TextStyle Numbers { get; init; }

    [DataValue("How far the line at the top is from the upper edge.", Minimum = 0, Maximum = 2000)]
    public required float HeadingTop { get; init; }

    [DataValue("How far the line below it is from the upper edge.", Minimum = 0, Maximum = 2000)]
    public required float NoteTop { get; init; }

    [DataValue("How far the list is from the upper edge.", Minimum = 0, Maximum = 2000)]
    public required float ListTop { get; init; }

    [DataValue("How far the line at the lower edge is from the upper edge.", Minimum = 0, Maximum = 2000)]
    public required float HelpTop { get; init; }

    [DataValue("How many upgrades are beside each other.", Minimum = 1, Maximum = 6)]
    public required int Columns { get; init; }

    [DataValue("How wide and how high the place for one upgrade is.")]
    public required IReadOnlyList<float> PlaceSize { get; init; }
}

/// <summary>How her jars and bricks look while playing. Sizes are parts of the height of the picture.</summary>
internal sealed record SupplyLook
{
    [DataValue("How high the pictures are.", Minimum = 0.01, Maximum = 0.5)]
    public required float Height { get; init; }

    [DataValue("How far they are from the edges.", Minimum = 0, Maximum = 0.5)]
    public required float Margin { get; init; }

    [DataValue("The height of the numbers.", Minimum = 0.005, Maximum = 0.5)]
    public required float TextHeight { get; init; }

    [DataValue("The color of the numbers.")]
    public required Color TextColor { get; init; }

    [DataValue("The color by which a jar is multiplied when none is left.")]
    public required Color Empty { get; init; }

    [DataValue("The color behind them.")]
    public required Color Behind { get; init; }

    [DataValue("The picture of a brick.", FileExtension = ".png")]
    public required string Brick { get; init; }

    [DataValue("How high a brick is that lies on the ground, in tiles.", Minimum = 0.05, Maximum = 5)]
    public required float BrickTiles { get; init; }
}
