// 270102_code
// 270102_documentation
using System.Numerics;
using System.Text.Json.Serialization;
using Shvlchck.CardMatches;
using Shvlchck.CardViews;
using Shvlchck.Core;
using Shvlchck.Dragging;
using Shvlchck.Graphics;

namespace Shvlchck.CardTables;

/// <summary>The contents of a file that says where everything lies on the table of a card match, how it looks and moves, and what it says.</summary>
/// <remarks>
/// The format is <c>schemas/card-table.schema.json</c>. The middle of the table is 0, 0, X goes to the right, and Z goes toward the player. All
/// lengths are in units, and a card is usually 1 wide. The player is side 0 of the match, and the other side is side 1.
/// </remarks>
public sealed record CardTableFile
{
    /// <summary>Gets the format, for reading the file and making its schema.</summary>
    public static DataFormat<CardTableFile> Format { get; } = new(
        "card-table",
        version: 1,
        "The table of a card match: where everything lies, how it looks and moves, and what it says.",
        CardTablesJson.Default.CardTableFile);

    /// <summary>Gets how much of the table one sees from top to bottom.</summary>
    [DataValue("How much of the table one sees from top to bottom, in units.", Minimum = 1, Maximum = 100)]
    public required float ViewHeight { get; init; }

    /// <summary>Gets how much of the table one sees at least from left to right.</summary>
    [DataValue("How much of the table one sees at least from left to right, also in a narrow window.", Minimum = 1, Maximum = 100)]
    public required float ViewWidth { get; init; }

    /// <summary>Gets how wide the view opens.</summary>
    [DataValue("How wide the view opens, in degrees. More makes tilted cards look deeper.", Minimum = 5, Maximum = 90)]
    public required float ViewDegrees { get; init; }

    /// <summary>Gets how far the camera leans.</summary>
    [DataValue("How far the camera leans, in degrees. 0 looks straight down.", Minimum = 0, Maximum = 60)]
    public required float LeanDegrees { get; init; }

    /// <summary>Gets how large a card is.</summary>
    [DataValue("How large a card is.")]
    public required CardSize CardSize { get; init; }

    /// <summary>Gets how cards move.</summary>
    [DataValue("How cards move.")]
    public required CardMovementSettings Motion { get; init; }

    /// <summary>Gets how dragging feels.</summary>
    [DataValue("How dragging feels.")]
    public required DragSettings Dragging { get; init; }

    /// <summary>Gets where the cards of the player lie.</summary>
    [DataValue("Where the cards of the player lie.")]
    public required TableSide Own { get; init; }

    /// <summary>Gets where the cards of the other side lie.</summary>
    [DataValue("Where the cards of the other side lie.")]
    public required TableSide Other { get; init; }

    /// <summary>Gets where the numbers of the player are.</summary>
    [DataValue("Where the life, the shards and the number of cards of the player are.")]
    public required TableBar OwnBar { get; init; }

    /// <summary>Gets where the numbers of the other side are.</summary>
    [DataValue("Where the life, the shards and the number of cards of the other side are.")]
    public required TableBar OtherBar { get; init; }

    /// <summary>Gets the plates and stones of the table. The first one is the table itself.</summary>
    [DataValue("The plates and stones of the table, from the lowest to the highest. The first one is the table itself.")]
    public required IReadOnlyList<TableStone> Stones { get; init; }

    /// <summary>Gets the looks of everything that is no card.</summary>
    [DataValue("The looks of the stones, buttons and gems, by their names. The table needs some of them, and you can add others.")]
    public required IReadOnlyDictionary<string, ReliefLook> Looks { get; init; }

    /// <summary>Gets the colors of everything that is no card.</summary>
    [DataValue("The colors of the stones, buttons and texts, by their names. Each group of cards needs one too, for its shards.")]
    public required IReadOnlyDictionary<string, Color> Colors { get; init; }

    /// <summary>Gets the name of the color of a shard without a group, or null when every card has one.</summary>
    [DataValue("The name of the color of a shard that belongs to no group. Leave it out when every card has a group, or when the rules have no shards.")]
    public string? ColorWithoutGroup { get; init; }

