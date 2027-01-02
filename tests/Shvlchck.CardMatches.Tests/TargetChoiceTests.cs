// 270101_code
// 270101_documentation
using static Shvlchck.CardMatches.Tests.TestCards;

namespace Shvlchck.CardMatches.Tests;

/// <summary>Which target an ability takes that begins by itself, so that no player chooses.</summary>
public sealed class TargetChoiceTests
{
    [Theory]
    [InlineData("""{ "do": "damage", "amount": 2, "target": "chosenEnemy" }""", "wolf")]
    [InlineData("""{ "do": "damage", "amount": 1, "target": "chosenEnemy" }""", "mouse")]
    [InlineData("""{ "do": "damage", "amount": 1, "target": "chosenEnemyOrPlayer" }""", "mouse")]
    [InlineData("""{ "do": "damage", "amount": 20, "target": "chosenEnemyOrPlayer" }""", "player 1")]
    [InlineData("""{ "do": "destroy", "target": "chosenEnemy" }""", "giant")]
    [InlineData("""{ "do": "destroy", "target": "chosenCard" }""", "giant")]
    [InlineData("""{ "do": "takeOver", "target": "chosenEnemy" }""", "giant")]
    [InlineData("""{ "do": "returnToHand", "target": "chosenEnemy" }""", "giant")]
    [InlineData("""{ "do": "freeze", "target": "chosenEnemy" }""", "giant")]
    [InlineData("""{ "do": "strengthen", "attack": -1, "health": -1, "target": "chosenEnemy" }""", "giant")]
    [InlineData("""{ "do": "strengthen", "attack": 1, "target": "chosenCard" }""", "bear")]
    [InlineData("""{ "do": "giveKeyword", "keyword": "Wings", "target": "chosenAlly" }""", "bear")]
    [InlineData("""{ "do": "copy", "target": "chosenAlly" }""", "bear")]
    [InlineData("""{ "do": "fight", "target": "chosenEnemy" }""", "wolf")]
    [InlineData("""{ "do": "heal", "amount": 3, "target": "chosenAnybody" }""", "bear")]
    public void TheRulesTakeTheTargetWithTheMostPoints(string effect, string expected)
    {
        TestMatch game = new(Creature("bell", When("turnEnds", effect), 2, 3));
        _ = game.PutOnTable(0, "bell");
        int bear = game.PutOnTable(0, "bear");
        game.State.Cards[bear].Damage = 3;
        _ = game.PutOnTable(1, "mouse");
        _ = game.PutOnTable(1, "wolf");
        _ = game.PutOnTable(1, "giant");
        game.Do(MatchChoice.EndTurn());

        Assert.Equal(expected, FindTarget(game));
    }

    [Theory]
    [InlineData(20, 20, "giant")]
    [InlineData(9, 9, "giant")]
    [InlineData(5, 20, "player 0")]
    public void HealingLooksAtHowMuchLifeIsLeft(int life, int damagedLife, string expected)
    {
        TestMatch game = new(Creature("bell", When("turnEnds", Heal(4, "chosenAnybody"))));
        _ = game.PutOnTable(0, "bell");
        int giant = game.PutOnTable(0, "giant");
        game.State.Cards[giant].Damage = expected == "giant" ? 4 : 1;
        game.State.Sides[0].Life = life;
        game.State.Sides[1].Life = damagedLife;
        game.Do(MatchChoice.EndTurn());

        Assert.Equal(expected, FindTarget(game));
    }

    [Fact]
    public void OfTwoEqualOnesItIsTheFirstOneInTheMatch()
    {
        TestMatch game = new(Creature("bell", When("turnEnds", Do("destroy", "chosenEnemy"))));
        _ = game.PutOnTable(0, "bell");
        int[] wolves = [game.PutOnTable(1, "wolf"), game.PutOnTable(1, "wolf")];
        game.Do(MatchChoice.EndTurn());
        int first = wolves.MinBy(wolf => game.State.Cards[wolf].Serial);

        Assert.Equal((false, true), (game.IsOnTable(first), game.IsOnTable(wolves.Single(wolf => wolf != first))));
    }

    /// <summary>The numbers of the cards are in the rules, so a game can change what its computer wants.</summary>
    [Fact]
    public void TheRulesSayWhatACardIsWorth()
    {
        const string Bell = """{ "kind": "moment", "when": "turnEnds", "effects": [{ "do": "destroy", "target": "chosenEnemy" }] }""";
        TestMatch game = new(TestGames.Add(
            Creature("bell", Bell), rules => rules with { Worth = new CardWorthRules { Keywords = new Dictionary<string, double> { ["Wings"] = 50 } } }));
        _ = game.PutOnTable(0, "bell");
        _ = game.PutOnTable(1, "giant");
        int bat = game.PutOnTable(1, "bat");
        game.Do(MatchChoice.EndTurn());

        Assert.False(game.IsOnTable(bat));
    }

    [Fact]
    public void WithoutAnybodyToChooseNothingHappens()
    {
        TestMatch game = new(Creature("bell", When("turnEnds", Do("destroy", "chosenEnemy") + "," + Heal(5))));
        _ = game.PutOnTable(0, "bell");
        _ = game.PutOnTable(1, "snake");
        game.Do(MatchChoice.EndTurn());

        Assert.Null(FindTarget(game));
        Assert.Equal(25, game.LifeOfAttacker);
    }

    private static string? FindTarget(TestMatch game)
    {
        MatchTarget? target = game.GetEvents().First(happened => happened.Kind == MatchEventKind.AbilityBegan).Target;
        return target is null ? null : target.Value.Card is int card ? game.State.GetPrinted(card).Name : target.ToString();
    }
}
