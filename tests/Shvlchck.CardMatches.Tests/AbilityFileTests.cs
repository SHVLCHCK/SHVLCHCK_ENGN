// 270102_code
// 270102_documentation
using Shvlchck.Core;
using static Shvlchck.CardMatches.Tests.TestCards;

namespace Shvlchck.CardMatches.Tests;

/// <summary>What a card file can say about abilities, and what it is told about its mistakes.</summary>
public sealed class AbilityFileTests
{
    [Fact]
    public void TheTestCardsUseEveryBlock()
    {
        PreparedAbility[] abilities = [.. TestGames.Wild.Cards.SelectMany(card => card.PreparedAbilities)];
        PreparedEffect[] effects = [.. abilities.SelectMany(ability => ability.Effects.ToArray())];

        Assert.Equal(Enum.GetValues<AbilityMoment>(), TestGames.Wild.Cards.SelectMany(card => card.Abilities).OfType<MomentAbility>().Select(it => it.When).Distinct().Order());
        Assert.Equal(Enum.GetValues<EffectAction>(), effects.Select(effect => effect.Action).Distinct().Order());
        Assert.Equal(Enum.GetValues<TargetGroup>(), effects.Select(effect => effect.Target).Distinct().Order());
    }

    /// <summary>The names of targets in a file are turned into one of the group by their name, so each of them has to be there.</summary>
    [Fact]
    public void EveryNameOfATargetIsKnown()
    {
        string[] groups = Enum.GetNames<TargetGroup>();

        Assert.All([.. Enum.GetNames<EffectTarget>(), .. Enum.GetNames<CardTarget>(), .. Enum.GetNames<LastingTarget>()], name => Assert.Contains(name, groups));
    }

    [Theory]
    [InlineData("trick", "dies", "A 'trick' is used up when it is played, so nothing else ever happens to it")]
    [InlineData("tool", "attacks", "A 'tool' does not fight, so this never happens to it")]
    [InlineData("tool", "hitsPlayer", "A 'tool' does not fight, so this never happens to it")]
    public void AMomentHasToFitTheKindOfItsCard(string kind, string moment, string expected)
    {
        AssertRefused(Other("card", kind, When(moment, Heal(1))), expected);
    }

    [Theory]
    [InlineData("\"count\": \"allies\"", "needs 'atLeast' or 'atMost'")]
    [InlineData("\"atLeast\": 2", "'atLeast' and 'atMost' need 'count'")]
    [InlineData("\"count\": \"life\", \"atLeast\": 3, \"atMost\": 2", "No number is at least 3 and at most 2")]
    [InlineData("", "It says nothing that has to be true")]
    public void AConditionHasToSaySomething(string condition, string expected)
    {
        string card = Creature("card", When("played", Heal(1), "\"isOwnTurn\": true")).Replace("\"isOwnTurn\": true", condition, StringComparison.Ordinal);
        AssertRefused(card, expected);
    }

    [Theory]
    [InlineData("\"exhausts\": false", "It costs nothing, so it could be used without end")]
    [InlineData("\"shards\": 2", "It costs 2 shards and gives 2 back, so it could be used without end")]
    public void AnAbilityHasToHaveAnEnd(string price, string expected)
    {
        AssertRefused(Creature("card", Use(price, """{ "do": "addExtraShards", "amount": 2 }""")), expected);
    }

    [Theory]
    [InlineData("creature", "played", "", "It does nothing")]
    [InlineData("creature", "played", """{ "do": "strengthen", "attack": 0, "target": "allAllies" }""", "It changes nothing")]
    [InlineData("creature", "played", """{ "do": "giveKeyword", "keyword": "Gills", "target": "allAllies" }""", "There is no keyword 'Gills'. The keywords in the rules are")]
    [InlineData("creature", "played", """{ "do": "makeTokens", "token": "dragon" }""", "There is no card 'dragon' in any of the card files")]
    [InlineData("creature", "played", """{ "do": "makeTokens", "token": "wolf" }""", "The card 'wolf' is no token")]
    [InlineData("creature", "played", """{ "do": "findInDeck", "kinds": ["beast"] }""", "There is no kind 'beast'")]
    [InlineData("creature", "played", """{ "do": "bringBackToTable", "kinds": ["trick"] }""", "A 'trick' does not stay on the table")]
    [InlineData("creature", "played", """{ "do": "fight", "target": "thisCard" }""", "A card cannot fight itself")]
    [InlineData("creature", "played", """{ "do": "copy", "target": "thisCard" }""", "A card never copies itself")]
    [InlineData("tool", "played", """{ "do": "fight", "target": "chosenEnemy" }""", "A 'tool' does not fight, so it cannot do this")]
    [InlineData("creature", "dies", """{ "do": "fight", "target": "allEnemies" }""", "so it cannot fight")]
    [InlineData("creature", "dies", """{ "do": "returnToHand", "target": "thisCard" }""", "The card is gone when this happens")]
    [InlineData("trick", "played", """{ "do": "exhaust", "target": "thisCard" }""", "is used up when it is played, so it cannot be a target")]
    [InlineData("tool", "played", """{ "do": "damage", "amount": 1, "target": "thisCard" }""", "does not fight, so this does nothing to it")]
    [InlineData("creature", "played", """{ "do": "freeze", "target": "newcomer" }""", "Only an ability with the moment 'allyEnters' has a newcomer")]
    [InlineData("trick", "played", """{ "do": "leaveFight", "target": "chosenAttacker" }""", "A 'trick' is no reaction")]
    [InlineData("trick", "played", """{ "do": "destroy", "target": "chosenEnemyOfKind" }""", "It needs 'targetKinds'")]
    [InlineData("trick", "played", """{ "do": "destroy", "target": "chosenEnemyOfKind", "targetKinds": ["song"] }""", "There is no kind 'song'")]
    [InlineData("trick", "played", """{ "do": "destroy", "target": "chosenEnemy", "targetKinds": ["tool"] }""", "It is only for the target 'chosenEnemyOfKind'")]
    [InlineData("trick", "played", """{ "do": "freeze", "target": "chosenEnemy" }, { "do": "destroy", "target": "chosenAlly" }""", "An ability can have only one chosen target")]
    public void AnEffectHasToFit(string kind, string moment, string effects, string expected)
    {
        string card = kind == "creature" ? Creature("card", When(moment, effects)) : Other("card", kind, When(moment, effects));
        AssertRefused(card, expected);
    }

