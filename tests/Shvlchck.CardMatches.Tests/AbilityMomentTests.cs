// 270101_code
// 270101_documentation
using static Shvlchck.CardMatches.Tests.TestCards;

namespace Shvlchck.CardMatches.Tests;

/// <summary>When abilities begin. Each one gives its player life, so the life says how often it happened.</summary>
public sealed class AbilityMomentTests
{
    private const int LifeAtStart = 20;

    [Fact]
    public void PlayedIsForEveryWayOntoTheTable()
    {
        TestMatch game = new(
            Creature("herald", When("played", Heal(1)))
            + "," + Trick("mirror", Do("copy", "chosenAlly"))
            + "," + Trick("grave", """{ "do": "bringBackToTable" }"""));
        int herald = game.Play(0, "herald");
        Assert.Equal(LifeAtStart + 1, game.LifeOfAttacker);

        _ = game.Play(0, "mirror", MatchTarget.OfCard(herald));
        Assert.Equal(LifeAtStart + 2, game.LifeOfAttacker);
        game.Match.Table.Destroy(herald);
        _ = game.Play(0, "grave");

        Assert.Equal(LifeAtStart + 3, game.LifeOfAttacker);
        Assert.True(game.IsOnTable(herald));
    }

    [Fact]
    public void DiesIsForDestroyedAndSacrificedCardsButNotForReturnedOnes()
    {
        TestMatch game = new(Creature("ghost", When("dies", Heal(1))));
        int[] ghosts = [game.PutOnTable(0, "ghost"), game.PutOnTable(0, "ghost"), game.PutOnTable(0, "ghost")];
        game.Match.Table.Destroy(ghosts[0]);
        game.Match.Table.Destroy(ghosts[1], isSacrifice: true);
        game.Match.Table.ReturnToHand(ghosts[2]);
        game.Match.Table.Settle();

        Assert.Equal(LifeAtStart + 2, game.LifeOfAttacker);
    }

    [Fact]
    public void TurnsBeginAndEndOnlyForTheirOwnPlayer()
    {
        TestMatch game = new(Creature("clock", When("turnBegins", Heal(1)) + "," + When("turnEnds", Heal(100))));
        _ = game.PutOnTable(0, "clock");
        game.Do(MatchChoice.EndTurn());
        Assert.Equal(LifeAtStart + 100, game.LifeOfAttacker);
        game.Do(MatchChoice.EndTurn());
        Assert.Equal(LifeAtStart + 101, game.LifeOfAttacker);
        Assert.Equal(LifeAtStart, game.LifeOfDefender);
    }

    [Fact]
    public void AFightHasFourMoments()
    {
        TestMatch game = new(
            Creature("fighter", When("attacks", Heal(1)) + "," + When("blocks", Heal(10)) + "," + When("damaged", Heal(100)) + "," + When("hitsPlayer", Heal(1000)), 1, 5));
        int attacker = game.PutOnTable(0, "fighter");
        int blocker = game.PutOnTable(1, "fighter");
        game.Fight(attacker, blocker);
        Assert.Equal((LifeAtStart + 101, LifeAtStart + 110), (game.LifeOfAttacker, game.LifeOfDefender));

        game.PassARound();
        game.Fight(attacker);
        Assert.Equal((LifeAtStart + 1102, LifeAtStart + 109), (game.LifeOfAttacker, game.LifeOfDefender));
    }

    /// <summary>Only a fight counts as a hit, and damage that armor or a shield stops is none.</summary>
    [Fact]
    public void DamageOutsideOfAFightIsNoHit()
    {
        TestMatch game = new(
            Creature("mage", When("played", Damage(1, "otherPlayer")) + "," + When("hitsPlayer", Heal(1)))
            + "," + Creature("rock", When("damaged", Heal(1)), more: """ "keywords": ["Shell"], """));
        _ = game.Play(0, "mage");
        int rock = game.PutOnTable(0, "rock");
        _ = game.Match.Table.DealDamage(MatchState.NoCard, rock, 1);
        game.Match.Table.Settle();

        Assert.Equal((LifeAtStart, LifeAtStart - 1), (game.LifeOfAttacker, game.LifeOfDefender));
    }

