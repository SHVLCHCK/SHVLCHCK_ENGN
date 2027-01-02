// 261229_code
// 270101_documentation
namespace Shvlchck.Core;

/// <summary>Describes one value in a data file, and says what is allowed. Every property of a data type needs it.</summary>
/// <remarks>
/// The JSON schema and the error messages are made from this.<br/>
/// On a list, the limits are for each value in the list.
/// </remarks>
/// <param name="description">What the value means, with its unit if it has one.</param>
[AttributeUsage(AttributeTargets.Property)]
public sealed class DataValueAttribute(string description) : Attribute
{
    /// <summary>Gets what the value means.</summary>
    public string Description { get; } = description;

    /// <summary>Gets or sets the smallest number allowed. Leave it out for no limit.</summary>
    public double Minimum { get; set; } = double.NaN;

    /// <summary>Gets or sets the largest number allowed. Leave it out for no limit.</summary>
    public double Maximum { get; set; } = double.NaN;

    /// <summary>Gets or sets a regular expression that text must match. Set <see cref="PatternMeaning"/> too.</summary>
    public string? Pattern { get; set; }

    /// <summary>
    /// Gets or sets what the pattern allows, in words that fit after "It must be", such as "three numbers with dots
    /// between them, such as 0.1.0".
    /// </summary>
    public string? PatternMeaning { get; set; }

    /// <summary>
    /// Gets or sets the kind of file that the text names, such as ".png". The file must be in the data folder, and the
    /// text is its path from there, such as "art/ball.png". Where a ".png" can be, a ".jpg" can be too.
    /// </summary>
    public string? FileExtension { get; set; }

    /// <summary>
    /// Gets or sets another kind of file that the text can name instead, such as ".json" for a sound that is made while it plays. It
    /// needs <see cref="FileExtension"/> too.
    /// </summary>
    public string? OtherFileExtension { get; set; }

    /// <summary>
    /// Gets or sets whether an <see cref="Amount"/> can use a curve. Say it only for a value that can change while something goes on.
    /// </summary>
    public bool CanUseCurve { get; set; }

    /// <summary>
    /// Gets or sets whether a voice says the text aloud. The check command then warns about words that the voice cannot know.
    /// </summary>
    /// <remarks>
    /// The voice is the one that a value with <see cref="IsVoiceName"/> names in the same group, or in the closest group around it.
    /// </remarks>
    public bool IsSpoken { get; set; }

    /// <summary>
    /// Gets or sets whether the text is the name of a voice. The check command then looks whether the voices file of the game has it.
    /// </summary>
    /// <remarks>
    /// When several values of a group have it, the last one that a file gives counts for the lines. The ones before it name who speaks,
    /// and a game without a voices file can name them too.
    /// </remarks>
    public bool IsVoiceName { get; set; }
}
