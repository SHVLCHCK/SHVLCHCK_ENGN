// 270102_code
// 270102_documentation
using static Shvlchck.CardMatches.Tests.TestCards;

namespace Shvlchck.CardMatches.Tests;

/// <summary>What each effect does.</summary>
public sealed class AbilityEffectTests
{
    private const string Draw = """{ "do": "draw", "amount": 1 }""";

    [Fact]
    public void DamageCountsForEachAndHealsAsMuchAsWasDealt()
    {
        TestMatch game = new(
            Trick("swarm", """{ "do": "damage", "amount": 2, "forEach": "allies", "target": "otherPlayer" }""")
            + "," + Trick("drain", """{ "do": "damage", "amount": 3, "target": "chosenEnemyOrPlayer", "healsYou": true }"""));
        _ = game.PutOnTable(0, "wolf");
        _ = game.PutOnTable(0, "wolf");
        _ = game.Play(0, "swarm");
        Assert.Equal(16, game.LifeOfDefender);

        int turtle = game.PutOnTable(1, "turtle");
        _ = game.Play(0, "drain", MatchTarget.OfCard(turtle));
        Assert.Equal((2, 22), (game.Look(turtle).Damage, game.LifeOfAttacker));
        _ = game.Play(0, "drain", MatchTarget.OfPlayer(1));
        Assert.Equal((13, 25), (game.LifeOfDefender, game.LifeOfAttacker));
    }

    [Fact]
    public void HealingTakesDamageAwayAndGivesLifeWithoutALimit()
    {
        TestMatch game = new(Trick("bandage", Heal(3, "chosenAnybody")));
        int bear = game.PutOnTable(0, "bear");
        game.State.Cards[bear].Damage = 2;
        _ = game.Play(0, "bandage", MatchTarget.OfCard(bear));
        _ = game.Play(0, "bandage", MatchTarget.OfPlayer(0));

        Assert.Equal((0, 23), (game.Look(bear).Damage, game.LifeOfAttacker));
        Assert.Contains(game.GetEvents(), happened => happened is { Kind: MatchEventKind.CardHealed, Amount: 2 });
    }

    [Fact]
    public void StrengthLastsForTheTurnOrForGood()
    {
        TestMatch game = new(Trick("song", Strengthen(1, 2, "chosenAlly")) + "," + Trick("shout", Strengthen(3, 1, "chosenAlly", thisTurn: true)));
        int wolf = game.PutOnTable(0, "wolf");
        _ = game.Play(0, "song", MatchTarget.OfCard(wolf));
        _ = game.Play(0, "shout", MatchTarget.OfCard(wolf));
        Assert.Equal((6, 5), (game.Look(wolf).Attack, game.Look(wolf).Health));
        Assert.Contains(game.GetEvents(), happened => happened is { Kind: MatchEventKind.NumbersChanged, Amount: 3, HealthAmount: 1 });
        game.Do(MatchChoice.EndTurn());

        Assert.Equal((3, 4), (game.Look(wolf).Attack, game.Look(wolf).Health));
    }

    [Fact]
    public void WithoutHealthACardIsGoneAlsoWhenItCouldSurvive()
    {
        TestMatch game = new(Trick("curse", Strengthen(0, -3, "chosenEnemy")));
        int troll = game.PutOnTable(1, "troll");
        _ = game.Play(0, "curse", MatchTarget.OfCard(troll));

        Assert.True(game.IsInGraveyard(troll, side: 1));
    }

    [Fact]
    public void AKeywordIsGivenForTheTurnOrForGood()
    {
        TestMatch game = new(
            Trick("wings", """{ "do": "giveKeyword", "keyword": "Wings", "target": "chosenAlly" }""")
            + "," + Trick("run", """{ "do": "giveKeyword", "keyword": "Rush", "target": "chosenAlly", "thisTurn": true }"""));
        int wolf = game.PutOnTable(0, "wolf");
        _ = game.Play(0, "wings", MatchTarget.OfCard(wolf));
        _ = game.Play(0, "run", MatchTarget.OfCard(wolf));
        Assert.Equal([CardKeyword.AttacksAtOnce, CardKeyword.Flies], game.Look(wolf).Keywords.ToList());
        Assert.Contains(game.GetEvents(), happened => happened is { Kind: MatchEventKind.KeywordGiven, Keyword: CardKeyword.Flies });
        game.Do(MatchChoice.EndTurn());

        Assert.Equal([CardKeyword.Flies], game.Look(wolf).Keywords.ToList());
    }

