// 261227_code
// 261227_documentation
namespace Shvlchck.Voices;

/// <summary>A word of a line, with the time when the voice begins to say it.</summary>
/// <remarks>
/// A word is everything between two spaces, with its commas and quotation marks. One without a sound, such as a dash, begins when
/// the voice reaches its place.
/// </remarks>
/// <param name="Start">The place of its first character in the text, counted from 0.</param>
/// <param name="Length">How many characters it has.</param>
/// <param name="Seconds">When it begins, in seconds after the start of the line.</param>
public readonly record struct SpokenWord(int Start, int Length, float Seconds)
{
    /// <summary>Gets the place after its last character.</summary>
    public int End => Start + Length;
}