    /// <summary>Gets where the buttons for the whole turn are.</summary>
    [DataValue("Where the buttons for the whole turn are, the most important one first. There are at least two.")]
    public required IReadOnlyList<TableArea> TurnButtons { get; init; }

    /// <summary>Gets the first button of the small menu beside a card.</summary>
    [DataValue("The first button of the small menu beside a card. Its place is how far it is from the card.")]
    public required TableArea CardButton { get; init; }

    /// <summary>Gets where the message is that says what to do now.</summary>
    [DataValue("Where the message is that says what to do now.")]
    public required TableArea Message { get; init; }

    /// <summary>Gets where it says who has won.</summary>
    [DataValue("Where it says who has won.")]
    public required TableArea EndMessage { get; init; }

    /// <summary>Gets how far from the middle of a card the lines to it end.</summary>
    [DataValue("How far from the middle of a card the lines to it end, such as from a blocker to its attacker, in units.", Minimum = 0, Maximum = 5)]
    public required float LineGap { get; init; }

    /// <summary>Gets where the last things that happened are written.</summary>
    [DataValue("Where the last things that happened are written.")]
    public required TableArea Log { get; init; }

    /// <summary>Gets how many of them there are.</summary>
    [DataValue("How many lines of them there are.", Minimum = 1, Maximum = 20)]
    public required int LogLines { get; init; }

    /// <summary>Gets where the large card is.</summary>
    [DataValue("Where the large card is when the player points at a card on the left. It is on the other side for a card on the right.")]
    public required TableArea Reading { get; init; }

    /// <summary>Gets how long the player points at a card before it is shown large.</summary>
    [DataValue("How long the player points at a card before it is shown large, in seconds.", Minimum = 0, Maximum = 5)]
    public required float ReadingSeconds { get; init; }

    /// <summary>Gets where the title of the page with a graveyard is.</summary>
    [DataValue("The title of the page with the cards of a graveyard.")]
    public required TableArea GraveyardTitle { get; init; }

    /// <summary>Gets the page with the cards of a graveyard.</summary>
    [DataValue("The page with the cards of a graveyard.")]
    public required TableCardPage GraveyardPage { get; init; }

    /// <summary>Gets how far a card tilts toward the mouse.</summary>
    [DataValue("How far a card at which the player points tilts toward the mouse at most, in degrees.", Minimum = 0, Maximum = 45)]
    public required float TiltDegrees { get; init; }

    /// <summary>Gets how high the light is above the mouse.</summary>
    [DataValue("How high the light is above the mouse, in units.", Minimum = 0.1, Maximum = 20)]
    public required float LightHeight { get; init; }

    /// <summary>Gets how far a card that was chosen for the attack comes forward.</summary>
    [DataValue("How far a card that was chosen for the attack comes forward, in units.", Minimum = 0, Maximum = 2)]
    public required float AttackStep { get; init; }

    /// <summary>Gets how far an exhausted card is turned.</summary>
    [DataValue("How far an exhausted card is turned, in degrees.", Minimum = 0, Maximum = 90)]
    public required float TiredDegrees { get; init; }

    /// <summary>Gets how long the other side waits before each choice.</summary>
    [DataValue("How long the other side waits before each choice, in seconds.", Minimum = 0, Maximum = 10)]
    public required float OtherPause { get; init; }

    /// <summary>Gets how long a card that the other side played is shown large.</summary>
    [DataValue("How long a card that the other side played is shown large, in seconds.", Minimum = 0, Maximum = 10)]
    public required float ShowSeconds { get; init; }

    /// <summary>Gets how long everything waits after the other side played a card.</summary>
    [DataValue("How long everything waits after the other side played a card, before the card does something, in seconds. So one can read it.", Minimum = 0, Maximum = 10)]
    public required float EffectPause { get; init; }

    /// <summary>Gets when the music changes, or null when it never does.</summary>
    [DataValue("When the music of a match changes. Leave it out for a game without music, or with the same music all the time.")]
    public TableMusicLimits? Music { get; init; }

    /// <summary>Gets what the table says while nobody presses anything.</summary>
    [DataValue("What the table says.")]
    public required TableTexts Texts { get; init; }

