// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>The contents of <c>night-look.json</c>: how a night in the tunnels looks and what it says.</summary>
internal sealed record NightLookFile
{
    public const string FileName = "night-look.json";

    public static DataFormat<NightLookFile> Format { get; } = new(
        "night-look", version: 1, "How a night in the tunnels looks, and what it says.", GameJson.Default.NightLookFile);

    [DataValue("The signs at the ways, by the kinds of the rooms.")]
    public required IReadOnlyDictionary<string, SignEntry> Signs { get; init; }

    [DataValue("What stands in the rooms, by the names of the marks. A mark without an entry is only a place.")]
    public required IReadOnlyDictionary<string, ThingEntry> Things { get; init; }

    [DataValue("The quiet visitor.")]
    public required FigureEntry Visitor { get; init; }

    [DataValue("The frames and bars of the ways.")]
    public required WayLook Ways { get; init; }

    [DataValue(
        "What the game says while playing. The name of an action in braces, such as {swing}, becomes its key or button, and {night}, {level} and {room} "
            + "become the numbers.")]
    public required NightTexts Texts { get; init; }

    [DataValue("The page with the map of a night.")]
    public required NightPageLook Page { get; init; }

    [DataValue("The effects of what she finds, eats and chooses.")]
    public required NightEffects Effects { get; init; }
}

/// <summary>The effects of a night outside of the fights. Each is a file from the library of SFXEDTR.</summary>
internal sealed record NightEffects
{
    [DataValue("Above what the sign promised, from the end of the fight until she is there.", FileExtension = ".json")]
    public required string Waits { get; init; }

    [DataValue("When she is there.", FileExtension = ".json")]
    public required string Found { get; init; }

    [DataValue("When she eats a honey cake. It says how many hearts it gives.", FileExtension = ".json")]
    public required string Ate { get; init; }

    [DataValue("When she chose an upgrade. It says the name of the upgrade.", FileExtension = ".json")]
    public required string Upgraded { get; init; }

    [DataValue("Over the whole picture while she has only one heart left.", FileExtension = ".json")]
    public required string LastHeart { get; init; }

    [DataValue("How much of that there is, where 1 is as in its file.", Minimum = 0, Maximum = 1)]
    public required float LastHeartShare { get; init; }
}

/// <summary>A sign, which promises what is in a room.</summary>
internal sealed record SignEntry
{
    [DataValue("Its picture.", FileExtension = ".png")]
    public required string Picture { get; init; }

    [DataValue("What it means, for the text beside a way and for the map.")]
    public required string Name { get; init; }
}

/// <summary>Something that stands in a room.</summary>
internal sealed record ThingEntry
{
    [DataValue("Its picture.", FileExtension = ".png")]
    public required string Picture { get; init; }

    [DataValue("Its picture after she was there, such as an open chest. Leave it out for something that stays as it is.", FileExtension = ".png")]
    public string? PictureAfter { get; init; }

    [DataValue("True for something that is gone after she was there, because she takes it with her.")]
    public bool? IsTaken { get; init; }

    [DataValue("How high the picture is, in tiles.", Minimum = 0.05, Maximum = 20)]
    public required float Height { get; init; }

    [DataValue("How wide the soft dark spot below it is from left to right, and from front to back, in tiles.")]
    public required IReadOnlyList<float> SpotSize { get; init; }
}

/// <summary>How the ways out of a room look.</summary>
internal sealed record WayLook
{
    [DataValue("The color of the wood around a way.")]
    public required Color Wood { get; init; }

    [DataValue("The color of the bars that close it.")]
    public required Color Bars { get; init; }

    [DataValue("How high the opening is, in tiles.", Minimum = 0.2, Maximum = 20)]
    public required float Height { get; init; }

    [DataValue("How thick the wood is, in tiles.", Minimum = 0.02, Maximum = 1)]
    public required float WoodThickness { get; init; }

    [DataValue("How thick a bar is, in tiles.", Minimum = 0.02, Maximum = 1)]
    public required float BarThickness { get; init; }

    [DataValue("How far the middles of two bars are apart, in tiles.", Minimum = 0.05, Maximum = 2)]
    public required float BarsApart { get; init; }

    [DataValue("How many seconds the bars take to rise out of the ground or to sink into it.", Minimum = 0.01, Maximum = 5)]
    public required float SecondsToMove { get; init; }

    [DataValue("How high above the opening the middle of the sign is, in tiles.", Minimum = 0, Maximum = 20)]
    public required float SignAbove { get; init; }

    [DataValue("How high the sign is, in tiles.", Minimum = 0.1, Maximum = 20)]
    public required float SignHeight { get; init; }

    [DataValue("The color by which a sign is multiplied while the way is closed.")]
    public required Color ClosedSign { get; init; }

    [DataValue("The light in an open way.")]
    public required Color Light { get; init; }

