// 261227_code
// 261227_documentation
namespace Shvlchck.Measuring;

/// <summary>All games that a <see cref="Measurement{TContest, TResult}"/> has played.</summary>
/// <typeparam name="TContest">What the program calls a contest.</typeparam>
/// <typeparam name="TResult">What is remembered about one game.</typeparam>
public sealed class MeasuredGames<TContest, TResult>
    where TContest : notnull
{
    private readonly Dictionary<TContest, IReadOnlyList<TResult>> games;

    internal MeasuredGames(Dictionary<TContest, IReadOnlyList<TResult>> games)
    {
        this.games = games;
        Count = games.Values.Min(played => played.Count);
    }

    /// <summary>Gets how many games of each contest were played.</summary>
    public int Count { get; }

    /// <summary>Gets the games of all contests.</summary>
    public IEnumerable<TResult> All => games.Values.SelectMany(played => played);

    /// <summary>Gets the games of a contest. The one with the number 1 is the first.</summary>
    /// <param name="contest">A contest that was played.</param>
    /// <returns>The games, in the order of their numbers.</returns>
    public IReadOnlyList<TResult> this[TContest contest] => games[contest];
}
