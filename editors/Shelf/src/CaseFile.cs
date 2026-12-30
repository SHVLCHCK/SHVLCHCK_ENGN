// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Editors.Shelf;

/// <summary>The file <c>case.json</c>: the sizes and colors of the wooden case that the cartridges stand in.</summary>
/// <remarks>All sizes are in units, which are pixels of a screen at 100 percent.</remarks>
internal sealed record CaseFile
{
    public const string FileName = "case.json";

    public static DataFormat<CaseFile> Format { get; } = new(
        "case", version: 1, "The sizes and colors of the wooden case that the cartridges stand in.", CaseJson.Default.CaseFile);

    [DataValue("The sides and the top of the case.")]
    public required CaseFrame Frame { get; init; }

    [DataValue("The boards. Their tops count from the top of the page.")]
    public required CaseBoards Boards { get; init; }

    [DataValue("The shade that the case throws on its own back wall.")]
    public required CaseShades Shades { get; init; }

    [DataValue("The cartridges. Places count from the middle of the cartridge and from the top of its board.")]
    public required CaseCartridges Cartridges { get; init; }

    [DataValue("The box with the sentence about a cartridge. Its place counts as for cartridges.")]
    public required CaseSentence Sentence { get; init; }

    [DataValue("The button below the cartridge for a new game.")]
    public required CaseButton Button { get; init; }

    [DataValue("The box that says what the shelf does, below the last cartridges.")]
    public required CaseMessage Message { get; init; }

    [DataValue("The colors.")]
    public required CaseColors Colors { get; init; }
}

/// <summary>The sides and the top of the case.</summary>
internal sealed record CaseFrame
{
    [DataValue("The space between the case and each side of the window.", Minimum = 0, Maximum = 500)]
    public required float Side { get; init; }

    [DataValue("Where the case begins, from the top of the page.", Minimum = 0, Maximum = 1000)]
    public required float Top { get; init; }

    [DataValue("The space between the back wall and the bottom of the page.", Minimum = 2, Maximum = 500)]
    public required float Bottom { get; init; }

    [DataValue("The width of the posts at both sides.", Minimum = 1, Maximum = 200)]
    public required float UprightWidth { get; init; }

    [DataValue("The height of the board across the top.", Minimum = 1, Maximum = 200)]
    public required float RailHeight { get; init; }
}

/// <summary>The boards that the cartridges stand on.</summary>
internal sealed record CaseBoards
{
    [DataValue("Where the first board begins.", Minimum = 0, Maximum = 2000)]
    public required float First { get; init; }

    [DataValue("How far the next board is below it.", Minimum = 50, Maximum = 2000)]
    public required float Distance { get; init; }

    [DataValue("How many boards there are at least.", Minimum = 1, Maximum = 20)]
    public required int Least { get; init; }

    [DataValue("How much of the height is the top of the board, seen a little from above.", Minimum = 0, Maximum = 200)]
    public required float TopDepth { get; init; }

    [DataValue("The height of a board with its front.", Minimum = 1, Maximum = 500)]
    public required float Height { get; init; }

    [DataValue("How much of the back wall can be seen below the last board, at least.", Minimum = 0, Maximum = 1000)]
    public required float SpaceBelow { get; init; }

    [DataValue("The height of the shade on the posts below each board.", Minimum = 0, Maximum = 100)]
    public required float EndShadeHeight { get; init; }

    [DataValue("The width of the dark line where a board meets a post.", Minimum = 0, Maximum = 100)]
    public required float EndLineWidth { get; init; }
}

/// <summary>The shade that the case throws on its own back wall.</summary>
internal sealed record CaseShades
{
    [DataValue("How quickly a shade gets weaker. 1 is steady, and more is quicker at first.", Minimum = 0.1, Maximum = 10)]
    public required float Curve { get; init; }

    [DataValue("Below the board across the top.")]
    public required CaseShade UnderRail { get; init; }

    [DataValue("Beside the left post.")]
    public required CaseShade BesideUpright { get; init; }

    [DataValue("Below each board.")]
    public required CaseShade UnderBoard { get; init; }
}

/// <summary>A shade that gets weaker until it is gone.</summary>
internal sealed record CaseShade
{
    [DataValue("How far it reaches.", Minimum = 0, Maximum = 200)]
    public required int Length { get; init; }

    [DataValue("Its color where it is strongest.")]
    public required Color Color { get; init; }
}

/// <summary>Where the cartridges and their parts are.</summary>
internal sealed record CaseCartridges
{
    [DataValue("Where the middle of the first cartridge is, from the left side of the window.", Minimum = 0, Maximum = 2000)]
    public required float First { get; init; }

    [DataValue("How far the next cartridge is beside it.", Minimum = 50, Maximum = 2000)]
    public required float Distance { get; init; }

