// 270101_code
// 270101_documentation
using static Shvlchck.CardMatches.Tests.TestCards;

namespace Shvlchck.CardMatches.Tests;

/// <summary>In which order abilities take place, and what becomes of one whose card is not what it was any more.</summary>
public sealed class AbilityQueueTests
{
    private const int LifeAtStart = 20;

    /// <summary>The second one sees the first one go. But when its turn comes, it is gone too, so only the one that is left does something.</summary>
    [Fact]
    public void TwoCardsThatDieTogetherGoOneAfterTheOther()
    {
        TestMatch game = new(
            Creature("first", When("allyDies", Heal(1)))
            + "," + Creature("second", When("allyDies", Heal(10)) + "," + When("dies", Heal(100)))
            + "," + Creature("third", When("allyDies", Heal(1000)), 1, 9)
            + "," + Trick("quake", Damage(5, "allCards")));
        _ = game.PutOnTable(0, "first");
        _ = game.PutOnTable(0, "second");
        _ = game.PutOnTable(0, "third");
        _ = game.Play(0, "quake");

        Assert.Equal(["quake", "third", "second", "third"], ListAbilities(game));
        Assert.Equal(LifeAtStart + 2100, game.LifeOfAttacker);
    }

    [Fact]
    public void AnAbilityThatBeginsAnotherOneComesToItsEndFirst()
    {
        TestMatch game = new(
            Creature("bomb", When("dies", Damage(2, "allOthers")), 1, 1)
            + "," + Trick("spark", Damage(1, "chosenCard") + "," + Heal(1)));
        int bomb = game.PutOnTable(0, "bomb");
        int other = game.PutOnTable(1, "bomb");
        int wolf = game.PutOnTable(1, "wolf");
        _ = game.Play(0, "spark", MatchTarget.OfCard(bomb));
        MatchEventKind[] kinds = [.. game.GetEvents().Select(happened => happened.Kind)];

        Assert.True(Array.IndexOf(kinds, MatchEventKind.PlayerHealed) < Array.IndexOf(kinds, MatchEventKind.Destroyed));
        Assert.Equal(["spark", "bomb", "bomb"], ListAbilities(game));
        Assert.Equal((false, false, false), (game.IsOnTable(bomb), game.IsOnTable(other), game.IsOnTable(wolf)));
    }

    [Fact]
    public void WithoutWhatLastsOthersDie()
    {
        TestMatch game = new(
            Creature("chief", Always("""{ "do": "strengthen", "health": 2, "target": "otherAllies" }"""))
            + "," + Trick("axe", Do("destroy", "chosenEnemy")));
        int chief = game.PutOnTable(1, "chief");
        int wolf = game.PutOnTable(1, "wolf");
        game.State.Cards[wolf].Damage = 3;
        game.Match.Table.Settle();
        Assert.True(game.IsOnTable(wolf));
        _ = game.Play(0, "axe", MatchTarget.OfCard(chief));

        Assert.True(game.IsInGraveyard(wolf, side: 1));
    }

    /// <summary>It works for the side on which its card was. But its condition looks at the side on which the card is now.</summary>
    [Fact]
    public void ACardCanChangeSidesWhileItsAbilityWaits()
    {
        TestMatch game = new(
            Creature("turncoat", When("damaged", Heal(1)) + "," + When("damaged", Heal(10), "\"isOwnTurn\": true") + "," + When("damaged", Heal(100), "\"isOwnTurn\": false"), 1, 5)
            + "," + Trick("charm", Damage(1, "chosenEnemy") + "," + Do("takeOver", "chosenEnemy")));
        int turncoat = game.PutOnTable(1, "turncoat");
        _ = game.Play(0, "charm", MatchTarget.OfCard(turncoat));

        Assert.Equal(0, game.Look(turncoat).Side);
        Assert.Equal((LifeAtStart, LifeAtStart + 11), (game.LifeOfAttacker, game.LifeOfDefender));
    }