    [Fact]
    public void OnlyASacrificeIsStrongerThanSurviving()
    {
        TestMatch game = new(Trick("axe", Do("destroy", "chosenEnemy")) + "," + Trick("altar", Do("sacrifice", "chosenEnemy")));
        int troll = game.PutOnTable(1, "troll");
        int other = game.PutOnTable(1, "troll");
        _ = game.Play(0, "axe", MatchTarget.OfCard(troll));
        _ = game.Play(0, "altar", MatchTarget.OfCard(other));

        Assert.Equal((true, true, false), (game.IsOnTable(troll), game.Look(troll).IsExhausted, game.IsOnTable(other)));
    }

    [Fact]
    public void CardsGoBackToTheHandAndAreExhaustedOrFrozen()
    {
        TestMatch game = new(
            Trick("wind", Do("returnToHand", "chosenEnemy")) + "," + Trick("sleep", Do("exhaust", "chosenEnemy")) + "," + Trick("ice", Do("freeze", "chosenEnemy")));
        int[] wolves = [game.PutOnTable(1, "wolf"), game.PutOnTable(1, "wolf"), game.PutOnTable(1, "wolf")];
        _ = game.Play(0, "wind", MatchTarget.OfCard(wolves[0]));
        _ = game.Play(0, "sleep", MatchTarget.OfCard(wolves[1]));
        _ = game.Play(0, "ice", MatchTarget.OfCard(wolves[2]));

        Assert.Equal(game.Match.Places.GetHand(1), game.Look(wolves[0]).Place);
        Assert.Equal((true, false), (game.Look(wolves[1]).IsExhausted, game.Look(wolves[1]).IsFrozen));
        game.Do(MatchChoice.EndTurn());
        Assert.Equal((false, true), (game.Look(wolves[1]).IsExhausted, game.Look(wolves[2]).IsExhausted));
    }

    [Fact]
    public void AReactionCanTakeTheAttackerOutOfTheFight()
    {
        TestMatch game = new(Other("mist", "answer", When("played", Do("leaveFight", "chosenAttacker"))));
        int wolf = game.PutOnTable(0, "wolf");
        int mist = game.PutInHand(1, "mist");
        game.Do(MatchChoice.Attack(wolf));
        Assert.Equal(MatchRefusal.NeedsTarget, game.Match.Check(MatchChoice.Play(mist)));
        game.Do(MatchChoice.Play(mist, MatchTarget.OfCard(wolf)));

        Assert.Equal((MatchPhase.Turn, 0, 20), (game.Match.Phase, game.Match.Chooser, game.LifeOfDefender));
        Assert.Equal((true, false), (game.Look(wolf).IsExhausted, game.Look(wolf).IsAttacking));
    }

    [Fact]
    public void CardsAreTakenOverAndCopied()
    {
        TestMatch game = new(Trick("charm", Do("takeOver", "chosenEnemy")) + "," + Trick("mirror", Do("copy", "chosenAlly")));
        int bear = game.PutOnTable(1, "bear");
        _ = game.Play(0, "charm", MatchTarget.OfCard(bear));
        Assert.Equal(0, game.Look(bear).Side);
        _ = game.Play(0, "mirror", MatchTarget.OfCard(bear));

        Assert.Equal(["bear", "bear"], game.GetNames(0));
    }

    /// <summary>A card that is played does not see who leaves for it, so one that is taken does not either.</summary>
    [Fact]
    public void ATakenCaptainDoesNotSeeWhoLeavesForIt()
    {
        string abilities = When("enemyDies", Draw) + "," + When("allyDies", Draw);
        string duke = $$""" "duke": { "title": "A", "kind": "captain", "attack": 2, "health": 2, "abilities": [{{abilities}}] } """;
        TestMatch game = new(Trick("charm", Do("takeOver", "chosenEnemy")) + "," + duke);
        int queen = game.PutOnTable(0, "queen");
        int taken = game.PutOnTable(1, "duke");
        _ = game.Play(0, "charm", MatchTarget.OfCard(taken));

        Assert.True(game.IsInGraveyard(queen, side: 0));
        Assert.Equal(["duke"], game.GetNames(0));
        Assert.Equal((0, 0), (game.CountHand(0), game.CountHand(1)));
    }

