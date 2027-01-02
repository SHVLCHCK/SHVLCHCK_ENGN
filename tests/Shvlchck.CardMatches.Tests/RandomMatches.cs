// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.CardMatches.Tests;

/// <summary>Plays matches that nobody would think of.</summary>
internal static class RandomMatches
{
    /// <summary>Begins the match of a number. The same number always gives the same one. Every second one has powers.</summary>
    public static CardMatch Begin(int number)
    {
        RandomNumbers random = new(number);
        MatchStart start = new() { Deck = CreateDeck(random), OtherDeck = CreateDeck(random), Seed = number };
        return new CardMatch(TestGames.Forest, start, chance: null, GetPowers(number));
    }

    public static IMatchPowers GetPowers(int number)
    {
        return number % 2 == 0 ? new NoPowers() : new WildPowers();
    }

    /// <summary>Chooses anything that is allowed. Ending the turn is rarer, or else little would happen.</summary>
    public static MatchChoice Choose(CardMatch match, RandomNumbers random)
    {
        IReadOnlyList<MatchChoice> choices = match.ListChoices();
        MatchChoice chosen = random.Pick(choices);

        if (chosen.Kind == MatchChoiceKind.EndTurn && random.NextBool(0.7f))
        {
            chosen = random.Pick(choices);
        }

        return match.Phase switch
        {
            MatchPhase.Block when random.NextBool(0.7f) => ChooseManyBlocks(match, random),
            MatchPhase.Turn when chosen.Kind == MatchChoiceKind.Attack && random.NextBool() => ChooseSomeAttackers(match, random),
            _ => chosen,
        };
    }

    private static MatchChoice ChooseSomeAttackers(CardMatch match, RandomNumbers random)
    {
        List<int> attackers = [];
        match.ListAttackers(attackers);
        random.Shuffle(attackers);
        return MatchChoice.Attack([.. attackers.Take(random.NextInteger(0, attackers.Count))]);
    }

    private static MatchChoice ChooseManyBlocks(CardMatch match, RandomNumbers random)
    {
        List<MatchBlock> blocks = [];
        List<int> blockers = [];
        int[] attackers = match.State.Attackers.ToArray();

        foreach (int attacker in attackers)
        {
            match.ListBlockers(attacker, blockers);
            blocks.AddRange(blockers.Where(_ => random.NextBool()).Select(blocker => new MatchBlock(blocker, attacker)));
        }

        random.Shuffle(blocks);
        return MatchChoice.Block([.. blocks.DistinctBy(block => block.Blocker)]);
    }

    private static IReadOnlyList<string> CreateDeck(RandomNumbers random)
    {
        List<string> cards = [.. TestGames.AllCards, .. TestGames.AllCards, .. TestGames.AllCards];
        random.Shuffle(cards);
        return [.. cards.Take(TestGames.Forest.Rules.Deck.Cards)];
    }
}
