// 270101_code
// 270101_documentation
using Shvlchck.Core;
using static Shvlchck.CardMatches.Tests.TestCards;

namespace Shvlchck.CardMatches.Tests;

/// <summary>The text that each ability gets, and what somebody is told whose words have a mistake.</summary>
public sealed class CardWordsTests
{
    private static readonly string WordsText = File.ReadAllText(Path.Combine(TestGames.DataFolder, "card-words.json"));

    [Theory]
    [InlineData("""{ "do": "damage", "amount": 2, "target": "chosenAnybody" }""", "Deal 2 damage to anybody.")]
    [InlineData("""{ "do": "damage", "amount": 1, "target": "otherPlayer", "healsYou": true }""", "Deal 1 damage to the other side and heal as much.")]
    [InlineData("""{ "do": "damage", "amount": 1, "target": "chosenEnemyOrPlayer", "forEach": "allies" }""", "Deal 1 damage to a foe or the other side for each friend.")]
    [InlineData("""{ "do": "heal", "amount": 3, "target": "you" }""", "Heal you by 3.")]
    [InlineData("""{ "do": "strengthen", "attack": 1, "target": "chosenAlly" }""", "A friend gets +1/+0 for good.")]
    [InlineData("""{ "do": "strengthen", "attack": -2, "health": 1, "target": "allAllies" }""", "Your friends get -2/+1 for good.")]
    [InlineData("""{ "do": "strengthen", "health": 2, "target": "randomOtherAlly", "thisTurn": true }""", "Some friend gets +0/+2 this turn.")]
    [InlineData("""{ "do": "strengthen", "health": 2, "target": "allCards", "forEach": "allies" }""", "Everybody gets +0/+2 for good for each friend.")]
    [InlineData("""{ "do": "giveKeyword", "keyword": "Wings", "target": "chosenCard" }""", "A card gets Wings.")]
    [InlineData("""{ "do": "giveKeyword", "keyword": "Shell", "target": "otherAllies", "thisTurn": true }""", "Your other friends get Shell this turn.")]
    [InlineData("""{ "do": "destroy", "target": "chosenEnemyOfKind", "targetKinds": ["tool"] }""", "Destroy a tool of theirs.")]
    [InlineData("""{ "do": "sacrifice", "target": "randomOtherAlly" }""", "Give up some friend.")]
    [InlineData("""{ "do": "returnToHand", "target": "chosenEnemy" }""", "Take a foe back to its hand.")]
    [InlineData("""{ "do": "returnToHand", "target": "allEnemies" }""", "Take all foes back to their hands.")]
    [InlineData("""{ "do": "exhaust", "target": "randomEnemy" }""", "Exhaust some foe.")]
    [InlineData("""{ "do": "freeze", "target": "allEnemies" }""", "Freeze all foes.")]
    [InlineData("""{ "do": "takeOver", "target": "chosenEnemy" }""", "Take over a foe.")]
    [InlineData("""{ "do": "copy", "target": "chosenAlly" }""", "Copy a friend.")]
    [InlineData("""{ "do": "makeTokens", "token": "sprout" }""", "Make a Sprout.")]
    [InlineData("""{ "do": "makeTokens", "token": "sprout", "amount": 3 }""", "Make 3 Sprouts.")]
    [InlineData("""{ "do": "makeTokens", "token": "sprout", "amount": 2, "player": "otherPlayer" }""", "The other side gets 2 Sprouts.")]
    [InlineData("""{ "do": "draw", "amount": 1 }""", "Draw a card.")]
    [InlineData("""{ "do": "draw", "amount": 2, "player": "you" }""", "Draw 2 cards.")]
    [InlineData("""{ "do": "draw", "amount": 2, "player": "otherPlayer" }""", "The other side draws 2 cards.")]
    [InlineData("""{ "do": "discard", "amount": 1, "player": "you" }""", "Throw a card away.")]
    [InlineData("""{ "do": "discard", "amount": 2, "player": "otherPlayer" }""", "The other side throws 2 cards away.")]
    [InlineData("""{ "do": "putAwayFromDeck", "amount": 3, "player": "you" }""", "Put 3 cards of your deck away.")]
    [InlineData("""{ "do": "putAwayFromDeck", "amount": 1, "player": "otherPlayer" }""", "Put a card of their deck away.")]
    [InlineData("""{ "do": "findInDeck" }""", "Find any card.")]
    [InlineData("""{ "do": "findInDeck", "kinds": ["captain", "creature"], "mostCost": 4, "sameGroup": true }""", "Find an animal of the same color for 4 or less.")]
    [InlineData("""{ "do": "bringBackToHand", "kinds": ["trick"] }""", "Take a trick back.")]
    [InlineData("""{ "do": "bringBackToTable", "kinds": ["creature", "captain"], "mostCost": 2 }""", "Bring an animal for 2 or less back.")]
    [InlineData("""{ "do": "addExtraShards", "amount": 2 }""", "Get 2 shards for this turn.")]
    [InlineData("""{ "do": "addShardsFromDeck", "amount": 1 }""", "Put a card of your deck down as a shard.")]
    public void EachEffectHasItsWords(string effect, string expected)
    {
        Assert.Equal([expected], DescribeAbilities(Other("card", "trick", When("played", effect))));
    }

