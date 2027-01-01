// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.PictureLibrary;

/// <summary>What the library knows about one picture. It is the file <c>card.json</c> in the folder of the picture.</summary>
public sealed record PictureCard
{
    /// <summary>The name of the file.</summary>
    public const string FileName = "card.json";

    /// <summary>Gets the format, for reading the file and making its schema.</summary>
    public static DataFormat<PictureCard> Format { get; } = new(
        "picture-card", version: 1, "What the library knows about one picture.", PictureLibraryJson.Default.PictureCard);

    /// <summary>Gets the name that people read.</summary>
    [DataValue("The name that people read, such as 'Apple tree'. Programs use the name of the folder.")]
    public required string Name { get; init; }

    /// <summary>Gets one sentence or two that say what can be seen.</summary>
    [DataValue("One sentence or two that say what can be seen, for somebody who cannot look at it.")]
    public required string About { get; init; }

    /// <summary>Gets what it is.</summary>
    [DataValue("What it is. The page and the command list the pictures by it.")]
    public required PictureKind Kind { get; init; }

    /// <summary>Gets where it fits.</summary>
    [DataValue("Where it fits, with the best place first.")]
    public required IReadOnlyList<PictureTheme> Themes { get; init; }

    /// <summary>Gets how it is drawn.</summary>
    [DataValue("How it is drawn. Pictures in two styles do not fit into one game.")]
    public required PictureStyle Style { get; init; }

    /// <summary>Gets from where it is seen.</summary>
    [DataValue("From where it is seen: 'fromAbove' for maps, 'fromTheSide', or 'in3D' for figures with joints and for the surfaces of a 3D world.")]
    public required PictureView View { get; init; }

    /// <summary>Gets how large it is.</summary>
    [DataValue("How large it is: one picture of something that moves, the largest piece of several, or the part of a ground after which it repeats.")]
    public required PictureSize Size { get; init; }

    /// <summary>Gets the game that it was drawn for.</summary>
    [DataValue("The folder of the game that it was drawn for, such as 'DeepSett'.")]
    public required string Game { get; init; }

    /// <summary>Gets whether it is one of our main characters.</summary>
    [DataValue("True for our main characters. Nobody gets them in a list without asking for them. Left out, everybody may use it.")]
    public bool? IsReserved { get; init; }

    /// <summary>Gets what it can be drawn again from, or null when there is only the picture.</summary>
    [DataValue("What it can be drawn again from, which is in its folder 'recipe'. 'code' is a method of a program and has no folder. Left out, there is only the picture.")]
    public PictureRecipe? Recipe { get; init; }

    /// <summary>Gets the movement that stands for a picture with several.</summary>
    [DataValue("The movement whose first picture is shown where there is room for only one. Left out, nothing moves.")]
    public string? Shows { get; init; }

    /// <summary>Gets what the picture that stands for a cartoon figure wears and holds.</summary>
    [DataValue("What a cartoon figure wears and holds where there is room for only one picture: words that its recipe has in 'onlyWith'. Left out, nothing of that.")]
    public IReadOnlyList<string>? ShowsWith { get; init; }

    /// <summary>Gets the picture that this one is with other colors, or null.</summary>
    [DataValue("The folder of the picture that this one is with other colors. IMGEDTR writes it. Left out, it was drawn on its own.")]
    public string? RecoloredFrom { get; init; }

    /// <summary>Gets whether somebody still has to look at it and say whether it stays.</summary>
    [DataValue("True until somebody says in IMGEDTR that this new picture stays. Only such a picture can be removed there. Left out, it is not new.")]
    public bool? IsNew { get; init; }

    /// <summary>Gets what should be different when it is drawn again, or null.</summary>
    [DataValue("What somebody wants to be different when it is drawn again, such as 'roof too bright'. IMGEDTR writes it. Whoever draws it again takes it away.")]
    public string? Redo { get; init; }
}

/// <summary>How many pixels wide and high a picture is.</summary>
public sealed record PictureSize
{
    /// <summary>Gets the width.</summary>
    [DataValue("The width in pixels.", Minimum = 1, Maximum = 4096)]
    public required int Width { get; init; }

    /// <summary>Gets the height.</summary>
    [DataValue("The height in pixels.", Minimum = 1, Maximum = 4096)]
    public required int Height { get; init; }
}

/// <summary>What a picture is.</summary>
[JsonConverter(typeof(DataEnumConverter<PictureKind>))]
public enum PictureKind
{
    /// <summary>Somebody who can talk.</summary>
    Person,

