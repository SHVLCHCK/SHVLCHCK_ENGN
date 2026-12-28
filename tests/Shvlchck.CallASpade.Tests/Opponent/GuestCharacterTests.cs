// 261227_code
// 261227_documentation
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Games.CallASpade.Rules;

namespace Shvlchck.CallASpade.Tests.Opponent;

/// <summary>Checks that each thing that a guest can care about changes how good a situation is, in the right direction.</summary>
public sealed class GuestCharacterTests
{
    private static readonly JudgeWeights Plain = new(Honey: 100, ReachPercent: 0, Won: 1000);

    [Fact]
    public void EachGuestCaresAboutSomethingElse()
    {
        Assert.Equal(5, TestFiles.Game.Guests.Select(guest => guest.Weights).Distinct().Count());
    }

    [Fact]
    public void WhoLikesToDigCountsADugHole()
    {
        Duel duel = Duel.Deal(TestFiles.Game.Setups[0], seed: 3, Side.Near);
        int before = Judge(duel, Plain with { DigPercent = 50 }).Character;

        PlaySomethingThatDigs(duel);

        Assert.True(Judge(duel, Plain with { DigPercent = 50 }).Character > before);
        Assert.Equal(0, Judge(duel, Plain).Character);
    }

    [Fact]
    public void WhoKeepsCardsCountsTheSpecialOnesInTheirHand()
    {
        // The prepared deal gives the player in front a heap and a honey cake.
        Duel duel = PreparedDeal.Deal(TestFiles.Game.Setups[0], TestFiles.Game.Lesson);

        Assert.Equal(200, Judge(duel, Plain with { KeepPercent = 100 }).Character);
    }

    [Fact]
    public void WhoLovesDeepTreasuresFearsToLeaveOneMore()
    {
        DuelSetup setup = TestFiles.Game.Setups[0];
        Duel duel = Duel.Deal(setup, seed: 3, Side.Near);
        SideView view = new(setup, Side.Near);

        // Dig until a deep treasure is within reach of one card.
        for (int count = 0; count < 40 && !duel.IsOver; count++)
        {
            view.Update(duel);

            if (Enumerable.Range(0, Duel.HoleCount).Any(hole => view.GetHole(hole) is { Depth: >= 11, Left: <= 6 } && view.IsOpen(hole)))
            {
                break;
            }

            PlaySomethingThatDigs(duel);
        }

        JudgeWeights careful = Plain with { ReachPercent = 50 };
        int reach = Judge(duel, careful).Reach;
        int greedyReach = Judge(duel, careful with { DeepPercent = 100 }).Reach;

        Assert.True(Math.Abs(greedyReach) > Math.Abs(reach), $"{greedyReach} against {reach}");
    }

    private static Judgment Judge(Duel duel, JudgeWeights weights)
    {
        return new DuelJudge(duel.Setup, weights).Judge(duel, Side.Near);
    }

    /// <summary>Plays the digging card with the smallest number into the emptiest hole.</summary>
    private static void PlaySomethingThatDigs(Duel duel)
    {
        List<DuelCommand> commands = [];
        DuelRules.ListCommands(duel, commands);
        DuelCommand chosen = commands
            .OrderBy(command => duel.Setup.Cards[command.Card].Kind == CardKind.Digging ? duel.Setup.Cards[command.Card].Number : 100)
            .ThenByDescending(command => command.Hole < 0 ? 0 : duel.GetHole(command.Hole).Left)
            .First();
        DuelRules.Play(duel, chosen);
    }
}