    [DataValue("The room that a cartridge needs to the right of its middle. One without it goes to the next board.", Minimum = 0, Maximum = 2000)]
    public required float RoomRight { get; init; }

    [DataValue("How far a cartridge is raised while the mouse or the keyboard is on it.", Minimum = 0, Maximum = 200)]
    public required float Raise { get; init; }

    [DataValue("The place that can be clicked, with room for the raised cartridge and the name.")]
    public required CasePart Press { get; init; }

    [DataValue("The picture.")]
    public required CasePart Picture { get; init; }

    [DataValue("The box that stands there when the picture is missing.")]
    public required CasePart Plain { get; init; }

    [DataValue("The shadow on the back wall.")]
    public required CasePart WallShadow { get; init; }

    [DataValue("How far the shadow moves right and down when the cartridge is raised.", Minimum = 0, Maximum = 200)]
    public required float RaisedShadowShift { get; init; }

    [DataValue("The shadow on the board.")]
    public required CasePart FootShadow { get; init; }

    [DataValue("How much of the shadow on the board stays when the cartridge is raised, from 0 to 1.", Minimum = 0, Maximum = 1)]
    public required float RaisedFootStrength { get; init; }

    [DataValue("The paper with the name, on the front of the board.")]
    public required CasePart Label { get; init; }

    [DataValue("The shadow of the paper.")]
    public required CaseShadow LabelShadow { get; init; }
}

/// <summary>A place, from the middle of a cartridge and the top of its board.</summary>
internal sealed record CasePart
{
    [DataValue("Its left side.", Minimum = -2000, Maximum = 2000)]
    public required float X { get; init; }

    [DataValue("Its top. Less than 0 is above the top of the board.", Minimum = -2000, Maximum = 2000)]
    public required float Y { get; init; }

    [DataValue("Its width.", Minimum = 1, Maximum = 2000)]
    public required float Width { get; init; }

    [DataValue("Its height.", Minimum = 1, Maximum = 2000)]
    public required float Height { get; init; }
}

/// <summary>A shadow of a box, in the size of the box.</summary>
internal sealed record CaseShadow
{
    [DataValue("How far it is to the right.", Minimum = -100, Maximum = 100)]
    public required float X { get; init; }

    [DataValue("How far it is below.", Minimum = -100, Maximum = 100)]
    public required float Y { get; init; }

    [DataValue("Its color.")]
    public required Color Color { get; init; }
}

/// <summary>The box with the sentence about a cartridge.</summary>
internal sealed record CaseSentence
{
    [DataValue("Its left side.", Minimum = -2000, Maximum = 2000)]
    public required float X { get; init; }

    [DataValue("Its top.", Minimum = -2000, Maximum = 2000)]
    public required float Y { get; init; }

    [DataValue("Its top when a button is below the cartridge.", Minimum = -2000, Maximum = 2000)]
    public required float YBelowButton { get; init; }

    [DataValue("Its width.", Minimum = 20, Maximum = 2000)]
    public required float Width { get; init; }

    [DataValue("The space between its sides and the text.", Minimum = 0, Maximum = 100)]
    public required float Padding { get; init; }

    [DataValue("The height of a line.", Minimum = 8, Maximum = 100)]
    public required float LineHeight { get; init; }

    [DataValue("Its shadow.")]
    public required CaseShadow Shadow { get; init; }
}

/// <summary>The button below the cartridge for a new game.</summary>
internal sealed record CaseButton
{
    [DataValue("Its top, from the top of the board.", Minimum = 0, Maximum = 2000)]
    public required float Y { get; init; }
}

/// <summary>The box that says what the shelf does.</summary>
internal sealed record CaseMessage
{
    [DataValue("Its left side, from the left side of the window.", Minimum = 0, Maximum = 2000)]
    public required float X { get; init; }

    [DataValue("Its top, from the top of the board.", Minimum = 0, Maximum = 2000)]
    public required float Y { get; init; }

    [DataValue("The space between its sides and what is in it.", Minimum = 0, Maximum = 100)]
    public required float Padding { get; init; }
}

/// <summary>The colors of the case.</summary>
internal sealed record CaseColors
{
    [DataValue("Boards and posts whose picture is missing.")]
    public required Color Wood { get; init; }

    [DataValue("The back wall when its picture is missing.")]
    public required Color Wall { get; init; }

    [DataValue("The shade on the posts below each board.")]
    public required Color BoardEndShade { get; init; }

    [DataValue("The line where a board meets a post.")]
    public required Color BoardEndLine { get; init; }

    [DataValue("The paper with the name.")]
    public required Color Label { get; init; }

    [DataValue("The name on the paper.")]
    public required Color LabelText { get; init; }

    [DataValue("A cartridge whose picture is missing.")]
    public required Color PlainCartridge { get; init; }
}

/// <summary>The code that .NET generates for reading <c>case.json</c>.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CaseFile))]
internal sealed partial class CaseJson : JsonSerializerContext;
