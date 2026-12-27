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
        "look", version: 4, "The shapes and colors of the battles.", TurnedEarthJson.Default.LookFile);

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

    [DataValue("The color and the letters of each kind of piece, by its name in pieces.json.")]
    public required IReadOnlyDictionary<string, PieceLook> Pieces { get; init; }

    [DataValue("What digging has made of the ground, and what is hidden.")]
    public required EarthLook Earth { get; init; }

    [DataValue("How everybody is drawn.")]
    public required FigureLook Figure { get; init; }

    [DataValue("The colors that mark tiles.")]
    public required MarkLook Marks { get; init; }
}

/// <summary>What sets a kind of piece apart from the others.</summary>
internal sealed record PieceLook
{
    [DataValue("The color of the shape.")]
    public required Color Color { get; init; }

    [DataValue("One or two letters on the shape.")]
    public required string Letters { get; init; }
}

/// <summary>How ditches, heaps, holes and hidden areas are drawn. Sizes are shares of a tile.</summary>
internal sealed record EarthLook
{
    [DataValue("The color of a tile that the side has never seen.")]
    public required Color HiddenColor { get; init; }

    [DataValue("How much of its color is left for a tile that nobody sees now.", Minimum = 0, Maximum = 1)]
    public required float RememberedShare { get; init; }

    [DataValue("The size of the square for a ditch, and of the round shapes for a heap and a hole.", Minimum = 0.1, Maximum = 1)]
    public required float Size { get; init; }

    [DataValue("The size of the part in the middle of each of them.", Minimum = 0.1, Maximum = 1)]
    public required float MiddleSize { get; init; }

    [DataValue("The color of the edge of a ditch.")]
    public required Color DitchEdge { get; init; }

    [DataValue("The color of the bottom of a ditch.")]
    public required Color DitchBottom { get; init; }

    [DataValue("The color of the foot of a heap.")]
    public required Color HeapFoot { get; init; }

    [DataValue("The color of the top of a heap.")]
    public required Color HeapTop { get; init; }

    [DataValue("The color of the edge of a hole.")]
    public required Color HoleEdge { get; init; }

    [DataValue("The color of an open hole.")]
    public required Color HoleBottom { get; init; }

    [DataValue("The color of a hole that is closed.")]
    public required Color HoleClosed { get; init; }

    [DataValue("The color of the letters of whoever comes out of a hole next.")]
    public required Color ArrivalColor { get; init; }

    [DataValue("How wide the mound is that moves away after a battle, in tiles.", Minimum = 0.5f, Maximum = 10)]
    public required float MoundSize { get; init; }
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

    [DataValue("The height of the letters on the shape, in tiles.", Minimum = 0.05, Maximum = 2)]
    public required float LetterHeight { get; init; }

    [DataValue("The color of the letters.")]
    public required Color LetterColor { get; init; }

    [DataValue("The height of the word over somebody who is dazed, held or slowed, in tiles.", Minimum = 0.05, Maximum = 1)]
    public required float StateHeight { get; init; }

    [DataValue("The color of that word.")]
    public required Color StateColor { get; init; }

    [DataValue("The color behind that word.")]
    public required Color StateBackColor { get; init; }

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

    [DataValue("The tiles for the special of the chosen one, such as those that can be dug up.")]
    public required Color Special { get; init; }

    [DataValue("The tile that will be dug up.")]
    public required Color DigUp { get; init; }

    [DataValue("The tiles that the others can strike in their next turn.")]
    public required Color Danger { get; init; }

    [DataValue("The tile where somebody will stand who is pushed.")]
    public required Color Push { get; init; }

    [DataValue("The tiles to which the badger comes in its next turn. They are always shown.")]
    public required Color Announced { get; init; }

    [DataValue("The stink cloud of the badger.")]
    public required Color Cloud { get; init; }

    [DataValue("The frame around the chosen one.")]
    public required Color Chosen { get; init; }

    [DataValue("The frame around the tile that the player points at.")]
    public required Color Pointer { get; init; }

    [DataValue("How thick these frames are, in tiles.", Minimum = 0.01, Maximum = 0.5)]
    public required float FrameThickness { get; init; }
}
