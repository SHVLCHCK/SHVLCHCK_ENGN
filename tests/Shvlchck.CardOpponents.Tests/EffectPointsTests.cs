// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;
using Shvlchck.CardMatches.Tests;
using static Shvlchck.CardMatches.Tests.TestCards;

namespace Shvlchck.CardOpponents.Tests;

/// <summary>What each building block of cards is worth to the opponent, with the usual numbers.</summary>
/// <remarks>
/// On the table are an own bear with 4/4 and 3 damage, and a mouse with 1/1, a wolf with 2/2 and a giant with 6/6 of the other side. By the rules of
/// the test they are worth 10, 2.5, 5 and 15.
/// </remarks>
public sealed class EffectPointsTests
{
    [Theory]

    // Damage to players and groups.
    [InlineData("""{ "do": "damage", "amount": 3, "target": "otherPlayer" }""", 2.7)]
    [InlineData("""{ "do": "damage", "amount": 20, "target": "otherPlayer" }""", 100)]
    [InlineData("""{ "do": "damage", "amount": 3, "target": "you" }""", -2.7)]
    [InlineData("""{ "do": "damage", "amount": 20, "target": "you" }""", -100)]
    [InlineData("""{ "do": "damage", "amount": 2, "target": "allEnemies" }""", 3.5 + 6 + 0.6)]
    [InlineData("""{ "do": "damage", "amount": 2, "target": "allCards" }""", 3.5 + 6 + 0.6 - 11)]
    [InlineData("""{ "do": "damage", "amount": 2, "target": "randomEnemy" }""", 1.6)]

    // Healing. The own life is full, and that of the other side does not matter.
    [InlineData("""{ "do": "heal", "amount": 4, "target": "you" }""", 0.4)]
    [InlineData("""{ "do": "heal", "amount": 4, "target": "otherPlayer" }""", -0.4)]
    [InlineData("""{ "do": "heal", "amount": 2, "target": "allAllies" }""", 1.6)]

    // Cards that leave the table or are held back.
    [InlineData("""{ "do": "destroy", "target": "allEnemies" }""", 22.5)]
    [InlineData("""{ "do": "destroy", "target": "allCards" }""", 12.5)]
    [InlineData("""{ "do": "destroy", "target": "randomEnemy" }""", 7.5)]
    [InlineData("""{ "do": "takeOver", "target": "allEnemies" }""", 22.5)]
    [InlineData("""{ "do": "returnToHand", "target": "allEnemies" }""", 22.5 * 0.35)]
    [InlineData("""{ "do": "exhaust", "target": "allEnemies" }""", 22.5 * 0.35)]
    [InlineData("""{ "do": "freeze", "target": "allEnemies" }""", 22.5 * 0.35)]
    [InlineData("""{ "do": "sacrifice", "target": "randomOtherAlly" }""", -10)]
    [InlineData("""{ "do": "copy", "target": "allAllies" }""", 10)]
    [InlineData("""{ "do": "copy", "target": "allCards" }""", 32.5)]

    // Strength and keywords.
    [InlineData("""{ "do": "strengthen", "attack": 1, "health": 2, "target": "allAllies" }""", 2.4)]
    [InlineData("""{ "do": "strengthen", "attack": 2, "target": "allAllies", "thisTurn": true }""", 2 * 0.55 * 0.8)]
    [InlineData("""{ "do": "strengthen", "attack": 1, "health": 1, "target": "allEnemies" }""", -4.8)]
    [InlineData("""{ "do": "strengthen", "attack": -1, "health": -1, "target": "allEnemies" }""", 2.5 + 1.4 + 1.4)]
    [InlineData("""{ "do": "giveKeyword", "keyword": "Wings", "target": "allAllies" }""", 1.2)]
    [InlineData("""{ "do": "giveKeyword", "keyword": "Wings", "target": "allEnemies" }""", -1.2)]