    /// <summary>That is so while the rules allow a copy of it.</summary>
    [Fact]
    public void ACopyOfTheOwnCaptainTakesItsPlace()
    {
        TestMatch game = new(Trick("mirror", Do("copy", "chosenAlly")));
        int queen = game.PutOnTable(0, "queen");
        _ = game.Play(0, "mirror", MatchTarget.OfCard(queen));

        Assert.True(game.IsInGraveyard(queen, side: 0));
        Assert.Equal(["queen"], game.GetNames(0));
    }

    [Fact]
    public void ACardThatCannotBeCopiedIsNoTargetForACopy()
    {
        TestMatch game = new(TestGames.Add(
            Trick("mirror", Strengthen(1, 1, "chosenAlly") + "," + Do("copy", "chosenAlly") + "," + Draw)
            + "," + Trick("song", Strengthen(1, 1, "chosenAlly")) + "," + Trick("echo", Do("copy", "allAllies")),
            WithoutCopiesOfCaptains));
        int queen = game.PutOnTable(0, "queen");
        int mirror = game.PutInHand(0, "mirror");
        Assert.Equal(MatchRefusal.CannotBeTarget, game.Match.Check(MatchChoice.Play(mirror, MatchTarget.OfCard(queen))));
        int wolf = game.PutOnTable(0, "wolf");
        Assert.Equal(MatchRefusal.CannotBeTarget, game.Match.Check(MatchChoice.Play(mirror, MatchTarget.OfCard(queen))));
        game.Do(MatchChoice.Play(mirror, MatchTarget.OfCard(wolf)));
        _ = game.Play(0, "song", MatchTarget.OfCard(queen));
        _ = game.Play(0, "echo");

        Assert.Equal(["queen", "wolf", "wolf", "wolf", "wolf"], game.GetNames(0));
        Assert.Equal((4, 1), (game.Look(queen).Attack, game.CountHand(0)));
    }

    /// <summary>The rest of the card still happens, as for every card without a target.</summary>
    [Fact]
    public void ACopyWithoutATargetCanBePlayedAllTheSame()
    {
        TestMatch game = new(TestGames.Add(Trick("mirror", Do("copy", "chosenAlly") + "," + Draw), WithoutCopiesOfCaptains));
        int queen = game.PutOnTable(0, "queen");
        _ = game.Play(0, "mirror");

        Assert.Equal(["queen"], game.GetNames(0));
        Assert.True(game.IsOnTable(queen));
        Assert.Equal(1, game.CountHand(0));
    }

    /// <summary>Otherwise each copy would do it again, until the table is full.</summary>
    [Fact]
    public void ACardNeverCopiesItself()
    {
        TestMatch game = new(Creature("weaver", When("played", Do("copy", "chosenAlly"))));
        _ = game.Play(0, "weaver");
        Assert.Equal(["weaver"], game.GetNames(0));

        int wolf = game.PutOnTable(0, "wolf");
        _ = game.Play(0, "weaver", MatchTarget.OfCard(wolf));
        Assert.Equal(["weaver", "wolf", "weaver", "wolf"], game.GetNames(0));
    }

    [Fact]
    public void ACardDoesNotCopyItselfWhenItsAbilityIsUsed()
    {
        TestMatch game = new(Creature("weaver", Use("\"exhausts\": true", Do("copy", "chosenAlly"))));
        int weaver = game.PutOnTable(0, "weaver");
        Assert.Equal(MatchRefusal.NoTarget, game.Match.Check(MatchChoice.UseAbility(weaver, 0)));
        int wolf = game.PutOnTable(0, "wolf");
        Assert.Equal(MatchRefusal.CannotBeTarget, game.Match.Check(MatchChoice.UseAbility(weaver, 0, MatchTarget.OfCard(weaver))));
        List<MatchTarget> targets = [];
        game.Match.ListTargets(MatchChoice.UseAbility(weaver, 0), targets);

        Assert.Equal([MatchTarget.OfCard(wolf)], targets);
    }

