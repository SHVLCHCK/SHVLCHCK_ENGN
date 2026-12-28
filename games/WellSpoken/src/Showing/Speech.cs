// 261228_code
// 261228_documentation
namespace Shvlchck.Games.WellSpoken.Showing;

/// <summary>What is said now.</summary>
/// <param name="Speaker">Who speaks, by the name in <c>cast.json</c>, or null when nobody does.</param>
/// <param name="Feeling">The feeling of the line, or null.</param>
/// <param name="MouthOpenness">How open the mouth of the speaker is, from 0 to 1.</param>
internal readonly record struct Speech(string? Speaker, string? Feeling = null, float MouthOpenness = 0f);
