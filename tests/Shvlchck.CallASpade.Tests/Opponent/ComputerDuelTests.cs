// 261227_code
// 261227_documentation
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Measuring;

namespace Shvlchck.CallASpade.Tests.Opponent;

/// <summary>Who plays in a measured duel. Null plays anything that is allowed.</summary>
internal sealed record DuelContest(ComputerLevel? First, ComputerLevel? Second);

/// <summary>How a measured duel ended.</summary>
internal sealed record DuelResult(bool HasFirstWon, bool HasBeginnerWon, bool IsOver);

/// <summary>Lets the computer play whole duels against itself.</summary>
public sealed class ComputerDuelTests
{
    public static TheoryData<int> Guests => [.. Enumerable.Range(0, TestFiles.Game.Guests.Count)];

    [Theory]
    [MemberData(nameof(Guests))]
    public void TheSameNumberGivesTheSameDuelWithTheCardsOfEveryGuest(int guest)
    {
        foreach (ComputerLevel level in Enum.GetValues<ComputerLevel>())
        {
            List<DuelCommand> first = PlayDuel(guest, level, seed: 11);
            List<DuelCommand> second = PlayDuel(guest, level, seed: 11);

            Assert.Equal(first, second);
            Assert.NotEqual(first, PlayDuel(guest, level, seed: 12));
        }
    }

    /// <summary>
    /// A quick look and no balancing: it finds mistakes in how the computer thinks, so its limits are wide. The cards of the first guest
    /// are in the deck.
    /// </summary>
    [Fact]
    public void AQuickLookFindsNothingStrange()
    {
        DuelContest carefulAgainstBeginner = new(ComputerLevel.Hard, ComputerLevel.Easy);
        DuelContest carefulAgainstNormal = new(ComputerLevel.Hard, ComputerLevel.Normal);
        DuelContest normalAgainstBeginner = new(ComputerLevel.Normal, ComputerLevel.Easy);
        DuelContest anythingAgainstCareful = new(null, ComputerLevel.Hard);
        DuelContest equal = new(ComputerLevel.Hard, ComputerLevel.Hard);
        Measurement<DuelContest, DuelResult> measurement = new(
            [carefulAgainstBeginner, carefulAgainstNormal, normalAgainstBeginner, anythingAgainstCareful, equal],
            gamesOfEach: 100,
            PlayMeasured,
            cores: Math.Max(Environment.ProcessorCount / 2, 1));

        MeasuredGames<DuelContest, DuelResult> games = measurement.Finish();

        int[] wins = [.. new[] { carefulAgainstBeginner, carefulAgainstNormal, normalAgainstBeginner, anythingAgainstCareful }
            .Select(contest => games[contest].Count(game => game.HasFirstWon))];
        int beginnerWins = games[equal].Count(game => game.HasBeginnerWon);
        TestContext.Current.TestOutputHelper?.WriteLine(
            $"Of 100: careful {wins[0]} against easy and {wins[1]} against normal, normal {wins[2]} against easy, anything {wins[3]} "
                + $"against careful, whoever begins {beginnerWins}.");
        Assert.All(games.All, game => Assert.True(game.IsOver));
        Assert.True(wins[0] > 60, $"The careful one won only {wins[0]} of 100 against the beginner.");
        Assert.True(wins[1] > 50, $"The careful one won only {wins[1]} of 100 against the normal one.");
        Assert.True(wins[2] > 50, $"The normal one won only {wins[2]} of 100 against the beginner.");
        Assert.True(wins[3] < 10, $"Somebody who plays anything won {wins[3]} of 100.");
        Assert.InRange(beginnerWins, 30, 70);
    }

    private static List<DuelCommand> PlayDuel(int guest, ComputerLevel level, int seed)
    {
        DuelSetup setup = TestFiles.Game.Setups[guest];
        Duel duel = Duel.Deal(setup, seed, Side.Near);
        List<DuelCommand> commands = SimulatedPlayer.PlayToTheEnd(
            duel, new SimulatedPlayer(setup, Side.Near, level, seed + 1000), new SimulatedPlayer(setup, Side.Far, level, seed + 2000));
        Assert.True(duel.IsOver);
        return commands;
    }

    private static DuelResult PlayMeasured(DuelContest contest, int number)
    {
        // The two change places after every duel.
        DuelSetup setup = TestFiles.Game.Setups[0];
        Side beginner = (Side)(number % 2);
        Side first = (Side)(number / 2 % 2);
        Duel duel = Duel.Deal(setup, number, beginner);
        SimulatedPlayer near = new(setup, Side.Near, first == Side.Near ? contest.First : contest.Second, number + 1000);
        SimulatedPlayer far = new(setup, Side.Far, first == Side.Far ? contest.First : contest.Second, number + 2000);

        SimulatedPlayer.PlayToTheEnd(duel, near, far);

        return new DuelResult(duel.Winner == first, duel.Winner == beginner, duel.IsOver);
    }
}