    /// <summary>Gets what the buttons say, by the names of <see cref="TableButtonNames"/>.</summary>
    [DataValue(
        "What the buttons say, by their names. {attackers}, {blockers}, {cost} and {ability} are filled in where they make sense. Without 'leave', there "
            + "is no button that leaves the table after a match.")]
    public required IReadOnlyDictionary<string, string> Buttons { get; init; }

    /// <summary>Gets why something is not possible now, by the names of <see cref="MatchRefusal"/>.</summary>
    [DataValue("Why something is not possible now, by the names of MatchRefusal, such as notNow.")]
    public required IReadOnlyDictionary<string, string> Refusals { get; init; }

    /// <summary>Gets what is written when something happens, by the names of <see cref="MatchEventKind"/>.</summary>
    [DataValue(
        "What is written when something happens, by the names of MatchEventKind, such as cardPlayed. Events that are not here are not written. {card}, "
            + "{target}, {other} and {amount} are filled in.")]
    public required IReadOnlyDictionary<string, TableEventText> Events { get; init; }

    /// <summary>Gets why a match ended, by the names of <see cref="MatchEnd"/>.</summary>
    [DataValue("Why a match ended, by the names of MatchEnd, such as noLife. It is about the side that lost.")]
    public required IReadOnlyDictionary<string, TableEventText> Ends { get; init; }

    /// <summary>Reads the file, and finds everything that cannot work with the cards of a game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="catalog">The cards and the rules.</param>
    /// <param name="fileName">The file, such as <c>card-table.json</c>.</param>
    /// <returns>The table.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has mistakes, such as a kind of card without a row. The message lists all of them with their lines and
    /// columns.
    /// </exception>
    public static CardTableFile Load(GameData data, CardCatalog catalog, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(catalog);
        return data.ReadChecked(() =>
        {
            CardTableFile file = data.Read(fileName, Format);
            CardTableCheck.Check(data, catalog, fileName);
            return file;
        });
    }

    /// <summary>Makes the camera above the lying table. It finds what is below the mouse.</summary>
    /// <returns>The camera.</returns>
    public Camera CreateCamera()
    {
        return new Camera
        {
            View = CameraView.Perspective,
            FieldOfView = float.DegreesToRadians(ViewDegrees),
            ViewHeight = ViewHeight,
            MinimumViewWidth = ViewWidth,
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -float.DegreesToRadians(90f - LeanDegrees)),
        };
    }

    /// <summary>Makes the camera for drawing. It sees the same as the other one, but on a table that stands upright, as effects need it.</summary>
    internal Camera CreateDrawnCamera()
    {
        Camera above = CreateCamera();
        above.Rotation = new Pose(above.Target, above.Rotation, 1f).StandUp().Rotation;
        return above;
    }

    internal TableSide GetSide(int side)
    {
        return side == CardMatchTable.OwnSide ? Own : Other;
    }

    internal TableBar GetBar(int side)
    {
        return side == CardMatchTable.OwnSide ? OwnBar : OtherBar;
    }
}

/// <summary>A rectangle on the table.</summary>
public readonly record struct TableArea
{
    /// <summary>Gets how far its middle is to the right.</summary>
    [DataValue("How far its middle is to the right of the middle of the table, in units.", Minimum = -100, Maximum = 100)]
    public required float X { get; init; }

    /// <summary>Gets how far its middle is toward the player.</summary>
    [DataValue("How far its middle is toward the player, in units.", Minimum = -100, Maximum = 100)]
    public required float Z { get; init; }

    /// <summary>Gets how wide it is.</summary>
    [DataValue("How wide it is, in units.", Minimum = 0.01, Maximum = 100)]
    public required float Width { get; init; }

    /// <summary>Gets how high it is.</summary>
    [DataValue("How high it is, in units.", Minimum = 0.01, Maximum = 100)]
    public required float Height { get; init; }

    /// <summary>Gets its middle on the lying table.</summary>
    internal Vector3 Middle => new(X, 0f, Z);

    /// <summary>Says whether a place is inside. How high it is does not matter.</summary>
    /// <param name="place">A place on the lying table.</param>
    public bool Contains(Vector3 place)
    {
        return MathF.Abs(place.X - X) <= Width / 2f && MathF.Abs(place.Z - Z) <= Height / 2f;
    }

    /// <summary>Gives a larger one around it.</summary>
    internal TableArea Grow(float amount)
    {
        return this with { Width = Width + (2f * amount), Height = Height + (2f * amount) };
    }
}

