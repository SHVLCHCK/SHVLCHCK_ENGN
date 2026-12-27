// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Graphics;

namespace Shvlchck.Games.TurnedEarth.Files;

/// <summary>The contents of <c>look.json</c>: the plain shapes and colors of a battle. One tile is one unit.</summary>
internal sealed record LookFile
{
    public const string FileName = "look.json";

    public static DataFormat<LookFile> Format { get; } = new(
        "look", version: 1, "The shapes and colors of the battles.", TurnedEarthJson.Default.LookFile);

    [DataValue("The picture that holds the shapes. They are gray or white, and get their color here.", FileExtension = ".png")]
    public required string Picture { get; init; }

    [DataValue("Where the round shape is in the picture.")]
    public required PicturePart RoundPart { get; init; }

    [DataValue("Where the plain white square is in the picture.")]
    public required PicturePart SquarePart { get; init; }

    [DataValue("The color around the map. It also shows between the tiles.")]
    public required Color Background { get; init; }

    [DataValue("How wide the line between two tiles is, in tiles.", Minimum = 0, Maximum = 0.5)]
    public required float LineBetweenTiles { get; init; }

    [DataValue("The color of each kind of ground, by its name in ground.json.")]
    public required IReadOnlyDictionary<string, Color> Grounds { get; init; }

    [DataValue("The color of each kind of piece, by its name in pieces.json.")]
    public required IReadOnlyDictionary<string, Color> Pieces { get; init; }

    [DataValue("How everybody is drawn.")]
    public required FigureLook Figure { get; init; }

    [DataValue("The colors that mark tiles.")]
    public required MarkLook Marks { get; init; }
}

/// <summary>How somebody is drawn. Sizes are shares of the tiles that they stand on.</summary>
internal sealed record FigureLook
{
    [DataValue("How large the colored shape is.", Minimum = 0.1, Maximum = 1)]
    public required float ShapeSize { get; init; }

    [DataValue("How large the frame around it is, which has the color of the side.", Minimum = 0.1, Maximum = 1)]
    public required float FrameSize { get; init; }

    [DataValue("The color of the frame around the villagers.")]
    public required Color VillagersColor { get; init; }

    [DataValue("The color of the frame around the raiders.")]
    public required Color RaidersColor { get; init; }

    [DataValue("How much of their color is left for those who can do nothing more in this turn.", Minimum = 0, Maximum = 1)]
    public required float FinishedShare { get; init; }

    [DataValue("The height of the first letter of their name, in tiles.", Minimum = 0.05, Maximum = 2)]
    public required float LetterHeight { get; init; }

    [DataValue("The color of the letter.")]
    public required Color LetterColor { get; init; }

    [DataValue("The width and height of the square for each heart, in tiles.", Minimum = 0.01, Maximum = 1)]
    public required float HeartSize { get; init; }

    [DataValue("The color of a heart that is left.")]
    public required Color HeartColor { get; init; }

    [DataValue("The color of a heart that is lost.")]
    public required Color LostHeartColor { get; init; }

    [DataValue("The color of a heart that the blow on the screen will take away.")]
    public required Color ThreatenedHeartColor { get; init; }

    [DataValue("How fast somebody goes in the picture, in tiles per second. It never makes the player wait.", Minimum = 1, Maximum = 1000)]
    public required float TilesPerSecond { get; init; }

    /// <summary>Gives the color of the frame around somebody.</summary>
    public Color GetFrameColor(Side side)
    {
        return side == Side.Villagers ? VillagersColor : RaidersColor;
    }
}

/// <summary>The colors that are laid over tiles.</summary>
internal sealed record MarkLook
{
    [DataValue("The tiles where the chosen one can go.")]
    public required Color Reach { get; init; }

    [DataValue("The way that they take.")]
    public required Color Way { get; init; }

    [DataValue("The size of the dots of the way, in tiles.", Minimum = 0.05, Maximum = 1)]
    public required float WayDotSize { get; init; }

    [DataValue("The tiles of those whom the chosen one can strike.")]
    public required Color Target { get; init; }

    [DataValue("The tile where somebody will stand who is pushed.")]
    public required Color Push { get; init; }

    [DataValue("The frame around the chosen one.")]
    public required Color Chosen { get; init; }

    [DataValue("The frame around the tile that the player points at.")]
    public required Color Pointer { get; init; }

    [DataValue("How thick these frames are, in tiles.", Minimum = 0.01, Maximum = 0.5)]
    public required float FrameThickness { get; init; }
}
