// 261230_code
// 261228_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Figures;

/// <summary>
/// The pictures of a large person in parts, and which numbers choose each picture. It comes from a file such as
/// <c>figures/heroine.json</c>.
/// </summary>
/// <remarks>
/// All places are in pixels of the picture. X goes right from the middle of the person, and Y goes up from their lower edge.<br/>
/// It does not matter how the picture was made. A person needs at least one part, and each part at least one number of
/// <see cref="Values"/>. Numbers that no part uses, such as ears for a person, are left out, and nothing happens for them.
/// </remarks>
public sealed record FigureFile
{
    /// <summary>Gets the format, for a program that checks such files. A game uses <see cref="Load"/>. Its schema is schemas/figure.schema.json.</summary>
    public static DataFormat<FigureFile> Format { get; } = new(
        "figure",
        version: 1,
        "The pictures of a person in parts. A program that draws them usually writes this file too.",
        FiguresJson.Default.FigureFile);

    /// <summary>Gets the picture with all parts.</summary>
    [DataValue("The picture with all parts.", FileExtension = ".png")]
    public required string Picture { get; init; }

    /// <summary>Gets the height below which nothing moves when the person leans or breathes.</summary>
    [DataValue("The height below which nothing moves when the person leans or breathes.", Minimum = 0, Maximum = 1000)]
    public required int HipsY { get; init; }

    /// <summary>Gets the height of the shoulders, which move the most.</summary>
    [DataValue("The height of the shoulders, which move the most.", Minimum = 1, Maximum = 1000)]
    public required int ShouldersY { get; init; }

    /// <summary>Gets the height around which the head tilts.</summary>
    [DataValue("The height around which the head tilts.", Minimum = 1, Maximum = 1000)]
    public required int NeckY { get; init; }

    /// <summary>
    /// Gets how high the head is above <see cref="NeckY"/>, or null for 75. When the head tilts, its top moves by the whole tilt and what
    /// is below it by less.
    /// </summary>
    [DataValue("How high the head is above neckY. When it tilts, its top moves by the whole tilt. Without it, it is 75.", Minimum = 1, Maximum = 1000)]
    public int? HeadHeight { get; init; }

    /// <summary>Gets the height of the eyes, so that others know where to look.</summary>
    [DataValue("The height of the eyes, so that others know where to look.", Minimum = 1, Maximum = 1000)]
    public required int EyesY { get; init; }

    /// <summary>Gets the numbers that choose the pictures, and how many pictures there are for each.</summary>
    [DataValue("The numbers that choose the pictures, and how many pictures there are for each.")]
    public required IReadOnlyList<FigureRange> Values { get; init; }

    /// <summary>Gets the parts, from the back to the front.</summary>
    [DataValue("The parts, from the back to the front.")]
    public required IReadOnlyList<FigurePart> Parts { get; init; }

    /// <summary>Reads the file of a person and checks that everything in it fits together.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>figures/heroine.json</c>.</param>
    /// <returns>The person.</returns>
    /// <exception cref="ShvlchckException">Thrown when the file is missing or has a mistake. The message says how to correct it.</exception>
    public static FigureFile Load(GameData data, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.ReadChecked(() =>
        {
            FigureFile file = data.Read(fileName, Format);
            FigureCheck.ThrowIfWrong(fileName, FigureCheck.FindMistakes(file));
            return file;
        });
    }

    /// <summary>
    /// Finds what is wrong with this file and a picture of a certain size. <see cref="FigurePicture.Load"/> does it too, so this is for the test
    /// of a program that draws the picture.
    /// </summary>
    /// <param name="pictureWidth">The width of the picture in pixels.</param>
    /// <param name="pictureHeight">The height of the picture in pixels.</param>
    /// <returns>Each mistake and how to correct it. It is empty when everything is right.</returns>
    public IReadOnlyList<string> FindMistakes(int pictureWidth, int pictureHeight)
    {
        return [.. FigureCheck.FindMistakes(this, pictureWidth, pictureHeight)];
    }
}

/// <summary>A number that chooses a picture, such as how far the head is turned.</summary>
public sealed record FigureRange
{
    /// <summary>Gets which number it is.</summary>
    [DataValue("Which number it is.")]
    public required FigureValue Value { get; init; }

    /// <summary>Gets the number of the first picture.</summary>
    [DataValue("The number of the first picture.", Minimum = -10, Maximum = 10)]
    public required float From { get; init; }

    /// <summary>Gets the number of the last picture.</summary>
    [DataValue("The number of the last picture.", Minimum = -10, Maximum = 10)]
    public required float To { get; init; }

