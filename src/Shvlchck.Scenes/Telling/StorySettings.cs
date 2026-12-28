// 261228_code
// 261228_documentation
using Shvlchck.Conversations;

namespace Shvlchck.Scenes;

/// <summary>What a <see cref="Story"/> has to know about the game around it.</summary>
/// <remarks>
/// Give it the names of everything that a scene can ask for. Then a wrong name in a scene is reported when the game starts, and not when a player
/// gets there. A list that stays null is not checked.
/// </remarks>
public sealed record StorySettings
{
    /// <summary>Gets everybody who can speak and be on the stage, by the names that the scenes use.</summary>
    public required IReadOnlyDictionary<string, SceneCastMember> Cast { get; init; }

    /// <summary>
    /// Gets all looks of the words that a player can choose, such as usual and large ones. Every text of the story has to fit into each of
    /// them. Loading a story needs at least one.
    /// </summary>
    public IReadOnlyList<SceneLook> Looks { get; init; } = [];

    /// <summary>Gets the rules for what no scene can say with facts alone.</summary>
    public IReadOnlyList<StoryRule> Rules { get; init; } = [];

    /// <summary>
    /// Gets the facts that a story can begin with because the game says so, such as something that happened in the world around the scenes. See
    /// <see cref="StoryProgress.Begin"/>. Without this list, a scene that asks for them would be reported.
    /// </summary>
    public IReadOnlyList<string> StartingFacts { get; init; } = [];

    /// <summary>
    /// Gets what a story leaves behind for the next one, or null for nothing. It gets a fact from the end of a story and gives the fact that
    /// the next one begins with, or null when this one is forgotten. The names should differ, because the same thing can happen again.
    /// </summary>
    public Func<string, string?>? FindFactForNextStory { get; init; }

    /// <summary>
    /// Gets the names of all places, or null in a game whose scenes never change the place. With places, every scene has to begin with one.
    /// </summary>
    public IReadOnlyCollection<string>? Places { get; init; }

    /// <summary>Gets the names of all sounds for <see cref="StageDirection.PlaySound"/>, or null.</summary>
    public IReadOnlyCollection<string>? Sounds { get; init; }

    /// <summary>Gets the names of all voices, or null.</summary>
    public IReadOnlyCollection<string>? Voices { get; init; }

    /// <summary>Gets the names of all feelings with which a line can be said, or null.</summary>
    public IReadOnlyCollection<string>? Feelings { get; init; }

    /// <summary>Gets the names of all feelings that a face can show, for <see cref="StageDirection.Feels"/>, or null.</summary>
    public IReadOnlyCollection<string>? Faces { get; init; }
}

/// <summary>A way in which the words of a story can look.</summary>
/// <param name="Box">The box with the words.</param>
/// <param name="SaidPage">The page with everything that was said, or null in a game without one.</param>
/// <param name="Name">What a mistake calls it, such as "large words", or null for the usual one.</param>
public sealed record SceneLook(ConversationStyle Box, SaidPageStyle? SaidPage = null, string? Name = null);