    [Theory]
    [InlineData("""{ "do": "fight", "target": "chosenEnemy" }""", "When played, fight a foe.")]
    [InlineData("""{ "do": "damage", "amount": 2, "target": "allOthers" }""", "When played, deal 2 damage to all others.")]
    public void ACardThatStaysSaysWhenItHappens(string effect, string expected)
    {
        Assert.Equal([expected], DescribeAbilities(Creature("card", When("played", effect))));
    }

    [Fact]
    public void AReactionSpeaksOfTheAttacker()
    {
        Assert.Equal(["Take an attacker out of the fight."], DescribeAbilities(Other("card", "answer", When("played", """{ "do": "leaveFight", "target": "chosenAttacker" }"""))));
    }

    [Fact]
    public void EveryMomentHasItsWords()
    {
        string[] moments = [.. Enum.GetNames<AbilityMoment>().Select(name => char.ToLowerInvariant(name[0]) + name[1..])];
        IReadOnlyList<string> texts = DescribeAbilities(Creature("card", string.Join(", ", moments.Select(moment => When(moment, Heal(1))))));

        Assert.Equal(moments.Length, texts.Distinct().Count());
        Assert.All(texts, text => Assert.Matches("^When .*, heal you by 1[.]$", text));
    }

    [Theory]
    [InlineData("\"count\": \"allies\", \"atLeast\": 1", "If you have a friend, heal you by 1.")]
    [InlineData("\"count\": \"allies\", \"atLeast\": 2", "If you have 2 or more friends, heal you by 1.")]
    [InlineData("\"count\": \"allies\", \"atMost\": 1", "If you have at most 1 friend, heal you by 1.")]
    [InlineData("\"count\": \"allies\", \"atMost\": 0", "If you have at most 0 friends, heal you by 1.")]
    [InlineData("\"count\": \"allies\", \"atLeast\": 2, \"atMost\": 4", "If you have 2 to 4 friends, heal you by 1.")]
    [InlineData("\"count\": \"life\", \"atMost\": 5", "If you have 5 life or less, heal you by 1.")]
    [InlineData("\"isOwnTurn\": true", "In your turn, heal you by 1.")]
    [InlineData("\"count\": \"life\", \"atMost\": 5, \"isOwnTurn\": false", "In their turn, if you have 5 life or less, heal you by 1.")]
    public void AConditionComesBeforeTheEffects(string condition, string expected)
    {
        Assert.Equal([expected], DescribeAbilities(Other("card", "trick", When("played", Heal(1), condition))));
    }

    [Theory]
    [InlineData("\"shards\": 1", "Pay a shard: Heal you by 1.")]
    [InlineData("\"shards\": 2, \"exhausts\": true, \"oncePerTurn\": true", "Once a turn, pay 2 shards, exhaust it: Heal you by 1.")]
    [InlineData("\"exhausts\": true", "Exhaust it: Heal you by 1.")]
    public void APriceComesFirst(string price, string expected)
    {
        Assert.Equal([expected], DescribeAbilities(Creature("card", Use(price, Heal(1)))));
    }

    [Theory]
    [InlineData("""{ "do": "strengthen", "attack": 1, "target": "allAllies" }""", "Your friends have +1/+0.")]
    [InlineData("""{ "do": "strengthen", "health": 1, "target": "thisCard", "forEach": "allies" }""", "It has +0/+1 for each friend.")]
    [InlineData("""{ "do": "giveKeyword", "keyword": "Leech", "target": "otherAllies" }""", "Your other friends have Leech.")]
    [InlineData("""{ "do": "changeCost", "amount": -1, "player": "you" }""", "Your cards cost 1 less.")]
    [InlineData("""{ "do": "changeCost", "amount": 2, "player": "you", "kinds": ["trick"] }""", "Your tricks cost 2 more.")]
    [InlineData("""{ "do": "changeCost", "amount": -2, "player": "otherPlayer", "kinds": ["creature", "captain"] }""", "Their animals cost 2 less.")]
    [InlineData("""{ "do": "changeCost", "amount": 1, "player": "otherPlayer" }""", "Their cards cost 1 more.")]
    public void WhatAlwaysHoldsHasItsWords(string effect, string expected)
    {
        Assert.Equal([expected], DescribeAbilities(Creature("card", $$"""{ "kind": "always", "effects": [{{effect}}] }""")));
    }

