// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Balance.Playing;

namespace Shvlchck.Games.TurnedEarth.Balance.Measuring;

/// <summary>All battles that were played, by the name of their contest. The battle with the number 1 is the first of each list.</summary>
internal sealed class Results(IReadOnlyDictionary<string, IReadOnlyList<PlayedBattle>> battles)
{
    /// <summary>How many battles of each contest were played.</summary>
    public int Count { get; } = battles.Values.Min(played => played.Count);

    public IEnumerable<PlayedBattle> All => battles.Values.SelectMany(played => played);

    public IReadOnlyList<PlayedBattle> this[Contest contest] => battles[contest.Name];
}
