// 270101_code
// 270101_documentation
using static Shvlchck.CardMatches.Tests.TestCards;

namespace Shvlchck.CardMatches.Tests;

/// <summary>What a match tells a computer player about cards, targets and the room on the table.</summary>
public sealed class MatchJudgeTests
{
    /// <summary>An attack counts 1.5 and health 1. The king is a captain, which adds 4, and the hawk flies, which adds 2. Another card has 3 and its cost.</summary>
    [Theory]
    [InlineData("wolf", 5)]
    [InlineData("hawk", 7)]
    [InlineData("king", 13)]
    [InlineData("lantern", 4)]
    public void TheWorthOfACardComesFromTheRules(string name, double expected)
    {
        TestMatch game = new();
        int card = game.PutOnTable(1, name);

        Assert.Equal(expected, Judge(game).GetWorth(card), 6);
    }

    [Fact]
    public void OnlyACardOnTheTableHasAWorth()
    {
        TestMatch game = new();
        int card = game.PutInHand(0, "wolf");

        Assert.Contains($"No card with the number {card} is on the table", Assert.Throws<ArgumentException>(() => Judge(game).GetWorth(card)).Message);
        _ = Assert.Throws<ArgumentException>(() => Judge(game).GetWorth(-1));
        _ = Assert.Throws<ArgumentException>(() => Judge(game).GetWorth(100_000));
    }

    [Fact]
    public void ATargetIsGoodForOneSideAndBadForTheOther()
    {
        TestMatch game = new(Trick("bolt", Damage(2, "chosenAnybody")));
        int bolt = game.PutInHand(0, "bolt");
        int own = game.PutOnTable(0, "wolf");
        int other = game.PutOnTable(1, "wolf");
        MatchJudge judge = Judge(game);

        Assert.True(judge.GetPoints(bolt, 0, 0, MatchTarget.OfCard(other)) > 0);
        Assert.True(judge.GetPoints(bolt, 0, 0, MatchTarget.OfCard(own)) < 0);
        Assert.True(judge.GetPoints(bolt, 0, 0, MatchTarget.OfPlayer(1)) > judge.GetPoints(bolt, 0, 0, MatchTarget.OfPlayer(0)));
    }

    [Fact]
    public void AHiddenCardSaysNothing()
    {
        TestMatch game = new(Trick("bolt", Damage(2, "chosenAnybody")));
        int hidden = game.PutInHand(1, "bolt");
        int own = game.PutInHand(0, "bolt");
        int inHand = game.PutInHand(1, "wolf");
        MatchTarget player = MatchTarget.OfPlayer(1);

        Assert.Contains("Side 0 cannot see a card", Assert.Throws<ArgumentException>(() => Judge(game).GetPoints(hidden, 0, 0, player)).Message);
        _ = Assert.Throws<ArgumentException>(() => Judge(game).GetPoints(own, 0, 0, MatchTarget.OfCard(inHand)));
        _ = Assert.Throws<InvalidOperationException>(() => game.Match.CreateView(side: null).Judge.GetPoints(own, 0, 0, player));
    }

    [Fact]
    public void ItCountsLikeTheAbilities()
    {
        TestMatch game = new(Other("call", "trick", When("played", """{ "do": "draw", "amount": 1 }""", "\"count\": \"allies\", \"atLeast\": 2")));
        AbilityCondition? condition = ((MomentAbility)game.Look(game.PutInHand(0, "call")).Printed.Abilities[0]).If;
        _ = game.PutOnTable(0, "wolf");
        _ = game.PutOnTable(1, "wolf");
        _ = game.PutOnTable(1, "bear");

        Assert.NotNull(condition);
        Assert.False(Judge(game).IsTrue(condition, ofSide: 0));
        Assert.True(Judge(game).IsTrue(condition, ofSide: 1));
        Assert.True(Judge(game).IsTrue(condition: null, ofSide: 0));
        Assert.Equal(2, Judge(game).Count(AbilityCount.Allies, ofSide: 1));
        Assert.Equal(1, Judge(game).Count(what: null, ofSide: 1));
    }