/// <summary>A plate or a stone of the table.</summary>
public sealed record TableStone
{
    /// <summary>Gets where it is.</summary>
    [DataValue("Where it is and how large.")]
    public required TableArea Place { get; init; }

    /// <summary>Gets the name of its look.</summary>
    [DataValue("The name of its look.")]
    public required string Look { get; init; }

    /// <summary>Gets the name of its color.</summary>
    [DataValue("The name of its color.")]
    public required string Color { get; init; }

    /// <summary>Gets the name of the color in its pattern.</summary>
    [DataValue("The name of the color in its pattern. Left out, it is black.")]
    public string? SecondColor { get; init; }

    /// <summary>Gets the name of the color in which its pattern glows.</summary>
    [DataValue("The name of the color in which its pattern glows. Left out, it is white.")]
    public string? GlowColor { get; init; }
}

/// <summary>How the cards of one side lie.</summary>
public sealed record TableSide
{
    /// <summary>Gets how the hand lies.</summary>
    [DataValue("The cards in the hand.")]
    public required CardSpread Hand { get; init; }

    /// <summary>Gets how the deck lies.</summary>
    [DataValue("The deck.")]
    public required CardSpread Deck { get; init; }

    /// <summary>Gets how the graveyard lies.</summary>
    [DataValue("The graveyard.")]
    public required CardSpread Graveyard { get; init; }

    /// <summary>Gets where cards go that become shards, or null for rules without shards.</summary>
    [DataValue("The shards. Only cards on their way there are drawn. The gems of the bar show the others. Leave it out when the rules have no shards.")]
    public CardSpread? Shards { get; init; }

    /// <summary>Gets the row of each kind of card that stays on the table.</summary>
    [DataValue("How each kind of card lies that stays on the table, by the names of the rules. A kind that counts as another one lies in the row of that one.")]
    public required IReadOnlyDictionary<string, CardSpread> Rows { get; init; }
}

/// <summary>Where the life, the shards and the numbers of one side are.</summary>
public sealed record TableBar
{
    /// <summary>Gets where the life is.</summary>
    [DataValue("The heart with the life.")]
    public required TableArea Life { get; init; }

    /// <summary>Gets where the shards are, or null for rules without shards.</summary>
    [DataValue("The row with the shards. Leave it out when the rules have no shards.")]
    public TableArea? Shards { get; init; }

    /// <summary>Gets where the number of cards in the deck is.</summary>
    [DataValue("The number of cards in the deck.")]
    public required TableArea DeckCount { get; init; }

    /// <summary>Gets where the number of cards in the graveyard is.</summary>
    [DataValue("The number of cards in the graveyard.")]
    public required TableArea GraveyardCount { get; init; }

    /// <summary>Gets where the number of cards in the hand is.</summary>
    [DataValue("The number of cards in the hand.")]
    public required TableArea HandCount { get; init; }

    /// <summary>Gets where the name of the side is.</summary>
    [DataValue("The name of the side, such as of its deck. It glows while this side has its turn.")]
    public required TableArea Name { get; init; }
}

/// <summary>A page with cards in rows.</summary>
public sealed record TableCardPage
{
    /// <summary>Gets the dark area behind it.</summary>
    [DataValue("The dark area behind the page.")]
    public required TableArea Area { get; init; }

    /// <summary>Gets how many cards are beside each other.</summary>
    [DataValue("How many cards are beside each other.", Minimum = 1, Maximum = 20)]
    public required int Columns { get; init; }

    /// <summary>Gets how many rows there are.</summary>
    [DataValue("How many rows there are.", Minimum = 1, Maximum = 10)]
    public required int Rows { get; init; }

    /// <summary>Gets how far the middles of two columns are apart.</summary>
    [DataValue("How far the middles of two columns are apart, in units.", Minimum = 0.1, Maximum = 10)]
    public required float ColumnWidth { get; init; }

    /// <summary>Gets how far the middles of two rows are apart.</summary>
    [DataValue("How far the middles of two rows are apart, in units.", Minimum = 0.1, Maximum = 10)]
    public required float RowHeight { get; init; }

