// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;
using Shvlchck.CardMatches.Tests;
using static Shvlchck.CardMatches.Tests.TestCards;

namespace Shvlchck.CardOpponents.Tests;

/// <summary>What the opponent plays and uses in its turn.</summary>
public sealed class PlayTests
{
    [Fact]
    public void ItPlaysTheStrongestCardFirst()
    {
        TestMatch game = new($"{Creature("small")},{Creature("big", attack: 5, health: 5)}");
        _ = game.PutInHand(0, "small");
        int big = game.PutInHand(0, "big");

        Assert.Equal(MatchChoice.Play(big), OpponentTest.AskAfterShard(game));
    }

    [Fact]
    public void OfTwoEqualCardsItPlaysTheOlderOne()
    {
        TestMatch game = new($"{Creature("one")},{Creature("two")}");
        int second = game.PutInHand(0, "two");
        int first = game.PutInHand(0, "one");

        Assert.Equal(MatchChoice.Play(Math.Min(first, second)), OpponentTest.AskAfterShard(game));
    }

    [Fact]
    public void ItTakesTheBestTarget()
    {
        TestMatch game = new(Trick("bolt", Damage(2, "chosenAnybody")));
        _ = game.PutOnTable(0, "bear");
        _ = game.PutOnTable(1, "mouse");
        int wolf = game.PutOnTable(1, "wolf");
        _ = game.PutOnTable(1, "giant");
        int bolt = game.PutInHand(0, "bolt");

        Assert.Equal(MatchChoice.Play(bolt, MatchTarget.OfCard(wolf)), OpponentTest.AskAfterShard(game));
        game.State.Sides[1].Life = 2;
        Assert.Equal(MatchChoice.Play(bolt, MatchTarget.OfPlayer(1)), OpponentTest.AskAfterShard(game));
    }

    [Theory]
    [InlineData(3, false)]
    [InlineData(1, true)]
    public void ItSavesACardThatWouldDoTooLittle(double above, bool expected)
    {
        TestMatch game = new(Trick("bolt", Damage(2, "otherPlayer")));
        _ = game.PutInHand(0, "bolt");

        Assert.Equal(
            expected, OpponentTest.AskAfterShard(game, new CardOpponentFile { Plays = new PlayNumbers { Above = above } }).Kind == MatchChoiceKind.Play);
    }

    [Theory]
    [InlineData("king", "queen", 4, true)]
    [InlineData("king", "queen", 9, false)]
    [InlineData("lantern", "lantern", 5, true)]
    public void AnotherCardThatHasToLeaveCountsAgainstAPlay(string played, string there, double forReplacing, bool expected)
    {
        TestMatch game = new();
        game.PutShards(0, "hound", 3);

        for (int count = 0; count < (there == "lantern" ? 2 : 1); count++)
        {
            _ = game.PutOnTable(0, there);
        }

        _ = game.PutInHand(0, played);
        string kind = game.Match.Catalog.Find(played)!.Kind;
        CardOpponentFile numbers = new()
        {
            Plays = new PlayNumbers { Above = 4, Kinds = new Dictionary<string, PlayKindNumbers> { [kind] = new() { ForReplacing = forReplacing } } },
        };

        Assert.Equal(expected, OpponentTest.AskAfterShard(game, numbers).Kind == MatchChoiceKind.Play);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(0, true)]
    public void ABetterCardThatHasToLeaveCanCountMore(int costOfOldOne, bool expected)
    {
        string place = """{ "title": "A", "kind": "place", "cost": """;
        TestMatch game = new($$""" "old": {{place}} {{costOfOldOne}} }, "new": {{place}} 1 } """);
        game.PutShards(0, "hound", 1);
        _ = game.PutOnTable(0, "old");
        _ = game.PutInHand(0, "new");
        PlayKindNumbers numbers = new() { Points = 5, ForReplacing = 1, ForReplacingBetter = 5 };

        Assert.Equal(
            expected,
            OpponentTest.AskAfterShard(game, new CardOpponentFile { Plays = new PlayNumbers { Kinds = new Dictionary<string, PlayKindNumbers> { ["place"] = numbers } } })
                .Kind == MatchChoiceKind.Play);
    }

    [Theory]
    [InlineData("\"shards\": 1", 0, true)]
    [InlineData("\"shards\": 2", 0, false)]
    [InlineData("\"exhausts\": true", 0, false)]
    [InlineData("\"exhausts\": true", 0.3, true)]
    public void WhatAnAbilityCostsCountsAgainstIt(string price, double lessAbove, bool expected)
    {
        // Drawing a card is worth 3.4, so one shard leaves 2.6, and exhausting the card 2.9.
        TestMatch game = new(Creature("reader", Use(price, """{ "do": "draw", "amount": 1 }""")));
        int reader = game.PutOnTable(0, "reader");
        game.PutShards(0, "hound", 2);
        double above = price.Contains("exhausts", StringComparison.Ordinal) ? 3 - lessAbove : 2.5;
        MatchChoice choice = OpponentTest.AskAfterShard(game, new CardOpponentFile { Plays = new PlayNumbers { Above = above } });

        Assert.Equal(expected, choice == MatchChoice.UseAbility(reader, 0));
    }

    /// <summary>For an opponent that saves nothing, an ability that pays for itself is always worth it.</summary>
    [Fact]
    public void ItEndsATurnAlsoWithAnAbilityThatPaysForItself()
    {
        TestMatch game = new(CreatePaidByItself());
        _ = game.PutOnTable(0, "cycler");
        game.PutShards(0, "wolf", 1);
        MatchView view = game.Match.CreateView(0);
        CardOpponent opponent = new(view.Catalog, new CardOpponentFile { Plays = new PlayNumbers { Above = -100 } });

        for (int choice = 0; choice < 200 && view.IsChoosing && view.Turn == 1; choice++)
        {
            game.Do(opponent.Choose(view));
        }

        Assert.NotEqual((1, true), (view.Turn, view.IsChoosing));
    }

    [Fact]
    public void ItAttacksAfterItsPlaysAndThenLooksAtItsCardsOnceMore()
    {
        TestMatch game = new(Creature("small"));
        int bear = game.PutOnTable(0, "bear");
        int small = game.PutInHand(0, "small");
        CardOpponent opponent = new(game.Match.Catalog);
        List<MatchChoice> choices = [];
        game.State.Sides[0].ShardsPut = 1;

        while (game.Match.Turn == 1)
        {
            choices.Add(opponent.Choose(game.Match.CreateView(0)));
            game.Do(choices[^1]);
        }

        Assert.Equal([MatchChoice.Play(small), MatchChoice.Attack(bear), MatchChoice.EndTurn()], choices);
    }
}