    /// <summary>Gets how many pictures there are from the first to the last.</summary>
    [DataValue("How many pictures there are from the first to the last.", Minimum = 2, Maximum = 100)]
    public required int Count { get; init; }
}

/// <summary>A part of a person that moves or changes on its own, such as the mouth.</summary>
public sealed record FigurePart
{
    /// <summary>Gets its name. It only helps to read the file.</summary>
    [DataValue("Its name. It only helps to read the file.")]
    public required string Name { get; init; }

    /// <summary>Gets with what it moves.</summary>
    [DataValue("With what it moves.")]
    public required FigureAnchor Follows { get; init; }

    /// <summary>Gets the size of its pictures, and where they are.</summary>
    [DataValue("The size of its pictures, and where they are.")]
    public required FigureCell Cell { get; init; }

    /// <summary>Gets the height of the upper edge of its pictures.</summary>
    [DataValue("The height of the upper edge of its pictures.", Minimum = 1, Maximum = 1000)]
    public required int Top { get; init; }

    /// <summary>Gets the left edge of its pictures, for each step of its first number.</summary>
    [DataValue("The left edge of its pictures, for each step of its first number.")]
    public required IReadOnlyList<int> Lefts { get; init; }

    /// <summary>Gets the numbers that choose its picture.</summary>
    [DataValue("The numbers that choose its picture.")]
    public required IReadOnlyList<FigureValue> Values { get; init; }

    /// <summary>Gets which picture shows each combination of the numbers. The last number changes fastest.</summary>
    [DataValue("Which picture shows each combination of the numbers. The last number changes fastest.")]
    public required IReadOnlyList<int> Cells { get; init; }
}

/// <summary>Where the pictures of a part are. They stand in rows, from left to right.</summary>
public sealed record FigureCell
{
    /// <summary>Gets the width of a picture.</summary>
    [DataValue("The width of a picture.", Minimum = 1, Maximum = 2048)]
    public required int Width { get; init; }

    /// <summary>Gets the height of a picture.</summary>
    [DataValue("The height of a picture.", Minimum = 1, Maximum = 2048)]
    public required int Height { get; init; }

    /// <summary>Gets how many pictures stand in one row.</summary>
    [DataValue("How many pictures stand in one row.", Minimum = 1, Maximum = 2048)]
    public required int Columns { get; init; }

    /// <summary>Gets the row of pixels in the whole picture where the pictures of this part begin.</summary>
    [DataValue("The row of pixels in the whole picture where the pictures of this part begin.", Minimum = 0, Maximum = 8191)]
    public required int FirstRow { get; init; }
}

/// <summary>With what a part of a person moves.</summary>
[JsonConverter(typeof(DataEnumConverter<FigureAnchor>))]
public enum FigureAnchor
{
    /// <summary>It leans and breathes, more at the shoulders than at the hips.</summary>
    Body,

    /// <summary>It moves with the shoulders, and tilts around the neck.</summary>
    Head,

    /// <summary>It moves with the head, and up and down with the chin.</summary>
    Face,

    /// <summary>It moves with the face, and up and down on its own.</summary>
    Brows,
}

/// <summary>A number that chooses pictures.</summary>
[JsonConverter(typeof(DataEnumConverter<FigureValue>))]
public enum FigureValue
{
    /// <summary>From -1 for left to 1 for right.</summary>
    HeadTurn,

    /// <summary>From -1 for left to 1 for right.</summary>
    BodyTurn,

    /// <summary>Hair and clothes that hang, from -1 for left to 1 for right.</summary>
    HairSwing,

    /// <summary>0 for closed eyes, 1 for open as usual, and more for wide open.</summary>
    Lids,

    /// <summary>How far the lower lids are up, from 0 to 1.</summary>
    EyeSmile,

    /// <summary>From -1 for left to 1 for right.</summary>
    LookX,

    /// <summary>From -1 for down to 1 for up.</summary>
    LookY,

    /// <summary>Above 0 for worried, and below 0 for angry.</summary>
    BrowTilt,

    /// <summary>From -1 for sad to 1 for a smile.</summary>
    MouthCurve,

    /// <summary>From 0 for closed to 1.</summary>
    MouthOpen,

    /// <summary>1 is as usual.</summary>
    MouthWidth,

    /// <summary>-1 for a hand on the hip, 0 for hanging and 1 for a hand in front of the chest.</summary>
    LeftArm,

    /// <summary>The same for the arm on the right side of the picture.</summary>
    RightArm,

    /// <summary>From -1 for laid back to 1 for up.</summary>
    Ears,
}