    [Fact]
    public void AlliesAreOtherCardsThatFight()
    {
        TestMatch game = new(
            Creature("captive", When("allyEnters", Heal(1)) + "," + When("allyDies", Heal(10)) + "," + When("enemyDies", Heal(100)))
            + "," + Other("box", "tool", When("allyEnters", Heal(1000))));
        int captive = game.PutOnTable(0, "captive");
        _ = game.PutOnTable(0, "box");
        int wolf = game.PutOnTable(0, "wolf");
        int enemy = game.PutOnTable(1, "wolf");
        int lantern = game.PutOnTable(0, "lantern");
        game.Match.Table.Settle();
        Assert.Equal(LifeAtStart + 1001, game.LifeOfAttacker);

        game.Match.Table.Destroy(lantern);
        game.Match.Table.Destroy(wolf);
        game.Match.Table.Destroy(enemy);
        game.Match.Table.Settle();
        Assert.Equal(LifeAtStart + 1111, game.LifeOfAttacker);
        game.Match.Table.Destroy(captive);
        game.Match.Table.Settle();
        Assert.Equal((LifeAtStart + 1111, LifeAtStart), (game.LifeOfAttacker, game.LifeOfDefender));
    }

    [Fact]
    public void ASpellIsNoticedBeforeItsOwnAbilityAndAReactionIsNot()
    {
        TestMatch game = new(
            Creature("student", When("spellPlayed", Heal(5)))
            + "," + Trick("bolt", Damage(3, "otherPlayer"))
            + "," + Other("parry", "answer", When("played", Heal(1))));
        _ = game.PutOnTable(0, "student");
        _ = game.PutOnTable(1, "student");
        int wolf = game.PutOnTable(0, "wolf");
        _ = game.Play(0, "bolt");
        Assert.Equal(["student", "bolt"], game.GetEvents().Where(it => it.Kind == MatchEventKind.AbilityBegan).Select(it => it.Printed!.Name));
        Assert.Equal((LifeAtStart + 5, LifeAtStart - 3), (game.LifeOfAttacker, game.LifeOfDefender));

        int parry = game.PutInHand(1, "parry");
        game.Do(MatchChoice.Attack(wolf));
        game.Do(MatchChoice.Play(parry));
        Assert.Equal(LifeAtStart - 2, game.LifeOfDefender);
    }

    [Fact]
    public void AShardFromTheHandIsNoticedAndOneFromTheDeckIsNot()
    {
        TestMatch game = new(Creature("gardener", When("shardPut", Heal(1))) + "," + Trick("rain", """{ "do": "addShardsFromDeck", "amount": 2 }"""));
        _ = game.PutOnTable(0, "gardener");
        _ = game.Play(0, "rain");
        Assert.Equal(LifeAtStart, game.LifeOfAttacker);
        game.Do(MatchChoice.PutShard(game.PutInHand(0, "wolf")));

        Assert.Equal(LifeAtStart + 1, game.LifeOfAttacker);
        Assert.Equal(3, game.State.CountReadyShards(0));
    }

    [Theory]
    [InlineData("\"count\": \"allies\", \"atLeast\": 2", true)]
    [InlineData("\"count\": \"allies\", \"atLeast\": 3", false)]
    [InlineData("\"count\": \"allies\", \"atMost\": 1", false)]
    [InlineData("\"count\": \"enemies\", \"atLeast\": 1, \"atMost\": 1", true)]
    [InlineData("\"count\": \"cardsInHand\", \"atMost\": 0", true)]
    [InlineData("\"count\": \"cardsInHand\", \"atLeast\": 1", false)]
    [InlineData("\"count\": \"cardsInGraveyard\", \"atLeast\": 1", false)]
    [InlineData("\"count\": \"shards\", \"atLeast\": 3", true)]
    [InlineData("\"count\": \"life\", \"atMost\": 19", false)]
    [InlineData("\"isOwnTurn\": true", true)]
    [InlineData("\"isOwnTurn\": false", false)]
    [InlineData("\"isOwnTurn\": true, \"count\": \"life\", \"atLeast\": 21", false)]
    public void AConditionDecidesWhenItsTurnComes(string condition, bool isTrue)
    {
        TestMatch game = new(Creature("judge", When("played", Heal(1), condition)));
        _ = game.PutOnTable(0, "wolf");
        _ = game.PutOnTable(1, "wolf");
        game.PutShards(0, "mouse", 3);
        _ = game.Play(0, "judge");

        Assert.Equal(LifeAtStart + (isTrue ? 1 : 0), game.LifeOfAttacker);
        Assert.Equal(isTrue, game.GetEvents().Any(happened => happened.Kind == MatchEventKind.AbilityBegan));
    }
}