    [DataValue("How strong that light is.", Minimum = 0, Maximum = 20)]
    public required float LightStrength { get; init; }

    [DataValue("From how far away a text says where a way leads, in tiles.", Minimum = 0, Maximum = 20)]
    public required float NameWithinTiles { get; init; }

    [DataValue("The sound with which the ways open and close.", FileExtension = ".wav")]
    public required string Sound { get; init; }
}

/// <summary>What the game says while playing.</summary>
internal sealed record NightTexts
{
    [DataValue("The line at the top.")]
    public required string Place { get; init; }

    [DataValue("The line at the top in the hall, which is below all levels.")]
    public required string PlaceInHall { get; init; }

    [DataValue("When a night begins.")]
    public required string NewNight { get; init; }


    [DataValue("When a saved night goes on.")]
    public required string GoesOn { get; init; }

    [DataValue("When a fight is won.")]
    public required string WaysOpen { get; init; }


    [DataValue("At a rope.")]
    public required string AtRope { get; init; }

    [DataValue("In a resting place.")]
    public required string Resting { get; init; }

    [DataValue("When she comes into the hall of the Landlord.")]
    public required string InHall { get; init; }

    [DataValue("In the hall while he is near the bell and she could daze him.")]
    public required string AtBell { get; init; }

    [DataValue("While he is dazed, and every blow counts.")]
    public required string Dazed { get; init; }

    [DataValue("In the hall after he is beaten.")]
    public required string HallWon { get; init; }

    [DataValue("After opening a chest.")]
    public required string Treasure { get; init; }

    [DataValue("After finding something that the village has lost.")]
    public required string Lost { get; init; }

    [DataValue("What a visitor says. Each room has one of them.")]
    public required IReadOnlyList<string> Visitor { get; init; }

    [DataValue("How long a text about something that has just happened stays, in seconds.", Minimum = 0.5, Maximum = 60)]
    public required float Seconds { get; init; }

    [DataValue("The height of a line, as a part of the height of the picture.", Minimum = 0.005, Maximum = 0.5)]
    public required float LineHeight { get; init; }

    [DataValue("The color of the texts.")]
    public required Color Color { get; init; }

    [DataValue("The color of the line at the top.")]
    public required Color PlaceColor { get; init; }

    [DataValue("The color of the soft box behind the texts.")]
    public required Color Behind { get; init; }
}

/// <summary>The page with the map of a night. All places and sizes are in the unit of the menus.</summary>
internal sealed record NightPageLook
{
    [DataValue("The text above the number.")]
    public required string Heading { get; init; }

    [DataValue("Where the top of that text is.", Minimum = 0, Maximum = 10000)]
    public required float HeadingTop { get; init; }

    [DataValue("The size and color of the number. The chosen digit has the color of a chosen line in a menu.")]
    public required TextStyle Digits { get; init; }

    [DataValue("Where the top of the number is.", Minimum = 0, Maximum = 10000)]
    public required float DigitsTop { get; init; }

    [DataValue("How far the middles of two digits are apart.", Minimum = 1, Maximum = 1000)]
    public required float DigitWidth { get; init; }

    [DataValue("Where the map is: left, top, width and height.")]
    public required IReadOnlyList<float> Map { get; init; }

    [DataValue("How large the sign of a room is.", Minimum = 1, Maximum = 1000)]
    public required float SignSize { get; init; }

    [DataValue("How thick the line of a way is.", Minimum = 0.5, Maximum = 100)]
    public required float LineWidth { get; init; }

    [DataValue("The color of a way.")]
    public required Color Line { get; init; }

    [DataValue("The color of the ways that she took, and of the star behind the room in which she is.")]
    public required Color TakenLine { get; init; }

    [DataValue("The size and color of the small texts.")]
    public required TextStyle Text { get; init; }

    [DataValue("The name of a level. {level} becomes its number.")]
    public required string Level { get; init; }

    [DataValue("Where the top of the line is that says which sign means what.", Minimum = 0, Maximum = 10000)]
    public required float LegendTop { get; init; }

    [DataValue("What to press while the number can change. The name of an action in braces becomes its key or button.")]
    public required string Help { get; init; }

    [DataValue("The same when there is no night with the number. {nights} becomes how many there are.")]
    public required string WrongNumber { get; init; }

    [DataValue("The same while the map only shows the night that goes on.")]
    public required string HelpInPause { get; init; }

    [DataValue("Where the top of that line is.", Minimum = 0, Maximum = 10000)]
    public required float HelpTop { get; init; }

    [DataValue("The words that can be clicked for playing the night and for going back.")]
    public required IReadOnlyList<string> Buttons { get; init; }

    [DataValue("Where the top of these words is.", Minimum = 0, Maximum = 10000)]
    public required float ButtonsTop { get; init; }

    [DataValue("How wide and high the box around each of these words is.")]
    public required IReadOnlyList<float> ButtonSize { get; init; }
}
