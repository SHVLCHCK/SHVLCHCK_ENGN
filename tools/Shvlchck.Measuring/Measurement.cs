// 261227_code
// 261227_documentation
using System.Diagnostics;

namespace Shvlchck.Measuring;

/// <summary>Plays numbered games of some contests, on several processor cores.</summary>
/// <remarks>
/// A contest says who plays what. Together with a number, it must say exactly what happens, so that somebody can play one game again
/// to look at it. So make all random numbers of a game from its number, and share nothing between two games that changes.
/// </remarks>
/// <typeparam name="TContest">What the program calls a contest. Two that are equal count as the same one.</typeparam>
/// <typeparam name="TResult">What is remembered about one game.</typeparam>
public sealed class Measurement<TContest, TResult>
    where TContest : notnull
{
    /// <summary>How many games of each contest are enough to say how long all of them will take.</summary>
    private const int GamesForEstimate = 12;

    private readonly IReadOnlyList<TContest> contests;
    private readonly int gamesOfEach;
    private readonly Func<TContest, int, TResult> play;
    private readonly int cores;
    private readonly TResult[][] results;
    private readonly double[][] seconds;
    private int playedOfEach;

    /// <summary>Prepares a measurement. Nothing is played yet.</summary>
    /// <param name="contests">The contests, each of them once.</param>
    /// <param name="gamesOfEach">How many games of each contest to play. A thousand make a share sure to about 3 of 100.</param>
    /// <param name="play">
    /// Plays one game from its beginning to its end, and says how it went. It gets the contest and the number of the game, which
    /// begins at 1. Several processor cores call it at the same time.
    /// </param>
    /// <param name="cores">How many games to play at the same time.</param>
    /// <exception cref="ArgumentException">Thrown when there is no contest, or the same one twice.</exception>
    public Measurement(IReadOnlyList<TContest> contests, int gamesOfEach, Func<TContest, int, TResult> play, int cores)
    {
        ArgumentNullException.ThrowIfNull(contests);
        ArgumentNullException.ThrowIfNull(play);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(gamesOfEach);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cores);

        if (contests.Count == 0 || contests.Distinct().Count() < contests.Count)
        {
            throw new ArgumentException("There must be at least one contest, and each of them only once.", nameof(contests));
        }

        this.contests = contests;
        this.gamesOfEach = gamesOfEach;
        this.play = play;
        this.cores = cores;
        results = [.. contests.Select(_ => new TResult[gamesOfEach])];
        seconds = [.. contests.Select(_ => new double[gamesOfEach])];
    }

    /// <summary>Plays the first games of each contest, which count too, and says how long the others will take.</summary>
    /// <returns>About how long <see cref="Finish"/> takes.</returns>
    public TimeSpan Begin()
    {
        Play(Math.Max(Math.Min(GamesForEstimate, gamesOfEach), playedOfEach));
        double secondsOfEach = seconds.Sum(games => games.Take(playedOfEach).Average());
        return TimeSpan.FromSeconds(secondsOfEach * (gamesOfEach - playedOfEach) / cores);
    }

    /// <summary>Plays all games that are left. It also works without <see cref="Begin"/>.</summary>
    /// <returns>Every game in the order of the numbers, whichever core played it.</returns>
    public MeasuredGames<TContest, TResult> Finish()
    {
        Play(gamesOfEach);
        return new MeasuredGames<TContest, TResult>(
            contests.Index().ToDictionary(contest => contest.Item, contest => (IReadOnlyList<TResult>)results[contest.Index]));
    }

    private void Play(int upTo)
    {
        int first = playedOfEach;
        int count = (upTo - first) * contests.Count;

        // The contests take turns, so that the slow ones do not come together at the end.
        Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = cores }, index =>
        {
            int contest = index % contests.Count;
            int place = first + (index / contests.Count);
            long start = Stopwatch.GetTimestamp();
            results[contest][place] = play(contests[contest], place + 1);
            seconds[contest][place] = Stopwatch.GetElapsedTime(start).TotalSeconds;
        });
        playedOfEach = upTo;
    }
}