    [Theory]
    [InlineData("allAllies")]
    [InlineData("allCards")]
    public void ACardThatCopiesAGroupIsNotInIt(string group)
    {
        TestMatch game = new(Creature("weaver", When("played", Do("copy", group))));
        _ = game.PutOnTable(0, "wolf");
        _ = game.Play(0, "weaver");

        Assert.Equal(["wolf", "weaver", "wolf"], game.GetNames(0));
    }

    /// <summary>Only a copy goes on without end. A card that helps an own one can help itself when it is alone.</summary>
    [Fact]
    public void ACardCanStrengthenItself()
    {
        TestMatch game = new(Creature("elder", When("played", Strengthen(1, 1, "chosenAlly"))));
        int elder = game.Play(0, "elder");

        Assert.Equal((3, 3), (game.Look(elder).Attack, game.Look(elder).Health));
    }

    [Fact]
    public void AFightOutsideOfAnAttackHurtsBoth()
    {
        TestMatch game = new(Creature("bully", When("played", Do("fight", "chosenEnemy")), 3, 5));
        int bear = game.PutOnTable(1, "bear");
        int bully = game.Play(0, "bully", MatchTarget.OfCard(bear));

        Assert.Equal((3, 4), (game.Look(bear).Damage, game.Look(bully).Damage));
    }

    [Fact]
    public void TokensComeWhileThereIsRoom()
    {
        TestMatch game = new(
            Trick("nest", """{ "do": "makeTokens", "token": "sprout", "amount": 3 }""")
            + "," + Trick("weeds", """{ "do": "makeTokens", "token": "sprout", "player": "otherPlayer" }"""));
        _ = game.Play(0, "nest");
        _ = game.Play(0, "nest");
        _ = game.Play(0, "nest");
        _ = game.Play(0, "weeds");

        Assert.Equal((7, 1), (game.GetNames(0).Count, game.GetNames(1).Count));
    }

    [Fact]
    public void HandsAndDecksLoseCards()
    {
        TestMatch game = new(
            Trick("gossip", """{ "do": "draw", "amount": 1, "player": "otherPlayer" }, { "do": "discard", "amount": 9, "player": "otherPlayer" }""")
            + "," + Trick("flood", """{ "do": "putAwayFromDeck", "amount": 400, "player": "otherPlayer" }"""));
        int wolf = game.PutInHand(1, "wolf");
        _ = game.Play(0, "gossip");
        Assert.True(game.IsInGraveyard(wolf, side: 1));
        Assert.Equal((0, 2), (game.CountHand(1), game.GetEvents().Count(happened => happened.Kind == MatchEventKind.CardDiscarded)));
        _ = game.Play(0, "flood");

        // Only drawing from an empty deck ends a match.
        Assert.Equal((0, false), (game.State.Table.Count(game.Match.Places.GetDeck(1)), game.Match.IsOver));
    }

    [Fact]
    public void ACardIsFoundInTheDeckByItsKindItsCostAndItsGroup()
    {
        TestMatch game = new(
            Trick("map", """{ "do": "findInDeck", "kinds": ["captain"] }""")
            + "," + Trick("net", """{ "do": "findInDeck", "kinds": ["creature"], "mostCost": 1 }""")
            + "," + Creature("cousin", When("played", """{ "do": "findInDeck", "kinds": ["captain"], "sameGroup": true }"""), more: """ "group": "ash", """));
        _ = game.Play(0, "map");
        _ = game.Play(0, "net");
        _ = game.Play(0, "cousin");
        PrintedCard[] found = [.. game.GetEvents().Where(happened => happened.Kind == MatchEventKind.CardFound).Select(happened => happened.Printed!)];

        Assert.Equal(3, game.CountHand(0));
        Assert.Equal(("captain", "creature", "king"), (found[0].Kind, found[1].Kind, found[2].Name));
        Assert.InRange(found[1].Cost, 0, 1);
    }