    [Fact]
    public void EffectsThatAlwaysHoldAreJoinedInAnotherWay()
    {
        const string Strong = """{ "do": "strengthen", "attack": 1, "target": "allAllies" }""";
        const string Cheap = """{ "do": "changeCost", "amount": -1, "player": "you" }""";

        Assert.Equal(
            ["Your friends have +1/+0 and your cards cost 1 less."],
            DescribeAbilities(Creature("card", $$"""{ "kind": "always", "effects": [{{Strong}}, {{Cheap}}] }""")));
    }

    [Theory]
    [InlineData("\"target\": \"chosenAlly\"", "Exhaust a friend, then draw a card, then freeze that friend.")]
    [InlineData("\"target\": \"chosenEnemyOfKind\", \"targetKinds\": [\"tool\"]", "Exhaust a tool of theirs, then draw a card, then freeze that tool.")]
    [InlineData("\"target\": \"allEnemies\"", "Exhaust all foes, then draw a card, then freeze all foes.")]
    public void ASecondEffectOnTheSameChosenCardSaysSo(string target, string expected)
    {
        string effects = $$"""{ "do": "exhaust", {{target}} }, { "do": "draw", "amount": 1 }, { "do": "freeze", {{target}} }""";
        Assert.Equal([expected], DescribeAbilities(Other("card", "trick", When("played", effects))));
    }

    [Fact]
    public void ACardSaysItsKeywordsAndShardsInLinesOfTheirOwn()
    {
        CardCatalog catalog = TestGames.Add(
            """
            "ox": {
              "title": "Ox", "kind": "creature", "cost": 3, "attack": 3, "health": 3, "keywords": ["Leech", "Rush"], "locksShards": 2,
              "abilities": [
                { "kind": "moment", "when": "dies", "effects": [{ "do": "draw", "amount": 1 }] },
                { "kind": "used", "shards": 1, "effects": [{ "do": "heal", "amount": 1, "target": "you" }] }
              ]
            }
            """);
        CardWords words = Load(WordsText, catalog);
        PrintedCard ox = catalog.Find("ox")!;

        Assert.Equal("Rush, Leech\n2 shards stay spent.\nWhen it dies, draw a card.\nPay a shard: Heal you by 1.", words.Describe(ox));
        Assert.Equal(["When it dies, draw a card.", "Pay a shard: Heal you by 1."], words.DescribeAbilities(ox));
        Assert.Equal("Attacks at once.", words.Explain(CardKeyword.AttacksAtOnce));
    }

    [Fact]
    public void ACardThatOnlyFightsSaysNothing()
    {
        PrintedCard plain = TestGames.Forest.Cards.First(card => card.Keywords.Count == 0 && card.Abilities.Count == 0 && card.LocksShards == 0);

        Assert.Empty(Load(WordsText, TestGames.Forest).Describe(plain));
    }

    [Fact]
    public void ACardOfAnotherCatalogIsRefused()
    {
        CardWords words = Load(WordsText, TestGames.Forest);
        Assert.Throws<ArgumentException>(() => words.Describe(TestGames.Crowns.Find("whisper")!));
    }

    [Fact]
    public void WordsThatNoCardNeedsCanBeLeftOut()
    {
        const string OnlyJoins = """
            { "formatVersion": 1, "joins": { "list": "{first}, {second}", "then": "{first}, {second}", "and": "{first}, {second}", "sentence": "{text}" } }
            """;
        CardWords words = Load(OnlyJoins, TestGames.Crowns);

        Assert.Empty(words.Describe(TestGames.Crowns.Find("whisper")!));
        Assert.Null(words.Explain(CardKeyword.Flies));
    }