    /// <summary>Gets how large the cards are.</summary>
    [DataValue("How large the cards are.", Minimum = 0.1, Maximum = 10)]
    public required float Scale { get; init; }
}

/// <summary>When the music of a match changes. What it then sounds like is in the file of the music.</summary>
public sealed record TableMusicLimits
{
    /// <summary>Gets the life with which the player is in danger.</summary>
    [DataValue("With this much life or less, the mood lowLife is true for the player.", Minimum = 0, Maximum = 9999)]
    public required int LowLife { get; init; }

    /// <summary>Gets how many cards make the table full.</summary>
    [DataValue("With this many cards that fight on both sides together or more, the mood tense is true.", Minimum = 1, Maximum = 400)]
    public required int FullTable { get; init; }
}

/// <summary>What is written about one side and about the other one.</summary>
public sealed record TableEventText
{
    /// <summary>Gets the text about the player.</summary>
    [DataValue("When it is about the player.")]
    public required string Own { get; init; }

    /// <summary>Gets the text about the other side.</summary>
    [DataValue("When it is about the other side.")]
    public required string Other { get; init; }
}

/// <summary>What the table says while nobody presses anything.</summary>
public sealed record TableTexts
{
    /// <summary>Gets what to do with the first hand.</summary>
    [DataValue("What to do with the first hand.")]
    public required string FirstHand { get; init; }

    /// <summary>Gets what to do in the own turn.</summary>
    [DataValue("What to do in the own turn.")]
    public required string OwnTurn { get; init; }

    /// <summary>Gets what to do when nothing is left.</summary>
    [DataValue("What to do when nothing is left that the player could do in the own turn.")]
    public required string NothingLeft { get; init; }

    /// <summary>Gets what to do while attackers are chosen.</summary>
    [DataValue("What to do while cards are chosen for an attack.")]
    public required string Attacking { get; init; }

    /// <summary>Gets what to do when the player can react.</summary>
    [DataValue("What to do when the player can react to an attack.")]
    public required string Reacting { get; init; }

    /// <summary>Gets what to do when the player can block.</summary>
    [DataValue("What to do when the player can block.")]
    public required string Blocking { get; init; }

    /// <summary>Gets what to do while a blocker waits for its attacker.</summary>
    [DataValue("What to do while a blocker waits for its attacker. {card} is its name.")]
    public required string ChooseAttacker { get; init; }

    /// <summary>Gets what to do while the small menu beside a card is open.</summary>
    [DataValue("What to do while the small menu beside a card is open. {card} is its name.")]
    public required string ChooseAction { get; init; }

    /// <summary>Gets what to do while a card waits for its target.</summary>
    [DataValue("What to do while a card waits for its target. {card} is its name.")]
    public required string ChooseTarget { get; init; }

    /// <summary>Gets what is said when the player has won.</summary>
    [DataValue("Said when the player has won.")]
    public required string Won { get; init; }

    /// <summary>Gets what is said when the other side has won.</summary>
    [DataValue("Said when the other side has won.")]
    public required string Lost { get; init; }

    /// <summary>Gets what is said when nobody has won.</summary>
    [DataValue("Said when nobody has won.")]
    public required string Draw { get; init; }

    /// <summary>Gets the title of the page with the own graveyard.</summary>
    [DataValue("The title of the page with the own graveyard.")]
    public required string OwnGraveyard { get; init; }

    /// <summary>Gets the title of the page with the other graveyard.</summary>
    [DataValue("The title of the page with the graveyard of the other side.")]
    public required string OtherGraveyard { get; init; }

    /// <summary>Gets what a hidden card is called.</summary>
    [DataValue("A hidden card in a sentence.")]
    public required string HiddenCard { get; init; }

    /// <summary>Gets what the player is called as a target.</summary>
    [DataValue("The player in a sentence, as a target.")]
    public required string You { get; init; }

    /// <summary>Gets what the other side is called as a target.</summary>
    [DataValue("The other side in a sentence, as a target.")]
    public required string Enemy { get; init; }
}

/// <summary>The code that .NET generates for reading the file.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CardTableFile))]
internal sealed partial class CardTablesJson : JsonSerializerContext;
