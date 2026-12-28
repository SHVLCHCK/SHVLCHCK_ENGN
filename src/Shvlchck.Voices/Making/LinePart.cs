// 261227_code
// 261227_documentation
namespace Shvlchck.Voices.Making;

/// <summary>A part of a line, such as a letter, a sound or a pause.</summary>
/// <param name="TextStart">Where its word or character begins in the text.</param>
/// <param name="Start">Its first sample in the line.</param>
/// <param name="Length">How many samples it has.</param>
/// <param name="Openness">How open the mouth is for it, from 0 to 1.</param>
internal readonly record struct LinePart(int TextStart, int Start, int Length, float Openness)
{
    public int End => Start + Length;
}