    /// <summary>Only one token can be there, so the stone gets the number of the seed while two abilities of the seed wait.</summary>
    [Fact]
    public void TheNumberOfATokenCanBelongToAnotherOneWhileItsAbilityWaits()
    {
        string seed = Creature(
            "seed", When("damaged", Heal(100)) + "," + When("dies", Damage(1, "otherPlayer")), 1, 3, """ "isToken": true, "keywords": ["Leech"], """);
        CardCatalog catalog = TestGames.Add(
            seed + "," + Creature("stone", "", 0, 9, """ "isToken": true, """)
                + "," + Trick("press", Damage(1, "chosenAlly") + "," + Do("sacrifice", "chosenAlly") + """, { "do": "makeTokens", "token": "stone" }"""),
            rules => rules with { MostTokens = 1 });
        TestMatch game = new(catalog);
        int token = game.Match.Table.MakeToken(catalog.Find("seed")!, 0)!.Value;
        _ = game.Play(0, "press", MatchTarget.OfCard(token));

        Assert.Equal("stone", game.Look(token).Printed.Name);
        Assert.Equal((LifeAtStart + 1, LifeAtStart - 1), (game.LifeOfAttacker, game.LifeOfDefender));
        MatchEvent began = game.GetEvents().Last(happened => happened.Kind == MatchEventKind.AbilityBegan);
        MatchEvent hurt = game.GetEvents().Last(happened => happened.Kind == MatchEventKind.PlayerDamaged);
        Assert.Equal((null, "seed", null, "seed"), (began.Card, began.Printed!.Name, hurt.Other, hurt.OtherPrinted!.Name));
    }

    [Fact]
    public void AnEffectDoesNotReachANewTokenWithTheNumberOfTheChosenOne()
    {
        CardCatalog catalog = TestGames.Add(
            Trick("press", Do("sacrifice", "chosenAlly") + """, { "do": "makeTokens", "token": "sprout" }, """ + Strengthen(5, 5, "chosenAlly")),
            rules => rules with { MostTokens = 1 });
        TestMatch game = new(catalog);
        int token = game.Match.Table.MakeToken(catalog.Find("sprout")!, 0)!.Value;
        _ = game.Play(0, "press", MatchTarget.OfCard(token));

        Assert.Equal((true, 1), (game.IsOnTable(token), game.Look(token).Attack));
    }

    [Fact]
    public void WithoutItsTargetOnlyTheOtherEffectsHappen()
    {
        TestMatch game = new(
            Creature("storm", When("spellPlayed", Damage(9, "allEnemies")))
            + "," + Trick("plan", Do("returnToHand", "chosenEnemy") + "," + Heal(1))
            + "," + Trick("wind", Do("returnToHand", "chosenEnemy")));
        _ = game.PutOnTable(0, "storm");
        _ = game.Play(0, "plan", MatchTarget.OfCard(game.PutOnTable(1, "wolf")));
        Assert.Equal((0, LifeAtStart + 1), (game.CountHand(1), game.LifeOfAttacker));
        Assert.Null(game.GetEvents().Last(happened => happened.Kind == MatchEventKind.AbilityBegan).Target);

        _ = game.Play(0, "wind", MatchTarget.OfCard(game.PutOnTable(1, "wolf")));
        Assert.Equal(["storm", "plan", "storm"], ListAbilities(game));
    }

    [Fact]
    public void AbilitiesThatNeverEndAreStopped()
    {
        TestMatch game = new(Creature("itch", When("damaged", Damage(1, "thisCard")), 1, 9999) + "," + Trick("poke", Damage(1, "chosenCard")));
        int itch = game.PutOnTable(0, "itch");
        _ = game.Play(0, "poke", MatchTarget.OfCard(itch));

        Assert.Equal(5000, game.Look(itch).Damage);
        Assert.Equal(MatchPhase.Turn, game.Match.Phase);
        Assert.Equal(MatchEventKind.AbilitiesStopped, game.GetEvents()[^1].Kind);
        _ = game.Play(0, "poke", MatchTarget.OfCard(itch));
        Assert.Equal(9999, game.State.Cards[itch].Damage + (game.IsOnTable(itch) ? 0 : 9999));
    }

    private static IEnumerable<string> ListAbilities(TestMatch game)
    {
        return game.GetEvents().Where(happened => happened.Kind == MatchEventKind.AbilityBegan).Select(happened => happened.Printed!.Name);
    }
}