    // Cards, tokens and shards.
    [InlineData("""{ "do": "draw", "amount": 2 }""", 6.8)]
    [InlineData("""{ "do": "draw", "amount": 9 }""", 1)]
    [InlineData("""{ "do": "draw", "amount": 99 }""", -100)]
    [InlineData("""{ "do": "draw", "amount": 99, "player": "otherPlayer" }""", 100)]
    [InlineData("""{ "do": "draw", "amount": 2, "player": "otherPlayer" }""", -6.8)]
    [InlineData("""{ "do": "discard", "amount": 2, "player": "otherPlayer" }""", 2.4)]
    [InlineData("""{ "do": "discard", "amount": 2, "player": "you" }""", -1.5)]
    [InlineData("""{ "do": "draw", "amount": 2 }, { "do": "discard", "amount": 1, "player": "you" }""", 5.3)]
    [InlineData("""{ "do": "putAwayFromDeck", "amount": 2, "player": "you" }""", 0.5)]
    [InlineData("""{ "do": "putAwayFromDeck", "amount": 2, "player": "otherPlayer" }""", 0.8)]
    [InlineData("""{ "do": "findInDeck" }""", 4)]
    [InlineData("""{ "do": "makeTokens", "token": "sprout", "amount": 3 }""", 7.2)]
    [InlineData("""{ "do": "makeTokens", "token": "sprout", "amount": 9 }""", 14.4)]
    [InlineData("""{ "do": "makeTokens", "token": "sprout", "player": "otherPlayer" }""", -2.4)]
    [InlineData("""{ "do": "addShardsFromDeck", "amount": 1 }""", 3.5)]
    [InlineData("""{ "do": "addExtraShards", "amount": 1 }""", 0)]
    [InlineData("""{ "do": "bringBackToHand", "kinds": ["creature"], "mostCost": 4 }""", 3)]
    [InlineData("""{ "do": "bringBackToHand", "kinds": ["captain"] }""", 0)]
    [InlineData("""{ "do": "bringBackToTable", "kinds": ["creature"], "mostCost": 4 }""", 6.6)]
    [InlineData("""{ "do": "bringBackToTable", "kinds": ["captain"] }""", 0)]
    public void AnEffectIsWorthWhatItDoes(string effects, double expected)
    {
        (TestMatch game, int card, _) = Prepare(Trick("trial", effects));
        Assert.Equal(expected, GetPoints(game, card, target: null), 6);
    }

    /// <summary>The points of a target are those with which the match itself chooses one.</summary>
    [Theory]
    [InlineData("""{ "do": "damage", "amount": 2, "target": "chosenAnybody" }""", "wolf", 8 * 0.9)]
    [InlineData("""{ "do": "damage", "amount": 2, "target": "chosenAnybody" }""", "bear", -3)]
    [InlineData("""{ "do": "damage", "amount": 2, "target": "chosenAnybody", "healsYou": true }""", "wolf", (8 * 0.9) + 1)]
    [InlineData("""{ "do": "damage", "amount": 1, "target": "chosenEnemy" }, { "do": "damage", "amount": 2, "target": "randomEnemy" }""", "wolf", (5 * 0.25 * 0.9) + 1.6)]
    [InlineData("""{ "do": "destroy", "target": "chosenCard" }""", "giant", 16)]
    [InlineData("""{ "do": "destroy", "target": "chosenCard" }""", "bear", -2)]
    [InlineData("""{ "do": "takeOver", "target": "chosenEnemy" }""", "giant", 19.5)]
    [InlineData("""{ "do": "copy", "target": "chosenCard" }""", "giant", 15)]
    [InlineData("""{ "do": "heal", "amount": 2, "target": "chosenAnybody" }""", "bear", 2.4)]
    [InlineData("""{ "do": "heal", "amount": 2, "target": "chosenAnybody" }""", "hurt giant", -1.2)]
    [InlineData("""{ "do": "strengthen", "attack": 1, "health": 1, "target": "chosenCard" }""", "bear", 2.7)]
    [InlineData("""{ "do": "strengthen", "attack": 1, "health": 1, "target": "chosenCard" }""", "giant", -2.7)]
    [InlineData("""{ "do": "strengthen", "attack": 0, "health": -2, "target": "chosenEnemy" }""", "wolf", 8)]
    [InlineData("""{ "do": "giveKeyword", "keyword": "Wings", "target": "chosenCard" }""", "giant", -1.2)]
    public void AChosenTargetDecidesWhatAnEffectIsWorth(string effects, string target, double expected)
    {
        (TestMatch game, int card, Dictionary<string, int> cards) = Prepare(Trick("trial", effects));
        game.State.Cards[cards["giant"]].Damage = target == "hurt giant" ? 1 : 0;

        Assert.Equal(expected, GetPoints(game, card, MatchTarget.OfCard(cards[target.Split(' ')[^1]])), 6);
    }