    [Fact]
    public void WhatIsFoundWithAFullHandIsPutAway()
    {
        TestMatch game = new(Trick("map", """{ "do": "findInDeck", "kinds": ["captain"] }"""));
        game.Match.Table.Draw(0, 10);
        _ = game.Play(0, "map");

        Assert.Equal(10, game.CountHand(0));
        Assert.Contains(game.GetEvents(), happened => happened is { Kind: MatchEventKind.CardFoundTooMany, Printed.Kind: "captain" });
    }

    [Fact]
    public void TheDeckIsShuffledAlsoWhenNothingWasFound()
    {
        TestMatch game = new(Trick("map", """{ "do": "findInDeck", "kinds": ["captain"], "mostCost": 1 }"""));
        int[] before = game.State.Table.GetCards(game.Match.Places.GetDeck(0)).ToArray();
        int map = game.Play(0, "map");

        Assert.Equal(0, game.CountHand(0));
        Assert.NotEqual(before.Where(card => card != map), game.State.Table.GetCards(game.Match.Places.GetDeck(0)).ToArray());
        Assert.Contains(game.GetEvents(), happened => happened.Kind == MatchEventKind.DeckShuffled);
    }

    /// <summary>The most expensive one that fits comes back, and of several with the same cost the one that came into the match first.</summary>
    [Fact]
    public void TheBestCardComesBackFromTheGraveyard()
    {
        TestMatch game = new(
            Trick("dig", """{ "do": "bringBackToHand", "kinds": ["creature", "captain"], "mostCost": 3 }""")
            + "," + Trick("rise", """{ "do": "bringBackToTable", "kinds": ["creature", "captain"], "mostCost": 3 }"""));

        foreach (string name in new[] { "wolf", "queen", "bear", "monk", "boar" })
        {
            game.Match.Table.Destroy(game.PutOnTable(0, name));
        }

        _ = game.Play(0, "dig");
        _ = game.Play(0, "rise");

        Assert.Equal("boar", game.State.GetPrinted(game.State.Table.GetCards(game.Match.Places.GetHand(0))[0]).Name);
        Assert.Equal(["monk"], game.GetNames(0));
    }

    [Fact]
    public void ExtraShardsAreSpentFirstAndAreGoneAfterTheTurn()
    {
        TestMatch game = new(Trick("coin", """{ "do": "addExtraShards", "amount": 2 }"""));
        game.PutShards(0, "mouse", 2);
        _ = game.Play(0, "coin");
        Assert.Equal(4, game.State.CountReadyShards(0));
        game.Do(MatchChoice.Play(game.PutInHand(0, "wolf")));
        Assert.Equal((0, 2), (game.State.Sides[0].ExtraShards, game.State.CountReadyShards(0)));
        _ = game.Play(0, "coin");
        game.Do(MatchChoice.EndTurn());

        Assert.Equal(0, game.State.Sides[0].ExtraShards);
    }

    [Fact]
    public void ShardsFromTheDeckStopAtTheMost()
    {
        TestMatch game = new(Trick("rain", """{ "do": "addShardsFromDeck", "amount": 3 }"""));
        game.PutShards(0, "mouse", 3);
        game.PutShards(0, "wolf", 3);
        game.PutShards(0, "bear", 3);
        _ = game.Play(0, "rain");

        Assert.Equal(10, game.State.Table.Count(game.Match.Places.GetShards(0)));
        Assert.Single(game.GetEvents(), happened => happened.Kind == MatchEventKind.ShardAddedFromDeck);
    }

    [Fact]
    public void WhatLastsHoldsOnlyWhileItsCardIsThere()
    {
        TestMatch game = new(
            Creature(
                "chief",
                Always("""
                    { "do": "strengthen", "attack": 2, "health": 1, "target": "otherAllies" },
                    { "do": "giveKeyword", "keyword": "Wings", "target": "otherAllies" }
                    """)));
        int chief = game.PutOnTable(0, "chief");
        int wolf = game.PutOnTable(0, "wolf");
        int enemy = game.PutOnTable(1, "wolf");
        Assert.Equal((4, 3, true), (game.Look(wolf).Attack, game.Look(wolf).Health, game.Look(wolf).Keywords.Contains(CardKeyword.Flies)));
        Assert.Equal((2, 2), (game.Look(chief).Attack, game.Look(enemy).Attack));
        game.Match.Table.Destroy(chief);

        Assert.Equal((2, 2, false), (game.Look(wolf).Attack, game.Look(wolf).Health, game.Look(wolf).Keywords.Contains(CardKeyword.Flies)));
    }

