// 261228_code
// 261228_documentation
namespace Shvlchck.Figures;

/// <summary>Who speaks in a <see cref="FigureGroup"/> now. Without a speaker, nobody does.</summary>
/// <param name="Speaker">The name of who speaks, or null when nobody does.</param>
/// <param name="Feeling">The feeling of what is said, by its name in the <see cref="FacesFile"/>, or null.</param>
/// <param name="MouthOpenness">
/// How open the mouth of the speaker is, from 0 to 1. A game with voices takes it from <c>SpeechPlayer.MouthOpenness</c>, and one without
/// can let it follow the letters that appear.
/// </param>
public readonly record struct FigureSpeech(string? Speaker, string? Feeling = null, float MouthOpenness = 0f);
