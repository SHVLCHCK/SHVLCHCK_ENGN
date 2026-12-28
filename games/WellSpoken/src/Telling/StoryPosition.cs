// 261227_code
// 261227_documentation
namespace Shvlchck.Games.WellSpoken.Telling;

/// <summary>A part of a scene that the story went through.</summary>
/// <param name="Scene">The scene.</param>
/// <param name="Part">The part.</param>
/// <param name="Answer">
/// What was chosen after it, as the number in the list of the file and from 0. It is null without a choice, and for the part where the story
/// is now.
/// </param>
internal readonly record struct StoryVisit(string Scene, string Part, int? Answer = null);

/// <summary>
/// Where the story is: the way that led there, and the line in the last part. Everything else follows from it, such as the facts, who is on
/// the stage and what was said. So they can never contradict each other, also after going back or after loading.
/// </summary>
/// <param name="Visits">The parts in the order in which they were read. There is at least one.</param>
/// <param name="Line">The line of the last part, from 0.</param>
internal sealed record StoryPosition(IReadOnlyList<StoryVisit> Visits, int Line)
{
    /// <summary>The facts that were there before the story began, from the jar of the story before.</summary>
    public IReadOnlyList<string> FoundFacts { get; init; } = [];
}