    [Theory]
    [InlineData("thisCard", 1, 0, 0)]
    [InlineData("allAllies", 1, 1, 0)]
    [InlineData("otherAllies", 0, 1, 0)]
    [InlineData("allEnemies", 0, 0, 1)]
    [InlineData("allOthers", 0, 1, 1)]
    [InlineData("allCards", 1, 1, 1)]
    public void WhatLastsHoldsForItsTarget(string target, int itself, int ally, int enemy)
    {
        TestMatch game = new(Creature("sun", Always($$"""{ "do": "strengthen", "attack": 1, "target": "{{target}}" }""")));
        int sun = game.PutOnTable(0, "sun");
        int wolf = game.PutOnTable(0, "wolf");
        int other = game.PutOnTable(1, "wolf");

        Assert.Equal((2 + itself, 2 + ally, 2 + enemy), (game.Look(sun).Attack, game.Look(wolf).Attack, game.Look(other).Attack));
    }

    [Fact]
    public void WhatLastsFollowsItsConditionAndItsCount()
    {
        TestMatch game = new(
            Creature("owl", Always("""{ "do": "strengthen", "attack": 1, "forEach": "cardsInHand", "target": "thisCard" }""", "\"isOwnTurn\": true"), 0, 2));
        int owl = game.PutOnTable(0, "owl");
        _ = game.PutInHand(0, "wolf");
        _ = game.PutInHand(0, "wolf");
        Assert.Equal(2, game.Look(owl).Attack);
        game.Do(MatchChoice.EndTurn());

        Assert.Equal(0, game.Look(owl).Attack);
    }

    [Fact]
    public void AttackIsNeverBelowNothing()
    {
        TestMatch game = new(Other("gloom", "tool", Always("""{ "do": "strengthen", "attack": -5, "target": "allEnemies" }""")));
        _ = game.PutOnTable(0, "gloom");

        Assert.Equal(0, game.Look(game.PutOnTable(1, "wolf")).Attack);
    }

    /// <summary>A card that costs something costs at least 1, and one that costs nothing can only cost more.</summary>
    [Fact]
    public void CostsChangeOnlyInTheHand()
    {
        TestMatch game = new(
            Other("market", "tool", Always("""{ "do": "changeCost", "amount": -3, "kinds": ["creature"], "player": "you" }"""))
            + "," + Other("tax", "tool", Always("""{ "do": "changeCost", "amount": 2, "player": "otherPlayer" }""")));
        int[] own = [game.PutInHand(0, "bear"), game.PutInHand(0, "mouse"), game.PutInHand(0, "loan"), game.PutInHand(0, "feast")];
        int onTable = game.PutOnTable(0, "bear");
        _ = game.PutOnTable(0, "market");
        Assert.Equal([1, 1, 1, 0], own.Select(card => game.Look(card).Cost));
        Assert.Equal(4, game.Look(onTable).Cost);
        _ = game.PutOnTable(1, "tax");

        Assert.Equal([3, 1, 3, 2], own.Select(card => game.Look(card).Cost));
        game.PutShards(0, "mouse", 2);
        Assert.Equal(MatchRefusal.TooFewShards, game.Match.Check(MatchChoice.Play(own[0])));
    }

    [Fact]
    public void DrawingFollowsTheRulesOfTheHand()
    {
        TestMatch game = new(Creature("reader", When("played", Draw + "," + Draw)));
        _ = game.Play(0, "reader");

        Assert.Equal(2, game.CountHand(0));
    }

    private static CardRulesFile WithoutCopiesOfCaptains(CardRulesFile rules)
    {
        return rules with
        {
            Kinds = rules.Kinds.ToDictionary(
                kind => kind.Key, kind => kind.Key == "captain" ? kind.Value with { CannotBeCopied = true } : kind.Value),
        };
    }
}
