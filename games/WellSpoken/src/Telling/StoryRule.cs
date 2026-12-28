// 261227_code
// 261227_documentation
namespace Shvlchck.Games.WellSpoken.Telling;

/// <summary>
/// Sets a fact when other facts are right, for what no scene can say, such as "at least three of the five". It counts at once whenever a
/// fact is set.
/// </summary>
/// <param name="Sets">The fact that it sets.</param>
/// <param name="Reads">
/// All facts that <paramref name="IsFulfilled"/> asks for. The reader that tries every way remembers only facts that still matter, and this
/// is how it knows them.
/// </param>
/// <param name="IsFulfilled">Says whether the facts are right.</param>
internal sealed record StoryRule(string Sets, IReadOnlyList<string> Reads, Func<IReadOnlySet<string>, bool> IsFulfilled)
{
    /// <summary>The rules of the story. The first scene needs none.</summary>
    public static IReadOnlyList<StoryRule> All { get; } = [];
}