    [Theory]
    [InlineData(14, 2.4)]
    [InlineData(15, 0.4)]
    public void HealingIsWorthMoreWithLittleLife(int life, double expected)
    {
        (TestMatch game, int card, _) = Prepare(Trick("trial", Heal(4)));
        game.State.Sides[0].Life = life;
        Assert.Equal(expected, GetPoints(game, card, target: null), 6);
    }

    [Fact]
    public void AnAbilityWhoseConditionIsNotTrueIsWorthNothing()
    {
        (TestMatch game, int card, _) = Prepare(Other("trial", "trick", When("played", """{ "do": "draw", "amount": 1 }""", "\"count\": \"allies\", \"atLeast\": 2")));

        Assert.Equal(0, GetPoints(game, card, target: null));
        _ = game.PutOnTable(0, "wolf");
        Assert.Equal(3.4, GetPoints(game, card, target: null), 6);
    }

    [Fact]
    public void ExtraShardsAreWorthSomethingWhenTheyMakeACardPossible()
    {
        (TestMatch game, int card, _) = Prepare(Trick("trial", """{ "do": "addExtraShards", "amount": 2 }"""));
        int turtle = game.PutInHand(0, "turtle");
        game.PutShards(0, "mouse", 1);

        Assert.Equal(5, GetPoints(game, card, target: null));
        game.State.Table.Move(turtle, game.Match.Places.GetGraveyard(0));
        _ = game.PutInHand(0, "fencer");
        Assert.Equal(0, GetPoints(game, card, target: null));
    }

    [Fact]
    public void TheFileSaysWhatEffectsAreWorth()
    {
        (TestMatch game, int card, _) = Prepare(Trick("trial", """{ "do": "draw", "amount": 2 }"""));
        Assert.Equal(1, GetPoints(game, card, target: null, new EffectNumbers { Draw = 0.5 }), 6);
    }

    private static double GetPoints(TestMatch game, int card, MatchTarget? target, EffectNumbers? numbers = null)
    {
        return new AbilityJudge(numbers).GetPointsWhenPlayed(new OwnSight(game.Match.CreateView(0)), game.Look(card), target);
    }

    private static (TestMatch Game, int Card, Dictionary<string, int> Cards) Prepare(string card)
    {
        TestMatch game = new(card);
        Dictionary<string, int> cards = new()
        {
            ["bear"] = game.PutOnTable(0, "bear"),
            ["mouse"] = game.PutOnTable(1, "mouse"),
            ["wolf"] = game.PutOnTable(1, "wolf"),
            ["giant"] = game.PutOnTable(1, "giant"),
        };
        game.State.Cards[cards["bear"]].Damage = 3;
        game.State.Table.Move(game.PutInHand(0, "troll"), game.Match.Places.GetGraveyard(0));
        ClearHand(game, 1);
        _ = game.PutInHand(1, "mouse");
        ClearHand(game, 0);
        return (game, game.PutInHand(0, "trial"), cards);
    }

    private static void ClearHand(TestMatch game, int side)
    {
        foreach (int card in game.State.Table.GetCards(game.Match.Places.GetHand(side)).ToArray())
        {
            game.State.Table.Move(card, game.Match.Places.GetDeck(side));
        }
    }
}
