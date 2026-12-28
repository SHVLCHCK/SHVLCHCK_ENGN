// 261228_code
// 261228_documentation
namespace Shvlchck.Figures;

/// <summary>Somebody who can be in a <see cref="FigureGroup"/>, or something that others look at.</summary>
public sealed record FigureMember
{
    /// <summary>
    /// Gets the pictures of the person, or null for something else, such as a jar with a voice. Then the group only says how much it is there and
    /// how bright it is, and the game draws it.
    /// </summary>
    public FigureFile? Figure { get; init; }

    /// <summary>Gets how much room they take from side to side, in the unit of the stage. Others step aside for it. Only people need it.</summary>
    public float Room { get; init; }

    /// <summary>Gets who is in front of whom. A higher number is nearer to the player.</summary>
    public int Depth { get; init; }

    /// <summary>
    /// Gets the height at which others look, in pixels above the lower edge. A person has <see cref="FigureFile.EyesY"/> instead, so only
    /// something without a figure needs it.
    /// </summary>
    public float EyesY { get; init; }
}

/// <summary>The stage on which a <see cref="FigureGroup"/> stands, from left to right.</summary>
public sealed record FigureStage
{
    /// <summary>Gets how wide it is, in a unit of your own, such as 1280 for places in a picture of that width. All places are in this unit.</summary>
    public required float Width { get; init; }

    /// <summary>Gets how many of these units one pixel of a person's picture is wide.</summary>
    public float UnitsPerPixel { get; init; } = 1f;

    /// <summary>Gets how bright everybody is who does not speak while somebody does. 1 is as bright as the speaker, and 0 is black.</summary>
    public float BrightnessOfListeners { get; init; } = 0.72f;
}

/// <summary>Where somebody stands in a <see cref="FigureGroup"/>, and what they do beside speaking.</summary>
/// <param name="Name">Who it is, by the name that the group got.</param>
/// <param name="Place">Where their middle is, from the left edge and in the unit of the stage. When it gets narrow, people step aside.</param>
/// <param name="LooksAt">At whom they look, by the name, or null to look at whoever speaks.</param>
/// <param name="Feeling">What their face shows, by the name in the <see cref="FacesFile"/>, or null for the feeling of what they say.</param>
public readonly record struct FigurePlace(string Name, float Place, string? LooksAt = null, string? Feeling = null);
