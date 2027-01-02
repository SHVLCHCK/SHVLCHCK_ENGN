// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;
using Shvlchck.CardMatches.Tests;
using static Shvlchck.CardMatches.Tests.TestCards;

namespace Shvlchck.CardOpponents.Tests;

/// <summary>When the opponent attacks, whom it blocks, and when it reacts.</summary>
public sealed class FightTests
{
    /// <summary>Each case has one own card that could attack, and one of the other side that could block.</summary>
    [Theory]
    [InlineData("bear", "", true)]
    [InlineData("bear", "wolf", true)]
    [InlineData("wolf", "bear", false)]
    [InlineData("wolf", "wolf", true)]
    [InlineData("boar", "wolf", false)]
    [InlineData("boar", "bear", true)]
    [InlineData("hawk", "giant", true)]
    [InlineData("shadow", "giant", true)]
    [InlineData("bear", "snake", false)]
    [InlineData("fencer", "boar", true)]
    [InlineData("wolf", "fencer", false)]
    public void ItAttacksWhenABlockWouldNotHurtTooMuch(string attacker, string blocker, bool expected)
    {
        TestMatch game = new();
        int card = game.PutOnTable(0, attacker);

        if (blocker.Length > 0)
        {
            _ = game.PutOnTable(1, blocker);
        }

        Assert.Equal(expected ? MatchChoice.Attack(card) : MatchChoice.Attack(), OpponentTest.AskAfterShard(game));
    }

    [Fact]
    public void AnExhaustedCardBlocksNobody()
    {
        TestMatch game = new();
        int wolf = game.PutOnTable(0, "wolf");
        int bear = game.PutOnTable(1, "bear");
        game.State.Cards[bear].Set(CardMarks.IsExhausted, true);

        Assert.Equal(MatchChoice.Attack(wolf), OpponentTest.AskAfterShard(game));
    }

    [Fact]
    public void EverybodyAttacksWhenItIsSurelyEnoughToWin()
    {
        TestMatch game = new();
        int[] attackers = [game.PutOnTable(0, "wolf"), game.PutOnTable(0, "mouse"), game.PutOnTable(0, "bear")];
        _ = game.PutOnTable(1, "giant");
        game.State.Sides[1].Life = 4;
        Assert.Equal(MatchChoice.Attack(), OpponentTest.AskAfterShard(game));

        // The giant stops the bear, and the other two deal 3.
        game.State.Sides[1].Life = 3;
        Assert.Equal(MatchChoice.Attack(attackers), OpponentTest.AskAfterShard(game));
    }

    [Theory]
    [InlineData(20, 20, false)]
    [InlineData(20, 10, true)]
    [InlineData(3, 10, false)]
    public void ItRisksMoreWhenTheOtherPlayerHasLittleLife(int life, int otherLife, bool expected)
    {
        TestMatch game = new();
        int boar = game.PutOnTable(0, "boar");
        _ = game.PutOnTable(1, "wolf");
        game.State.Sides[0].Life = life;
        game.State.Sides[1].Life = otherLife;

        Assert.Equal(expected ? MatchChoice.Attack(boar) : MatchChoice.Attack(), OpponentTest.AskAfterShard(game));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(0.8, false)]
    public void CautionKeepsCardsBackForBlocking(double caution, bool expected)
    {
        TestMatch game = new();
        int wolf = game.PutOnTable(0, "wolf");
        _ = game.PutOnTable(1, "wolf");
        game.State.Sides[0].Life = 3;
        CardOpponentFile numbers = new() { Fights = new FightNumbers { Caution = caution } };

        Assert.Equal(expected ? MatchChoice.Attack(wolf) : MatchChoice.Attack(), OpponentTest.AskAfterShard(game, numbers));
    }

    [Theory]
    [InlineData("wolf", "bear", true)]
    [InlineData("bear", "wolf", false)]
    [InlineData("wolf", "wolf", true)]
    [InlineData("wolf", "wall", true)]
    [InlineData("mouse", "queen", true)]
    [InlineData("wolf", "boar", false)]
    public void ItBlocksWhenItWinsSomethingByThat(string attacker, string blocker, bool expected)
    {
        TestMatch game = new();
        int attacking = game.PutOnTable(0, attacker);
        int blocking = game.PutOnTable(1, blocker);
        game.Do(MatchChoice.Attack(attacking));

        Assert.Equal(expected ? MatchChoice.Block(new MatchBlock(blocking, attacking)) : MatchChoice.Block(), OpponentTest.Ask(game));
    }