    /// <summary>An animal or a creature.</summary>
    Animal,

    /// <summary>A building or its door.</summary>
    House,

    /// <summary>A tree, a flower or a root.</summary>
    Plant,

    /// <summary>Pieces that join each other.</summary>
    Fence,

    /// <summary>Anything else that stands, lies or flies somewhere.</summary>
    Thing,

    /// <summary>What a world is covered with.</summary>
    Ground,

    /// <summary>What is behind everything else.</summary>
    FarAway,
}

/// <summary>Where a picture fits.</summary>
[JsonConverter(typeof(DataEnumConverter<PictureTheme>))]
public enum PictureTheme
{
    /// <summary>Houses and their people.</summary>
    Village,

    /// <summary>Fields, orchards and mills.</summary>
    Farm,

    /// <summary>Grass and flowers.</summary>
    Meadow,

    /// <summary>Between trees.</summary>
    Forest,

    /// <summary>Tunnels in the earth.</summary>
    Burrow,

    /// <summary>Rooms of stone below the ground.</summary>
    Cellar,

    /// <summary>Rooms in which somebody lives.</summary>
    Indoors,

    /// <summary>Something to find, to wear or to collect.</summary>
    Treasure,

    /// <summary>Enemies, weapons and danger.</summary>
    Fight,
}

/// <summary>How a picture is drawn.</summary>
[JsonConverter(typeof(DataEnumConverter<PictureStyle>))]
public enum PictureStyle
{
    /// <summary>Large square dots.</summary>
    PixelArt,

    /// <summary>Flat colors with dark lines and smooth edges.</summary>
    Cartoon,

    /// <summary>Like a photo. The library has none yet.</summary>
    Realistic,
}

/// <summary>From where a picture is seen.</summary>
[JsonConverter(typeof(DataEnumConverter<PictureView>))]
public enum PictureView
{
    /// <summary>For maps that are seen from above.</summary>
    FromAbove,

    /// <summary>For worlds that are seen from the side, and for lists of things.</summary>
    FromTheSide,

    /// <summary>For worlds in 3D.</summary>
    In3D,
}

/// <summary>What a picture can be drawn again from. Each kind has its own files in the folder <c>recipe</c>.</summary>
[JsonConverter(typeof(DataEnumConverter<PictureRecipe>))]
public enum PictureRecipe
{
    /// <summary>Things seen from above: <c>colors.json</c> and <c>things.json</c>.</summary>
    Things,

    /// <summary>A place seen from above: <c>colors.json</c> and <c>grounds.json</c>.</summary>
    Grounds,

    /// <summary>An animal or somebody seen from above: <c>colors.json</c> and <c>figure.json</c>.</summary>
    Figure,

    /// <summary>A person seen from above with many movements: <c>colors.json</c>, <c>puppet.json</c> and the folder <c>motions</c>.</summary>
    Person,

    /// <summary>Plants and things seen from the side: <c>colors.json</c> and <c>decorations.json</c>.</summary>
    SideThings,

    /// <summary>Ground seen from the side: <c>colors.json</c> and <c>tiles.json</c>.</summary>
    SideGround,

    /// <summary>An animal or a thing that moves, seen from the side: <c>colors.json</c> and <c>figure.json</c>.</summary>
    SideFigure,

    /// <summary>A person seen from the side: <c>colors.json</c>, <c>puppet.json</c> and the folder <c>motions</c>.</summary>
    SidePerson,

    /// <summary>What is behind a world seen from the side: <c>colors.json</c> and <c>background.json</c>.</summary>
    FarAway,

    /// <summary>A cartoon figure with joints: <c>colors.json</c> and <c>figure.json</c>.</summary>
    CartoonFigure,

    /// <summary>Cartoon things: <c>colors.json</c> and <c>things.json</c>.</summary>
    CartoonThings,

    /// <summary>A cartoon thing or animal that moves, as one picture after the other: <c>colors.json</c>, <c>things.json</c> and <c>motions.json</c>.</summary>
    CartoonMotions,

    /// <summary>A cartoon ground or wall: <c>surfaces.json</c>.</summary>
    CartoonSurface,

    /// <summary>Cartoon things for a map seen from above: <c>colors.json</c> and <c>map-things.json</c>.</summary>
    CartoonMapThings,

    /// <summary>A cartoon place seen from above: <c>colors.json</c> and <c>map-ground.json</c>.</summary>
    CartoonMapGround,

    /// <summary>A method of a program. Its colors cannot be changed in a file.</summary>
    Code,
}
