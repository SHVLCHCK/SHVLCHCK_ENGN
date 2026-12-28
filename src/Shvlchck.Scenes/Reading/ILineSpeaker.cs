// 261228_code
// 261228_documentation
namespace Shvlchck.Scenes;

/// <summary>
/// Says the lines of a story aloud. A game with voices writes a small class for it around its <c>SpeechPlayer</c>, which knows the voices,
/// feelings and echoes of that game. So scenes need no voices, and voices need no scenes.
/// </summary>
public interface ILineSpeaker
{
    /// <summary>Gets whether a voice can be heard now.</summary>
    bool IsSpeaking { get; }

    /// <summary>
    /// Gets how many characters of the line have begun, for showing its words together with the voice. When the voice has come to its end, it is
    /// at least the length of the line.
    /// </summary>
    int CharactersBegun { get; }

    /// <summary>Says a line in place of the one before.</summary>
    /// <param name="line">The line. Its voice is <see cref="StoryLine.Voice"/>, or that of <see cref="StoryLine.Who"/>.</param>
    /// <param name="place">Where it is said, such as for its echo, or null without places.</param>
    /// <returns>True when a voice begins. False for a line that stays silent. Then its words appear with the speed of the box.</returns>
    bool Say(StoryLine line, string? place);

    /// <summary>Lets the voice fade, because the player goes on.</summary>
    void Stop();
}
