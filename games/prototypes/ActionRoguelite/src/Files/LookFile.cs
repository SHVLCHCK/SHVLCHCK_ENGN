// 261231_code
// 261231_documentation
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

    [DataValue("What she can hold. She begins with the first one, and a key changes to the next one.")]
    public required IReadOnlyList<ToolEntry> Tools { get; init; }

    [DataValue("The kinds of jars, in the order in which the key goes through them. She wears one kind at a time.")]
    public required IReadOnlyList<JarEntry> Jars { get; init; }
}

/// <summary>Something that the heroine throws. It refills with every room.</summary>
internal sealed record JarEntry
{
    [DataValue("The name, such as 'bees'.")]
    public required string Name { get; init; }

    [DataValue("The move in fight/moves.json with which she uses it. Her figure has a movement with the same name.")]
    public required string Move { get; init; }

    [DataValue("Its picture, which shows beside her hearts.", FileExtension = ".png")]
    public required string Picture { get; init; }
}

/// <summary>Something that the heroine digs and fights with.</summary>
internal sealed record ToolEntry
{
    [DataValue("The name. The parts of her figure that are only drawn with it say the same name.")]
    public required string Name { get; init; }

    [DataValue("The move in fight/moves.json with which she swings it. Her figure has a movement with the same name.")]
    public required string Swing { get; init; }
}

/// <summary>The contents of <c>look.json</c>: the figures and the texts while playing.</summary>
internal sealed record LookFile
{
    public const string FileName = "look.json";

    public static DataFormat<LookFile> Format { get; } = new(
        "look", version: 1, "How the figures and the texts look while playing.", GameJson.Default.LookFile);

    [DataValue("The heroine.")]
    public required FigureEntry Heroine { get; init; }

    [DataValue("How she shows behind a wall or a pillar.")]
    public required HiddenLook Hidden { get; init; }

    [DataValue("The font of the texts while playing.", FileExtension = ".json")]
    public required string Font { get; init; }

    [DataValue(
        "The line at the lower edge. {view}, {light} and {tool} become the names of what is chosen now, and the name of an action in braces, such as "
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
    [DataValue("The file with its joints and pictures, which the art program wrote.", FileExtension = ".json")]
    public required string Figure { get; init; }

    [DataValue("The file with its movements.", FileExtension = ".json")]
    public required string Movements { get; init; }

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
    [DataValue("The color that fills the shape. It covers the wall, because see-through parts of a figure would show where they cover each other.")]
    public required Color Inside { get; init; }

    [DataValue("The color of the line around the shape.")]
    public required Color Edge { get; init; }

    [DataValue("How wide the line is, in tiles.", Minimum = 0.001, Maximum = 1)]
    public required float EdgeWidth { get; init; }

    [DataValue("How far in front of her something must be to count, in tiles.", Minimum = 0, Maximum = 10)]
    public required float From { get; init; }
}
