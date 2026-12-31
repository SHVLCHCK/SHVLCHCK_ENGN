// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Figures;

/// <summary>Where the sides of a figure are in its picture. The art program writes this file.</summary>
internal sealed record FigurePictureFile
{
    public static DataFormat<FigurePictureFile> Format { get; } = new(
        "figure-picture", version: 1, "The sides of a figure in its picture. The art program writes this file.", GameJson.Default.FigurePictureFile);

    [DataValue("The picture. All sides are beside each other in it.", FileExtension = ".png")]
    public required string Picture { get; init; }

    [DataValue("How many pixels wide the place of each side is.", Minimum = 1, Maximum = Image.MaximumSize)]
    public required int CellWidth { get; init; }

    [DataValue("How many pixels high it is.", Minimum = 1, Maximum = Image.MaximumSize)]
    public required int CellHeight { get; init; }

    [DataValue("Where the figure stands in each place, in pixels from its left.", Minimum = 0, Maximum = Image.MaximumSize)]
    public required int FeetX { get; init; }

    [DataValue("Where the figure stands in each place, in pixels from its top.", Minimum = 0, Maximum = Image.MaximumSize)]
    public required int FeetY { get; init; }

    [DataValue("How many pixels it is from the ground to the top of the figure.", Minimum = 1, Maximum = Image.MaximumSize)]
    public required int FigureHeight { get; init; }

    [DataValue(
        "The sides from left to right, in degrees. 0 looks at the viewer, 90 to the right and 180 away. The others are mirrored.")]
    public required IReadOnlyList<float> Sides { get; init; }
}