    [Theory]
    [InlineData("""{ "do": "strengthen", "target": "allAllies" }""", "It changes nothing")]
    [InlineData("""{ "do": "strengthen", "attack": 1, "target": "thisCard" }""", "does not fight, so this does nothing to it")]
    [InlineData("""{ "do": "giveKeyword", "keyword": "Gills", "target": "allAllies" }""", "There is no keyword 'Gills'")]
    [InlineData("""{ "do": "changeCost", "amount": 0, "player": "you" }""", "Use another number than 0")]
    [InlineData("""{ "do": "changeCost", "amount": 1, "kinds": ["beast"], "player": "you" }""", "There is no kind 'beast'")]
    public void WhatLastsHasToFit(string effect, string expected)
    {
        AssertRefused(Other("card", "tool", Always(effect)), expected);
    }

    [Fact]
    public void OnlyCardsOnTheTableCanBeUsedOrLast()
    {
        string expected = "is used up when it is played, so it cannot have this ability";
        AssertRefused(Other("card", "trick", Use("\"oncePerTurn\": true", Heal(1))), expected);
        AssertRefused(Other("card", "trick", Always("""{ "do": "strengthen", "attack": 1, "target": "allAllies" }""")), expected);
    }

    [Fact]
    public void ACardIsPlayedWithOneTargetOnly()
    {
        AssertRefused(Creature("card", When("played", Damage(1, "chosenEnemy")) + "," + When("played", Damage(1, "chosenEnemy"))), "a player chooses only one");
    }

    [Fact]
    public void WithoutShardsAndTokensNothingNeedsThem()
    {
        string cards = Creature(
            "card",
            When("shardPut", Heal(1)) + "," + When("played", """{ "do": "copy", "target": "chosenAlly" }, { "do": "addExtraShards", "amount": 1 }""", "\"count\": \"shards\", \"atLeast\": 1"));
        using TestFolder folder = new();
        folder.Write("cards.json", $$"""{ "formatVersion": 1, "cards": { {{cards}} } }""");
        using GameData data = GameData.OpenFolder(folder.Path);
        CardRulesFile rules = TestGames.Forest.Rules with { Shards = null, MostTokens = null };
        string message = Assert.Throws<ShvlchckException>(() => CardCatalog.Load(data, rules, "cards.json")).Message;

        Assert.Contains("The rules have no 'shards', so this never happens", message, StringComparison.Ordinal);
        Assert.Contains("The rules have no 'shards'. Leave it out", message, StringComparison.Ordinal);
        Assert.Contains("The rules allow no tokens and copies", message, StringComparison.Ordinal);
    }

    /// <summary>What the format itself finds: names that are not there, and values that are missing or too small.</summary>
    [Theory]
    [InlineData("""{ "kind": "often", "effects": [] }""", "often")]
    [InlineData("""{ "kind": "moment", "when": "sleeps", "effects": [] }""", "sleeps")]
    [InlineData("""{ "kind": "moment", "effects": [] }""", "when")]
    [InlineData("""{ "kind": "moment", "when": "played", "effects": [{ "do": "explode" }] }""", "explode")]
    [InlineData("""{ "kind": "moment", "when": "played", "effects": [{ "do": "destroy" }] }""", "target")]
    [InlineData("""{ "kind": "moment", "when": "played", "effects": [{ "do": "destroy", "target": "you" }] }""", "you")]
    [InlineData("""{ "kind": "moment", "when": "played", "effects": [{ "do": "draw", "amount": 0 }] }""", "amount")]
    [InlineData("""{ "kind": "always", "effects": [{ "do": "strengthen", "attack": 1, "target": "chosenAlly" }] }""", "chosenAlly")]
    [InlineData("""{ "kind": "always", "when": "played", "effects": [] }""", "when")]
    public void AWrongNameOrAMissingValueIsFound(string ability, string expected)
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => TestGames.Add(Creature("card", ability)));

        Assert.Contains("more.json, line 1", exception.Message, StringComparison.Ordinal);
        Assert.Contains(expected, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AMistakeHasItsLineAndItsColumn()
    {
        string message = FindMessage("\n\"card\": { \"title\": \"A\", \"kind\": \"trick\", \"abilities\": [\n" + When("dies", Heal(1)) + "] }");

        Assert.Contains("more.json, line 3, column 29", message, StringComparison.Ordinal);
    }

    private static void AssertRefused(string cards, string expected)
    {
        string message = FindMessage(cards);
        Assert.StartsWith("SHV42001: ", message, StringComparison.Ordinal);
        Assert.Contains("more.json, line 1, column ", message, StringComparison.Ordinal);
        Assert.Contains(expected, message, StringComparison.Ordinal);
    }

    private static string FindMessage(string cards)
    {
        return Assert.Throws<ShvlchckException>(() => TestGames.Add(cards)).Message;
    }
}