    [Theory]
    [InlineData("    \"draw\": {", "    \"otherDraws\": {", "effects", "There are no words for 'draw', and the card 'card' needs them")]
    [InlineData("    { \"when\": \"dies\"", "    { \"when\": \"turnBegins\"", "moments", "There are no words for 'dies', and the card 'card' needs them")]
    public void AMissingWordIsReportedOnceWithItsPlace(string from, string to, string group, string expected)
    {
        // The line with the word goes, and the next one stays.
        string text = WordsText.ReplaceLineEndings("\n");
        string changed = text.Remove(text.IndexOf(from, StringComparison.Ordinal), text.IndexOf(to, StringComparison.Ordinal) - text.IndexOf(from, StringComparison.Ordinal));
        int line = changed[..changed.IndexOf($"\n  \"{group}\": ", StringComparison.Ordinal)].Count(character => character == '\n') + 2;
        const string Draw = """{ "do": "draw", "amount": 1 }""";
        CardCatalog catalog = TestGames.Add($"{Creature("card", When("dies", Draw))}, {Creature("other", When("dies", Draw))}");

        string message = Assert.Throws<ShvlchckException>(() => Load(changed, catalog)).Message;

        Assert.StartsWith($"SHV42001: card-words.json, line {line}, column ", message, StringComparison.Ordinal);
        Assert.Contains(expected, message, StringComparison.Ordinal);
        Assert.DoesNotContain(Environment.NewLine, message, StringComparison.Ordinal);
    }

    [Fact]
    public void AMissingGroupIsReportedAtTheBeginningOfTheFile()
    {
        const string OnlyJoins = """
            { "formatVersion": 1, "joins": { "list": "{first}, {second}", "then": "{first}, {second}", "and": "{first}, {second}", "sentence": "{text}" } }
            """;
        string message = Assert.Throws<ShvlchckException>(() => Load(OnlyJoins, TestGames.Add(Creature("card", When("dies", Heal(1)))))).Message;

        Assert.Contains("card-words.json, line 1, column 1: There is no 'targets', and the card 'card' needs the words for 'you' in it.", message, StringComparison.Ordinal);
        Assert.Contains("There is no 'effects', and the card 'card' needs the words for 'heal' in it.", message, StringComparison.Ordinal);
        Assert.Contains("There is no 'moments', and the card 'card' needs the words for 'dies' in it.", message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("heal {target} by {amount}", "heal {target} by {number}", "There is nothing to put in the place of {number}. This text can have {amount} and {target}.")]
    [InlineData("heal {target} by {amount}", "heal {target}", "does not say {amount}")]
    [InlineData("draw {amount} cards", "draw cards", "does not say {amount}")]
    [InlineData("\"text\": \"your friends\"", "\"text\": \"your {count} friends\"", "There is nothing to put in the place of {count}. Leave it out.")]
    [InlineData("\"{first}, then {second}\"", "\"{first}, then that\"", "does not say {second}")]
    [InlineData("when it dies, {effects}", "when it dies", "does not say {effects}")]
    [InlineData("\"when\": \"dies\"", "\"when\": \"played\"", "An entry before this one is for the same")]
    [InlineData("\"target\": \"thisCard\"", "\"target\": \"newcomer\"", "An entry before this one is for the same")]
    [InlineData("\"kinds\": [\"trick\"]", "\"kinds\": [\"captain\", \"creature\"]", "An entry before this one is for the same")]
    [InlineData("\"kinds\": [\"trick\"]", "\"kinds\": [\"spell\"]", "There is no kind 'spell'")]
    [InlineData("\"text\": \"some foe\"", "\"text\": \"some foe\", \"again\": \"it\"", "Only a target that begins with 'chosen' is the same one again")]
    [InlineData("\"Ghost\":", "\"Spirit\":", "There is no keyword 'Spirit'")]
    [InlineData("\"Ghost\":", "\"Spirit\":", "The keyword 'Ghost' is not explained")]
    [InlineData("\"sprout\":", "\"shoot\":", "There is no token 'shoot'")]
    [InlineData("\"sprout\":", "\"bat\":", "There is no token 'bat'")]
    public void AWrongWordIsReportedWithItsPlace(string from, string to, string expected)
    {
        Assert.Contains(from, WordsText, StringComparison.Ordinal);
        string message = Assert.Throws<ShvlchckException>(() => Load(WordsText.Replace(from, to, StringComparison.Ordinal), TestGames.Forest)).Message;

        Assert.Matches("^SHV42001: card-words[.]json, line [0-9]+, column [0-9]+: ", message);
        Assert.Contains(expected, message, StringComparison.Ordinal);
    }

    /// <summary>Gives the lines of the only card in a text.</summary>
    private static IReadOnlyList<string> DescribeAbilities(string card)
    {
        CardCatalog catalog = TestGames.Add(card);
        return Load(WordsText, catalog).DescribeAbilities(catalog.Find("card")!);
    }

    private static CardWords Load(string words, CardCatalog catalog)
    {
        using TestFolder folder = new();
        folder.Write("card-words.json", words);
        using GameData data = GameData.OpenFolder(folder.Path);
        return CardWords.Load(data, catalog, "card-words.json");
    }
}