    [Theory]
    [InlineData("wolf", "", 7, null)]
    [InlineData("wolf", "mouse bear", 5, null)]
    [InlineData("wolf", "mouse mouse mouse bear bear bear wolf", 0, null)]
    [InlineData("queen", "king", null, "king")]
    [InlineData("queen", "mouse bear", 5, null)]
    [InlineData("lantern", "lantern lantern lantern", null, null)]
    [InlineData("bridge", "bridge", null, "bridge")]
    public void TheRoomForACardDependsOnItsKind(string name, string onTable, int? room, string? leaving)
    {
        TestMatch game = new();

        foreach (string there in onTable.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            _ = game.PutOnTable(0, there);
        }

        PrintedCard printed = game.Match.Catalog.Find(name)!;
        int? found = Judge(game).FindLeaving(printed, ofSide: 0);

        Assert.Equal(room, Judge(game).CountRoom(printed, ofSide: 0));
        Assert.Equal(leaving, found is int card ? game.Look(card).Printed.Name : null);
        Assert.Null(Judge(game).FindLeaving(printed, ofSide: 1));
    }

    [Fact]
    public void NothingLeavesForACardThatIsUsedUp()
    {
        TestMatch game = new();
        Assert.Null(Judge(game).FindLeaving(game.Match.Catalog.Find("feast")!, ofSide: 0));
    }

    [Theory]
    [InlineData("wolf", "bear", true)]
    [InlineData("wolf", "hawk", false)]
    [InlineData("bat", "hawk", true)]
    [InlineData("hunter", "hawk", true)]
    [InlineData("giant", "shadow", false)]
    [InlineData("lantern", "bear", false)]
    public void ACardSaysWhomItCouldBlock(string blocker, string attacker, bool expected)
    {
        TestMatch game = new();
        int blocking = game.PutOnTable(1, blocker);
        MatchCard attacking = game.Look(game.PutOnTable(0, attacker));

        Assert.Equal(expected, game.Look(blocking).CanBlock(attacking));
        game.State.Cards[blocking].Set(CardMarks.IsExhausted, true);
        Assert.False(game.Look(blocking).CanBlock(attacking));
    }

    [Theory]
    [InlineData("mouse", 1)]
    [InlineData("bear", 2)]
    [InlineData("giant", 2)]
    [InlineData("wall", 0)]
    public void ACardSaysHowManyShardsOfItsGroupItNeeds(string name, int expected)
    {
        Assert.Equal(expected, TestGames.Forest.Find(name)!.NeededShardsOfGroup);
        Assert.Equal(0, TestGames.Change(rules => rules with { Shards = new ShardRules { InEachTurn = 1, Most = 10 } }).Find(name)!.NeededShardsOfGroup);
    }

    [Fact]
    public void ALaterTokenHasAnotherSerialNumber()
    {
        TestMatch game = new(TestGames.Add(
            Trick("plant", """{ "do": "makeTokens", "token": "sprout", "amount": 1 }"""), rules => rules with { MostTokens = 1 }));
        _ = game.Play(0, "plant");
        MatchCard first = FindToken(game);
        game.Match.Table.Destroy(first.Number, isSacrifice: true);
        _ = game.Play(0, "plant");
        MatchCard second = FindToken(game);

        Assert.Equal(first.Number, second.Number);
        Assert.Equal(first.Serial + 1, second.Serial);
        int inDeck = game.PutInHand(0, "wolf");
        Assert.True(game.Look(inDeck).Serial < first.Serial);
    }

    private static MatchCard FindToken(TestMatch game)
    {
        return game.Look(Assert.Single(game.State.Table.GetCards(game.Match.Places.GetRow(0, "creature")).ToArray()));
    }

    private static MatchJudge Judge(TestMatch game)
    {
        return game.Match.CreateView(side: 0).Judge;
    }
}
