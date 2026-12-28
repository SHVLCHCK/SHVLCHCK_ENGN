// 261228_code
// 261228_documentation
namespace Shvlchck.Scenes;

/// <summary>
/// Sets a fact when other facts are right, for what no scene can say, such as "at least three of the five". It counts at once whenever a
/// fact is set.
/// </summary>
/// <param name="Sets">The fact that it sets.</param>
/// <param name="Reads">
/// All facts that <paramref name="IsFulfilled"/> asks for. <see cref="StoryExplorer"/> remembers only facts that still matter, and this is how
/// it knows them.
/// </param>
/// <param name="IsFulfilled">Says whether the facts are right. It must ask for nothing else, because it is asked again after loading.</param>
public sealed record StoryRule(string Sets, IReadOnlyList<string> Reads, Func<IReadOnlySet<string>, bool> IsFulfilled);
