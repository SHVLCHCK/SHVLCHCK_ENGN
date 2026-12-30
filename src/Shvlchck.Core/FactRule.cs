// 261230_code
// 261230_documentation
namespace Shvlchck.Core;

/// <summary>
/// One way in which facts can come to be set: once all of <see cref="Needs"/> are set, <see cref="Sets"/> can be set. A fact is a name,
/// such as <c>met-the-baker</c>. Conversations and quests say their ways with this, so that a check can find out what a player can reach.
/// </summary>
/// <param name="Needs">The facts that have to be set before. None means that it can happen at once.</param>
/// <param name="Sets">The facts that are set then.</param>
public sealed record FactRule(IReadOnlyList<string> Needs, IReadOnlyList<string> Sets);
