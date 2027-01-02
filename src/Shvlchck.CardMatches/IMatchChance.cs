// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>Everything in a match that is up to chance: who begins, and how decks are shuffled. A game usually gives only a seed.</summary>
/// <remarks>Give a match one of your own to say what chance brings, such as in a test or for a first match that teaches the game.</remarks>
public interface IMatchChance
{
    /// <summary>Chooses one of some things. It is asked only when there are at least two.</summary>
    /// <remarks>
    /// To shuffle a deck, a match asks once for each place, from the top card down to the second one from below. The answer is the place, counted
    /// from below, with which that card changes.
    /// </remarks>
    /// <param name="count">How many things there are.</param>
    /// <returns>A number from 0 to one below <paramref name="count"/>.</returns>
    int Choose(int count);
}

/// <summary>Chance that follows from a seed.</summary>
internal sealed class SeededChance(int seed) : IMatchChance
{
    private readonly RandomNumbers random = new(seed);

    public int Choose(int count)
    {
        return random.NextInteger(0, count - 1);
    }
}
