// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Balance.Playing;
using Shvlchck.Games.TurnedEarth.Balance.Players;

namespace Shvlchck.Games.TurnedEarth.Balance.Measuring;

/// <summary>Plays all battles of some contests, on several processor cores.</summary>
/// <param name="contests">The contests.</param>
/// <param name="battlesOfEach">How many battles of each contest to play.</param>
/// <param name="stepsFromStart">How many steps away from their tile everybody can begin.</param>
/// <param name="testPlayers">Makes the players.</param>
/// <param name="cores">How many battles to play at the same time.</param>
internal sealed class Measurement(IReadOnlyList<Contest> contests, int battlesOfEach, int stepsFromStart, TestPlayers testPlayers, int cores)
{
    /// <summary>How many battles of each contest are enough to say how long all of them will take.</summary>
    private const int BattlesForEstimate = 12;

    private readonly PlayedBattle[][] battles = [.. contests.Select(_ => new PlayedBattle[battlesOfEach])];
    private int playedOfEach;

    /// <summary>Plays the first battles of each contest, which count too, and says how long the others will take.</summary>
    public TimeSpan Begin()
    {
        Play(Math.Min(BattlesForEstimate, battlesOfEach));
        double secondsOfEach = battles.Sum(played => played.Take(playedOfEach).Average(battle => battle.Seconds));
        return TimeSpan.FromSeconds(secondsOfEach * (battlesOfEach - playedOfEach) / cores);
    }

    /// <summary>Plays all battles that are left.</summary>
    /// <returns>Every battle in the order of the numbers, whichever core played it.</returns>
    public Results Finish()
    {
        Play(battlesOfEach);
        return new Results(contests.Index().ToDictionary(contest => contest.Item.Name, contest => (IReadOnlyList<PlayedBattle>)battles[contest.Index]));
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
            battles[contest][place] = BattlePlay.Play(contests[contest], place + 1, stepsFromStart, testPlayers).Result;
        });
        playedOfEach = upTo;
    }
}
