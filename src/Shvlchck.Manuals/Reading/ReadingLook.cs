// 261229_code
// 261229_documentation
namespace Shvlchck.Manuals;

/// <summary>The room for the page and its letters. A new one is needed when either changes, such as with the player's text size.</summary>
/// <param name="Letters">Measures the letters.</param>
/// <param name="MeasurePicture">Gives the size of a picture in the unit of the page.</param>
/// <param name="Width">The width of the page.</param>
/// <param name="ViewHeight">How much of the page shows at once.</param>
internal sealed record ReadingLook(
    IManualLetters Letters, Func<ManualPage, PictureText, (float Width, float Height)> MeasurePicture, float Width, float ViewHeight);

/// <summary>What the pages say that is not in the manual.</summary>
/// <param name="Contents">The heading of the list of all pages.</param>
/// <param name="Question">The question before an address on the web is opened.</param>
/// <param name="Yes">The answer that opens it.</param>
/// <param name="No">The answer that does not.</param>
internal sealed record ReadingTexts(string Contents, string Question, string Yes, string No);

/// <summary>A table that a program puts into its manual, such as the keys that the player chose.</summary>
/// <param name="Heading">The name of the heading below which it is. Without such a heading, it is at the top of the first page.</param>
/// <param name="Title">What stands above the table.</param>
/// <param name="Table">The table.</param>
internal sealed record ExtraTable(string Heading, string Title, TableBlock Table);

/// <summary>What the player does in one step.</summary>
internal readonly record struct ReadingInput
{
    /// <summary>Whether the key for up is held. The page repeats it by itself.</summary>
    public bool IsUpDown { get; init; }

    public bool IsDownDown { get; init; }

    /// <summary>
    /// How often the key for down was pressed, or that for up when it is below 0. This is for keys that the system repeats, instead of the two above.
    /// </summary>
    public int Presses { get; init; }

    /// <summary>How many screens to go down, or up when it is below 0.</summary>
    public int Screens { get; init; }

    public bool IsPreviousPressed { get; init; }

    public bool IsNextPressed { get; init; }

    public bool IsSelectPressed { get; init; }

    public bool IsBackPressed { get; init; }

    /// <summary>How far the wheel turned. Above 0 is away from the player, which shows what is above.</summary>
    public float WheelTurn { get; init; }

    /// <summary>Where the mouse is from the top left corner of what shows of the page, or null when it is somewhere else.</summary>
    public System.Numerics.Vector2? Pointer { get; init; }

    public bool HasPointerMoved { get; init; }

    public bool IsClicked { get; init; }
}

/// <summary>What came of it.</summary>
/// <param name="HasMoved">Whether something else shows or is selected.</param>
/// <param name="HasChosen">Whether a link was followed.</param>
/// <param name="IsLeaving">Whether the player wants to leave the manual.</param>
/// <param name="AddressToOpen">The address on the web that the player wants to see, or null.</param>
internal readonly record struct ReadingResponse(bool HasMoved, bool HasChosen, bool IsLeaving, string? AddressToOpen);