    [Fact]
    public void EachBlockerIsUsedOnceAndForTheStrongestFirst()
    {
        TestMatch game = new();
        int mouse = game.PutOnTable(0, "mouse");
        int bear = game.PutOnTable(0, "bear");
        int giant = game.PutOnTable(1, "giant");
        int wall = game.PutOnTable(1, "wall");
        game.Do(MatchChoice.Attack(mouse, bear));

        Assert.Equal(MatchChoice.Block(new MatchBlock(giant, bear), new MatchBlock(wall, mouse)), OpponentTest.Ask(game));
    }

    [Theory]
    [InlineData(9, false)]
    [InlineData(8, true)]
    public void WithLittleLifeLeftItGivesACardUp(int life, bool expected)
    {
        TestMatch game = new();
        int bear = game.PutOnTable(0, "bear");
        _ = game.PutOnTable(1, "wolf");
        int mouse = game.PutOnTable(1, "mouse");
        game.State.Sides[1].Life = life;
        game.Do(MatchChoice.Attack(bear));

        Assert.Equal(expected ? MatchChoice.Block(new MatchBlock(mouse, bear)) : MatchChoice.Block(), OpponentTest.Ask(game));
    }

    /// <summary>A card that strikes twice would deal 4 to the player. When it is blocked, all of this is stopped.</summary>
    [Fact]
    public void BlockingACardThatStrikesTwiceStopsBothStrikes()
    {
        TestMatch game = new();
        int juggler = game.PutOnTable(0, "juggler");
        int wolf = game.PutOnTable(0, "wolf");
        int wall = game.PutOnTable(1, "wall");
        _ = game.PutOnTable(1, "mouse");
        game.State.Sides[1].Life = 7;
        game.Do(MatchChoice.Attack(juggler, wolf));

        Assert.Equal(MatchChoice.Block(new MatchBlock(wall, juggler)), OpponentTest.Ask(game));
    }

    [Theory]
    [InlineData("""{ "do": "destroy", "target": "chosenAttacker" }""", 20, true)]
    [InlineData("""{ "do": "leaveFight", "target": "chosenAttacker" }""", 20, true)]
    [InlineData("""{ "do": "heal", "amount": 3, "target": "you" }""", 20, false)]
    [InlineData("""{ "do": "heal", "amount": 3, "target": "you" }""", 4, true)]
    [InlineData("""{ "do": "makeTokens", "token": "sprout", "amount": 2 }""", 20, false)]
    public void ItReactsWhenItIsWorthTheCard(string effect, int life, bool expected)
    {
        TestMatch game = new(Other("reply", "answer", When("played", effect)));
        int bear = game.PutOnTable(0, "bear");
        int reply = game.PutInHand(1, "reply");
        game.State.Sides[1].Life = life;
        game.Do(MatchChoice.Attack(bear));
        MatchTarget? target = effect.Contains("chosenAttacker", StringComparison.Ordinal) ? MatchTarget.OfCard(bear) : null;

        Assert.Equal(expected ? MatchChoice.Play(reply, target) : MatchChoice.StopReacting(), OpponentTest.Ask(game));
    }

    [Theory]
    [InlineData("bear", true, true)]
    [InlineData("bear", false, false)]
    [InlineData("mouse", true, false)]
    public void HelpForTheFightNeedsSomebodyWhoCanBlock(string attacker, bool hasBlocker, bool expected)
    {
        TestMatch game = new(Other("reply", "answer", When("played", """{ "do": "makeTokens", "token": "sprout", "amount": 1 }""")));
        int attacking = game.PutOnTable(0, attacker);
        int reply = game.PutInHand(1, "reply");

        if (hasBlocker)
        {
            _ = game.PutOnTable(1, "wall");
        }

        game.Do(MatchChoice.Attack(attacking));
        Assert.Equal(expected ? MatchChoice.Play(reply) : MatchChoice.StopReacting(), OpponentTest.Ask(game));
    }
}
