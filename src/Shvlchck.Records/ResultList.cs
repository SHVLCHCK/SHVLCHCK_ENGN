// 261230_code
// 261230_documentation
namespace Shvlchck.Records;

/// <summary>The results of one part of a list, with the best one first.</summary>
internal sealed class ResultList
{
    private readonly RecordListEntry entry;
    private readonly List<GameResult> results;

    /// <param name="entry">What is better, and how many are kept.</param>
    /// <param name="results">The results so far, in any order. Of equal ones, the first stays ahead.</param>
    public ResultList(RecordListEntry entry, IEnumerable<GameResult> results)
    {
        this.entry = entry;

        // Both ways to sort keep equal results in their order.
        IEnumerable<GameResult> sorted = entry.Better == BetterResult.More
            ? results.OrderByDescending(result => result.Value)
            : results.OrderBy(result => result.Value);
        this.results = [.. sorted.Take(entry.Count)];
    }

    public IReadOnlyList<GameResult> Results => results;

    /// <summary>Adds a result if it is good enough.</summary>
    /// <returns>Its place, where 0 is the best, or null when it is not in the list.</returns>
    public int? Add(GameResult result)
    {
        int place = results.TakeWhile(kept => !IsBetter(result.Value, kept.Value)).Count();

        if (place >= entry.Count)
        {
            return null;
        }

        results.Insert(place, result);

        if (results.Count > entry.Count)
        {
            results.RemoveAt(entry.Count);
        }

        return place;
    }

    private bool IsBetter(double value, double other)
    {
        return entry.Better == BetterResult.More ? value > other : value < other;
    }
}
