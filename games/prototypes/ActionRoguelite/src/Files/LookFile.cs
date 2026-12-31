// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.TopDown;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>The contents of <c>heroine.json</c>: how she moves.</summary>
internal sealed record HeroineFile
{
    public const string FileName = "heroine.json";

    public static DataFormat<HeroineFile> Format { get; } = new(
        "heroine", version: 1, "How the heroine moves.", GameJson.Default.HeroineFile);

    [DataValue("How she walks.")]
    public required WalkSettings Walk { get; init; }
}

/// <summary>The contents of <c>look.json</c>: the figures and the texts while playing.</summary>
internal sealed record LookFile
{
    public const string FileName = "look.json";

    public static DataFormat<LookFile> Format { get; } = new(
        "look", version: 1, "How the figures and the texts look while playing.", GameJson.Default.LookFile);

    [DataValue("The heroine.")]
    public required FigureEntry Heroine { get; init; }

    [DataValue("The clods.")]
    public required FigureEntry Clod { get; init; }

    [DataValue("How she shows behind a wall or a pillar.")]
    public required HiddenLook Hidden { get; init; }

    [DataValue("The effect when she strikes sparks.", FileExtension = ".json")]
    public required string Sparks { get; init; }

    [DataValue("Where the sparks fly, in tiles: how high above the ground, and how far in front of her.")]
    public required IReadOnlyList<float> SparksAt { get; init; }

    [DataValue("The font of the texts while playing.", FileExtension = ".json")]
    public required string Font { get; init; }

    [DataValue(
        "The line at the lower edge. {view} and {light} become the names of what is chosen now, and the name of an action in braces, such as "
            + "{next-view}, becomes its key or button.")]
    public required string HelpText { get; init; }

    [DataValue("The height of that line, as a part of the height of the picture.", Minimum = 0.005, Maximum = 0.5)]
    public required float HelpHeight { get; init; }

    [DataValue("The color of that line.")]
    public required Color HelpColor { get; init; }
}

/// <summary>A drawn figure.</summary>
internal sealed record FigureEntry
{
    [DataValue("The file that the art program wrote.", FileExtension = ".json")]
    public required string Picture { get; init; }

    [DataValue("How high it is from the ground to the top, in tiles.", Minimum = 0.05, Maximum = 20)]
    public required float Height { get; init; }

    [DataValue("How wide the soft dark spot below it is from left to right, and from front to back, in tiles.")]
    public required IReadOnlyList<float> SpotSize { get; init; }

    [DataValue("How dark that spot is, from 0 to 1.", Minimum = 0, Maximum = 1)]
    public required float SpotDarkness { get; init; }
}

/// <summary>What is seen of somebody who is behind something.</summary>
internal sealed record HiddenLook
{
    [DataValue("The color that fills the shape. Its last two digits are how much of it covers the wall.")]
    public required Color Inside { get; init; }

    [DataValue("The color of the line around the shape.")]
    public required Color Edge { get; init; }

    [DataValue("How wide the line is, in tiles.", Minimum = 0.001, Maximum = 1)]
    public required float EdgeWidth { get; init; }

    [DataValue("How far in front of her something must be to count, in tiles.", Minimum = 0, Maximum = 10)]
    public required float From { get; init; }
}
