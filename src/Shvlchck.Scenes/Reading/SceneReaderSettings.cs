// 270101_code
// 261228_documentation
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Scenes;

/// <summary>How long a finished line stays when the story goes on by itself, for data files.</summary>
public sealed record SelfReadingSettings
{
    /// <summary>Gets the pause after every line, in seconds. It begins when the voice is silent.</summary>
    [DataValue("The pause after every line, in seconds. It begins when the voice is silent.", Minimum = 0, Maximum = 60)]
    public required float SecondsAfterLine { get; init; }

    /// <summary>Gets the pause for each letter of a text that nobody speaks, in seconds, because it appears faster than it can be read.</summary>
    [DataValue(
        "The pause for each letter of a text that nobody speaks, in seconds, because it appears faster than it can be read.",
        Minimum = 0,
        Maximum = 5)]
    public required float SecondsPerSilentLetter { get; init; }
}

/// <summary>What a <see cref="SceneReader"/> needs from the game. Only the first four are needed for a story that can be read.</summary>
public sealed record SceneReaderSettings
{
    /// <summary>Gets how the box with the words looks. It has to be one of those with which the story was loaded, so that every text fits.</summary>
    public required ConversationStyle Box { get; init; }

    /// <summary>Gets the font of the box. One without a graphics card is enough, because the reader only measures with it.</summary>
    public required Font Font { get; init; }

    /// <summary>Gets how long a line stays when the story goes on by itself.</summary>
    public required SelfReadingSettings SelfReading { get; init; }

    /// <summary>Gets how often <see cref="SceneReader.Step"/> is called in a second, as in the <c>game.json</c> of the game.</summary>
    public required int StepsPerSecond { get; init; }

    /// <summary>Gets how long each line shows while lines are skipped that were read before, in seconds.</summary>
    public float SecondsPerSkippedLine { get; init; } = 0.1f;

    /// <summary>Gets which lines the player has read, or null in a game without skipping.</summary>
    public ReadLines? ReadLines { get; init; }

    /// <summary>Gets what says the lines aloud, or null in a game without voices.</summary>
    public ILineSpeaker? Speaker { get; init; }

    /// <summary>Gets what plays the sounds of directions and does those of the game, or null for silent ones.</summary>
    public IDirectionHandler? Directions { get; init; }
}
