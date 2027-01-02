// 270101_code
// 270101_documentation
using static Shvlchck.CardMatches.Tests.TestCards;

namespace Shvlchck.CardMatches.Tests;

/// <summary>Whom abilities reach, whom a player can choose, and when a player can use an ability.</summary>
public sealed class AbilityTargetTests
{
    private const string Chick = """{ "do": "makeTokens", "token": "sprout" }""";

    [Theory]
    [InlineData("thisCard", "source")]
    [InlineData("allAllies", "ally, source")]
    [InlineData("otherAllies", "ally")]
    [InlineData("allEnemies", "enemy, hidden")]
    [InlineData("allOthers", "ally, enemy, hidden")]
    [InlineData("allCards", "ally, source, enemy, hidden")]
    public void AGroupReachesItsCardsInTheirOrder(string target, string expected)
    {
        TestMatch game = new(Board(When("played", Strengthen(1, 1, target))));
        PutBoard(game);
        _ = game.Play(0, "source");

        Assert.Equal(expected, string.Join(", ", ListReached(game)));
    }

    /// <summary>Chance is asked for both, and never takes the card itself. A hidden card is not safe from chance.</summary>
    [Theory]
    [InlineData("randomEnemy", 1, "hidden")]
    [InlineData("randomOtherAlly", 0, "ally")]
    public void ChanceTakesOneOfAGroup(string target, int chosen, string expected)
    {
        CardCatalog catalog = TestGames.Add(Board(When("played", Strengthen(1, 1, target))));
        TestMatch game = new(catalog, new FixedChance(chosen));
        PutBoard(game);
        _ = game.Play(0, "source");

        Assert.Equal(expected, string.Join(", ", ListReached(game)));
    }

    [Theory]
    [InlineData("chosenAnybody", "ally, shy, enemy, player 0, player 1")]
    [InlineData("chosenEnemyOrPlayer", "enemy, player 1")]
    [InlineData("chosenEnemy", "enemy")]
    [InlineData("chosenAlly", "ally, shy")]
    [InlineData("chosenCard", "ally, shy, enemy")]
    public void APlayerChoosesFromThoseThatAreAllowed(string target, string expected)
    {
        TestMatch game = new(Board(When("played", Damage(1, target))));
        PutBoard(game);
        _ = game.PutOnTable(0, "shy");
        int source = game.PutInHand(0, "source");
        MatchView view = game.Match.CreateView(0);
        List<MatchTarget> targets = [];
        view.ListTargets(MatchChoice.Play(source), targets);

        Assert.Equal(expected, string.Join(", ", targets.Select(it => it.Card is int card ? game.Look(card).Printed.Name : $"{it}")));
        Assert.Equal(MatchRefusal.NeedsTarget, view.Check(MatchChoice.Play(source)));
        Assert.All(targets, it => Assert.Equal(MatchRefusal.None, view.Check(MatchChoice.Play(source, it))));
        Assert.Equal(targets.Count, view.ListChoices().Count(choice => choice.Kind == MatchChoiceKind.Play));
        game.Match.CreateView(1).ListTargets(MatchChoice.Play(source), targets);
        Assert.Empty(targets);
    }

    [Fact]
    public void OnlyTheKindsOfTheAbilityCanBeChosen()
    {
        TestMatch game = new(Trick("crowbar", """{ "do": "destroy", "target": "chosenEnemyOfKind", "targetKinds": ["tool"] }"""));
        int lantern = game.PutOnTable(1, "lantern");
        _ = game.PutOnTable(1, "bridge");
        _ = game.PutOnTable(1, "wolf");
        _ = game.PutOnTable(0, "lantern");
        int crowbar = game.PutInHand(0, "crowbar");
        List<MatchTarget> targets = [];
        game.Match.ListTargets(MatchChoice.Play(crowbar), targets);

        Assert.Equal([MatchTarget.OfCard(lantern)], targets);
        game.Do(MatchChoice.Play(crowbar, targets[0]));
        Assert.True(game.IsInGraveyard(lantern, side: 1));
    }

    /// <summary>Whatever is asked for a card that nobody can choose, the answer is the same. So it says nothing about a hidden one.</summary>
    [Fact]
    public void AWrongTargetIsRefusedWithoutAWordAboutIt()
    {
        TestMatch game = new(Trick("bolt", Damage(1, "chosenEnemyOrPlayer")) + "," + Trick("rest", Heal(1)));
        int bolt = game.PutInHand(0, "bolt");
        int rest = game.PutInHand(0, "rest");
        MatchTarget[] wrong =
        [
            MatchTarget.OfCard(game.PutInHand(1, "wolf")), MatchTarget.OfCard(game.PutInHand(1, "fog")), MatchTarget.OfCard(game.PutOnTable(1, "snake")),
            MatchTarget.OfCard(game.PutOnTable(0, "wolf")), MatchTarget.OfCard(100000), MatchTarget.OfCard(-5), MatchTarget.OfPlayer(0), MatchTarget.OfPlayer(7), default,
        ];

        Assert.All(wrong, target => Assert.Equal(MatchRefusal.CannotBeTarget, game.Match.Check(MatchChoice.Play(bolt, target))));
        Assert.Equal(MatchRefusal.CannotBeTarget, game.Match.Check(MatchChoice.Play(rest, MatchTarget.OfPlayer(0))));
    }

    /// <summary>The card itself is there when its turn comes, so the rules choose it.</summary>
    [Fact]
    public void WithoutATargetACardCanStillBePlayed()
    {
        TestMatch game = new(Creature("coach", When("played", Strengthen(1, 1, "chosenAlly"))));

        Assert.Equal(3, game.Look(game.Play(0, "coach")).Attack);
    }

