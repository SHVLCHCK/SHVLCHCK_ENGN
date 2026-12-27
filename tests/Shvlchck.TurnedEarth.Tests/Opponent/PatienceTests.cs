// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Opponent;
using Shvlchck.Games.TurnedEarth.Rules;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests.Opponent;

/// <summary>Everybody dares more after some rounds, so that a few careful people who are left do not go around each other forever.</summary>
public sealed class PatienceTests
{
    [Theory]
    [InlineData(1, 100)]
    [InlineData(10, 100)]
    [InlineData(11, 75)]
    [InlineData(13, 25)]
    [InlineData(14, 0)]
    [InlineData(1000, 0)]
    public void CautionGoesAwayRoundByRound(int round, int expected)
    {
        JudgeSettings settings = CreateSettings(patientRounds: 10, lostEachRound: 25);

        Assert.Equal(expected, settings.GetCautionLeft(round));
        Assert.Equal(100, (settings with { CautionLostEachRound = 0 }).GetCautionLeft(round));
    }

    /// <summary>Whoever comes closer first is struck first and is out, so nobody who is patient ever does it.</summary>
    [Fact]
    public void TwoWhoWaitForEachOtherFightInTheEnd()
    {
        Assert.Null(PlayDuel(CreateSettings(patientRounds: 5, lostEachRound: 0)));
        Assert.NotNull(PlayDuel(CreateSettings(patientRounds: 5, lostEachRound: 25)));
    }

    private static Side? PlayDuel(JudgeSettings settings)
    {
        Battle battle = Create(
            """
            .........
            a.......B
            .........
            """,
            Somebody("a", hearts: 2),
            Somebody("B", hearts: 2));
        ComputerBattle computers = new(battle, judgeSettings: settings);

        while (battle.Winner is null && battle.Round <= 30)
        {
            computers.PlayTurn(ComputerBattle.GetSettings(ComputerLevel.Normal));
        }

        return battle.Winner;
    }

    /// <summary>Everybody is as careful as the smith of the real game.</summary>
    private static JudgeSettings CreateSettings(int patientRounds, int lostEachRound)
    {
        PieceWeights weights = TestFiles.Game.Planning.Pieces["smith"].ToWeights();
        return TestFiles.Game.Planning.ToJudgeSettings() with
        {
            PatientRounds = patientRounds,
            CautionLostEachRound = lostEachRound,
            Pieces = new Dictionary<string, PieceWeights> { ["a"] = weights, ["B"] = weights },
        };
    }
}
