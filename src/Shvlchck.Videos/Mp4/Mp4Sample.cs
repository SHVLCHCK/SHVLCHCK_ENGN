// 261230_code
// 261230_documentation
namespace Shvlchck.Videos.Mp4;

/// <summary>One picture or one short piece of sound, still compressed, and where it is in the file.</summary>
/// <param name="Offset">Where its bytes begin.</param>
/// <param name="Length">How many bytes it has.</param>
/// <param name="Start">When it begins, in units of the track.</param>
internal readonly record struct Mp4Sample(int Offset, int Length, long Start);
