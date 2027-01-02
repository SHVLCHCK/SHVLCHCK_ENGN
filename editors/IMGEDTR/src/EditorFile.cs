// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>What shapes the screens of the editor. The look of its controls is in <c>panels.json</c>.</summary>
internal sealed record EditorFile
{
    public const string FileName = "editor.json";

    public static DataFormat<EditorFile> Format { get; } = new(
        "editor", version: 1, "The screens of IMGEDTR.", EditorJson.Default.EditorFile);

    [DataValue("The width of the kinds and filters on the left at the start, in pixels of a screen at 100 percent.", Minimum = 50, Maximum = 2000)]
    public required float LibraryWidth { get; init; }

    [DataValue("The width of the chosen picture on the right at the start.", Minimum = 50, Maximum = 2000)]
    public required float ChosenWidth { get; init; }

    [DataValue("How narrow these two can be made.", Minimum = 20, Maximum = 2000)]
    public required float LeastAreaWidth { get; init; }

    [DataValue("The height of the part with the search above the cards.", Minimum = 20, Maximum = 500)]
    public required float SearchHeight { get; init; }

    [DataValue("How narrow a card can get before there are fewer beside each other.", Minimum = 50, Maximum = 1000)]
    public required float LeastCardWidth { get; init; }

    [DataValue("The height of the picture on a card, as a part of its width.", Minimum = 0.1, Maximum = 3)]
    public required float CardPictureShape { get; init; }

    [DataValue("The height of the large picture on the right, as a part of its width.", Minimum = 0.1, Maximum = 3)]
    public required float ChosenPictureShape { get; init; }

    [DataValue("The room below the large picture while its colors are changed, for undoing and saving.", Minimum = 50, Maximum = 1000)]
    public required float SavingHeight { get; init; }

    [DataValue("How many times larger pixel art is at most on a card, so that a flower does not look as large as a tree.", Minimum = 1, Maximum = 20)]
    public required int MostTimesOnCard { get; init; }

    [DataValue("How many times larger pixel art is at most on the right.", Minimum = 1, Maximum = 20)]
    public required int MostTimesChosen { get; init; }

    [DataValue("How many times larger any other picture is at most. More would make it soft.", Minimum = 0.1, Maximum = 20)]
    public required float MostTimesSmooth { get; init; }

    [DataValue("How many pictures are read beside the program at the same time.", Minimum = 1, Maximum = 16)]
    public required int PicturesReadAtOnce { get; init; }

    [DataValue("How many pictures that were read go to the graphics card in one step, so that scrolling never stops.", Minimum = 1, Maximum = 100)]
    public required int PicturesFinishedAtOnce { get; init; }

    [DataValue("What is behind everything.")]
    public required Color ViewColor { get; init; }

    [DataValue("What is behind a picture, by the first theme on its card. Each theme needs a color.")]
    public required IReadOnlyList<ThemeColor> Backgrounds { get; init; }

    [DataValue("What is behind pixel art that is seen from the side.")]
    public required Color SkyColor { get; init; }

    [DataValue("Who stands beside a large picture, to show how large it is.")]
    public required ScalePerson Person { get; init; }

    [DataValue("The map on which somebody tries a set.")]
    public required MapSettings Map { get; init; }

    [DataValue("The sizes of everything that can be chosen, in percent. 100 must be one of them.", Minimum = 50, Maximum = 300)]
    public required IReadOnlyList<int> Zooms { get; init; }

    /// <summary>Gives the color behind a picture.</summary>
    public Color FindBackground(PictureCard card)
    {
        return card is { Style: PictureStyle.PixelArt, View: PictureView.FromTheSide }
            ? SkyColor
            : Backgrounds.FirstOrDefault(background => background.Theme == card.Themes[0])?.Color ?? ViewColor;
    }
}

/// <summary>The color behind the pictures of a theme.</summary>
internal sealed record ThemeColor
{
    [DataValue("The theme.")]
    public required PictureTheme Theme { get; init; }

    [DataValue("The color.")]
    public required Color Color { get; init; }
}

/// <summary>A person of the library who stands beside other pictures.</summary>
internal sealed record ScalePerson
{
    [DataValue("The name of the person's picture. It must not be a reserved one.")]
    public required string Picture { get; init; }

    [DataValue("The movement beside something that is seen from above. Its first frame shows.")]
    public required string FromAbove { get; init; }

    [DataValue("The movement beside something that is seen from the side.")]
    public required string FromTheSide { get; init; }

    [DataValue("The name of the person on a map of cartoons. It needs joints.")]
    public required string Cartoon { get; init; }

    [DataValue("How high this person is, in tiles of the map.", Minimum = 0.5, Maximum = 5)]
    public required float CartoonTilesHigh { get; init; }
}

/// <summary>How the map looks on which somebody tries a set.</summary>
internal sealed record MapSettings
{
    [DataValue("At least so many tiles are beside each other in the window. It gets larger only in steps, so there can be more.", Minimum = 4, Maximum = 60)]
    public required int TilesWide { get; init; }

    [DataValue("At least so many tiles are above each other.", Minimum = 4, Maximum = 60)]
    public required int TilesHigh { get; init; }

    [DataValue("The room below the map, for the buttons.", Minimum = 20, Maximum = 1000)]
    public required float RoomBelow { get; init; }
}

/// <summary>The code that .NET generates for reading the data files of the editor.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(EditorFile))]
[JsonSerializable(typeof(ImageMemory))]
internal sealed partial class EditorJson : JsonSerializerContext;