    [Fact]
    public void AReactionThatNeedsAnAttackerWaitsForOne()
    {
        TestMatch game = new(Other("net", "answer", When("played", Do("leaveFight", "chosenAttacker"))) + "," + Creature("sneak", "", more: """ "keywords": ["Hidden"], """));
        int sneak = game.PutOnTable(0, "sneak");
        _ = game.PutInHand(1, "net");
        game.Do(MatchChoice.Attack(sneak));

        // Nobody can choose the attacker, so nobody is asked for a reaction.
        Assert.Equal((MatchPhase.Turn, 18), (game.Match.Phase, game.LifeOfDefender));
    }

    [Fact]
    public void AnAbilityCostsShardsAndExhaustsItsCard()
    {
        TestMatch game = new(Creature("archer", Use("\"shards\": 2, \"exhausts\": true", Damage(1, "chosenEnemyOrPlayer"))));
        int archer = game.PutOnTable(0, "archer");
        MatchChoice shoot = MatchChoice.UseAbility(archer, 0, MatchTarget.OfPlayer(1));
        Assert.Equal(MatchRefusal.TooFewShards, game.Match.Check(shoot));
        game.PutShards(0, "mouse", 3);
        Assert.Contains(shoot, game.Match.ListChoices());
        game.Do(shoot);

        Assert.Equal((19, 1, true), (game.LifeOfDefender, game.State.CountReadyShards(0), game.Look(archer).IsExhausted));
        Assert.Equal(MatchRefusal.IsExhausted, game.Match.Check(shoot));
        Assert.Equal($"UseAbility {archer} number 0 on player 1", shoot.ToString());
    }

    [Fact]
    public void ANewCardCannotBeExhaustedForItsAbilityUnlessItIsFast()
    {
        string tap = Use("\"exhausts\": true", Heal(1));
        TestMatch game = new(Creature("slow", tap) + "," + Creature("fast", tap, more: """ "keywords": ["Rush"], """) + "," + Other("bell", "tool", tap));

        Assert.Equal(MatchRefusal.CameThisTurn, game.Match.Check(MatchChoice.UseAbility(game.Play(0, "slow"), 0)));
        Assert.Equal(MatchRefusal.None, game.Match.Check(MatchChoice.UseAbility(game.Play(0, "fast"), 0)));
        Assert.Equal(MatchRefusal.None, game.Match.Check(MatchChoice.UseAbility(game.Play(0, "bell"), 0)));
    }

    [Fact]
    public void AnAbilityForOnceATurnComesBackInTheNextOne()
    {
        TestMatch game = new(Creature("monk2", Use("\"oncePerTurn\": true", Heal(1)) + "," + Use("\"oncePerTurn\": true", Heal(10))));
        int monk = game.Play(0, "monk2");
        game.Do(MatchChoice.UseAbility(monk, 0));
        Assert.True(game.Look(monk).HasUsedAbility);
        Assert.Equal(MatchRefusal.UsedThisTurn, game.Match.Check(MatchChoice.UseAbility(monk, 1)));
        game.PassARound();
        game.Do(MatchChoice.UseAbility(monk, 1));

        Assert.Equal(31, game.LifeOfAttacker);
    }

    [Fact]
    public void AnAbilityIsRefusedWithItsReason()
    {
        TestMatch game = new(
            Creature("sage", When("played", Heal(1)) + "," + Use("\"oncePerTurn\": true", Damage(1, "chosenEnemy")) + "," + Use("\"oncePerTurn\": true", Chick, "\"count\": \"allies\", \"atLeast\": 2")));
        int sage = game.PutOnTable(0, "sage");
        int other = game.PutOnTable(1, "sage");

        Assert.Equal(MatchRefusal.NoSuchAbility, game.Match.Check(MatchChoice.UseAbility(sage, 0)));
        Assert.Equal(MatchRefusal.NoSuchAbility, game.Match.Check(MatchChoice.UseAbility(sage, 3)));
        Assert.Equal(MatchRefusal.ConditionNotMet, game.Match.Check(MatchChoice.UseAbility(sage, 2)));
        Assert.Equal(MatchRefusal.NotOnOwnTable, game.Match.Check(MatchChoice.UseAbility(other, 1)));
        Assert.Equal(MatchRefusal.NotOnOwnTable, game.Match.Check(MatchChoice.UseAbility(game.PutInHand(0, "sage"), 1)));
        Assert.Equal(MatchRefusal.NeedsTarget, game.Match.Check(MatchChoice.UseAbility(sage, 1)));
        game.Match.Table.Destroy(other);
        Assert.Equal(MatchRefusal.NoTarget, game.Match.Check(MatchChoice.UseAbility(sage, 1)));
    }

    private static string Board(string abilities)
    {
        return Creature("source", abilities, 1, 5) + "," + Creature("ally") + "," + Creature("enemy")
            + "," + Creature("shy", "", more: """ "keywords": ["Hidden"], """) + "," + Creature("hidden", "", more: """ "keywords": ["Hidden"], """);
    }

    private static void PutBoard(TestMatch game)
    {
        _ = game.PutOnTable(0, "ally");
        _ = game.PutOnTable(1, "enemy");
        _ = game.PutOnTable(1, "hidden");
        _ = game.PutOnTable(0, "lantern");
    }

    private static IEnumerable<string> ListReached(TestMatch game)
    {
        return game.GetEvents().Where(happened => happened.Kind == MatchEventKind.NumbersChanged).Select(happened => happened.Printed!.Name);
    }

    /// <summary>Always chooses the same.</summary>
    private sealed class FixedChance(int chosen) : IMatchChance
    {
        public int Choose(int count)
        {
            return Math.Min(chosen, count - 1);
        }
    }
}
