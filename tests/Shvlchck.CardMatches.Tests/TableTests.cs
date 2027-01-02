// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches.Tests;

public sealed class TableTests
{
    private static readonly PrintedCard Sprout = TestGames.Forest.Find("sprout")!;

    [Fact]
    public void ARowHasALimit()
    {
        TestMatch game = new();
        PutManyOnTable(game, 7);
        game.PutShards(0, "mouse", 1);

        Assert.Equal(MatchRefusal.NoRoomOnTable, game.Match.Check(MatchChoice.Play(game.PutInHand(0, "mouse"))));
        Assert.Null(game.Match.Table.MakeToken(game.Match.Catalog.Find("sprout")!, 0));
    }

    [Fact]
    public void ANewCaptainTakesThePlaceOfTheOldOne()
    {
        TestMatch game = new();
        int queen = game.PutOnTable(0, "queen");
        game.PutShards(0, "giant", 3);
        int king = game.PutInHand(0, "king");
        game.Do(MatchChoice.Play(king));

        Assert.True(game.IsInGraveyard(queen, side: 0));
        Assert.Equal(game.Match.Places.GetRow(0, "creature"), game.Look(king).Place);
        Assert.Equal(game.Match.Places.GetRow(0, "creature"), game.Match.Places.GetRow(0, "captain"));
    }

    [Fact]
    public void TheOldCaptainMakesRoomInAFullRow()
    {
        TestMatch game = new();
        int queen = game.PutOnTable(0, "queen");
        PutManyOnTable(game, 6);
        game.PutShards(0, "giant", 3);
        int king = game.PutInHand(0, "king");
        game.Do(MatchChoice.Play(king));

        Assert.True(game.IsInGraveyard(queen, side: 0));
        Assert.Equal(7, game.GetNames(0).Count);
        Assert.Equal("king", game.GetNames(0)[^1]);
    }

    [Fact]
    public void AFullRowRefusesTheFirstCaptain()
    {
        TestMatch game = new();
        PutManyOnTable(game, 7);
        game.PutShards(0, "giant", 3);

        Assert.Equal(MatchRefusal.NoRoomOnTable, game.Match.Check(MatchChoice.Play(game.PutInHand(0, "king"))));
    }

    [Fact]
    public void TheOldestToolLeavesForTheFifth()
    {
        TestMatch game = new(TestGames.Change(rules => rules with
        {
            Hand = new HandRules { AtStart = 0 },
            Kinds = rules.Kinds.ToDictionary(kind => kind.Key, kind => kind.Key == "tool" ? kind.Value with { Most = 2 } : kind.Value),
        }));
        int first = game.PutOnTable(0, "lantern");
        int second = game.PutOnTable(0, "lantern");
        game.PutShards(0, "mouse", 1);
        int third = game.PutInHand(0, "lantern");
        game.Do(MatchChoice.Play(third));

        Assert.True(game.IsInGraveyard(first, side: 0));
        Assert.True(game.IsOnTable(second) && game.IsOnTable(third));
        Assert.Contains(game.GetEvents(), happened => happened.Kind == MatchEventKind.Sacrificed && happened.Card == first);
    }

    [Fact]
    public void ATokenLeavesTheMatchWithTheTable()
    {
        TestMatch game = new();
        PrintedCard sprout = game.Match.Catalog.Find("sprout")!;
        int first = game.Match.Table.MakeToken(sprout, 0)!.Value;
        Assert.Equal(("sprout", 0, true, true), (game.Look(first).Printed.Name, game.Look(first).Side, game.Look(first).IsToken, game.Look(first).CameThisTurn));
        game.Match.Table.Destroy(first);

        Assert.Equal(game.Match.Places.Outside, game.State.Table.FindPlace(first));
        Assert.Null(game.Match.CreateView(0).GetCard(first));
        int bounced = game.Match.Table.MakeToken(sprout, 1)!.Value;
        game.Match.Table.ReturnToHand(bounced);
        Assert.Equal(game.Match.Places.Outside, game.State.Table.FindPlace(bounced));
        Assert.Equal(2, game.GetEvents().Count(happened => happened.Kind == MatchEventKind.TokenLeft && happened.Printed == sprout));
    }

    /// <summary>A picture needs time to show how a token leaves, so its number does not come back at once.</summary>
    [Fact]
    public void TheNumberOfATokenComesBackLateAndAsAnotherCard()
    {
        TestMatch game = new();
        PrintedCard sprout = game.Match.Catalog.Find("sprout")!;
        List<(int Card, int Serial)> tokens = [];

        for (int count = 0; count < 24; count++)
        {
            int token = game.Match.Table.MakeToken(sprout, 0)!.Value;
            tokens.Add((token, game.State.Cards[token].Serial));
            game.Match.Table.Destroy(token);
        }

        Assert.Equal(12, tokens.Take(12).Select(token => token.Card).Distinct().Count());
        Assert.Equal(tokens.Take(12).Select(token => token.Card), tokens.Skip(12).Select(token => token.Card));
        Assert.Equal(24, tokens.Select(token => token.Serial).Distinct().Count());
    }

    [Fact]
    public void ThereAreOnlyAsManyTokensAsTheRulesSay()
    {
        TestMatch game = new(TestGames.Change(rules => rules with { Hand = new HandRules { AtStart = 0 }, MostTokens = 1 }));
        PrintedCard sprout = game.Match.Catalog.Find("sprout")!;

        Assert.NotNull(game.Match.Table.MakeToken(sprout, 0));
        Assert.Null(game.Match.Table.MakeToken(sprout, 1));
    }

    [Fact]
    public void ACopyHasOnlyWhatIsPrinted()
    {
        TestMatch game = new();
        int bear = game.PutOnTable(1, "bear", CardKeyword.Flies);
        game.State.Cards[bear].Damage = 2;
        game.State.Cards[bear].AddedAttack = 3;
        int copy = game.Match.Table.MakeCopy(bear, 0)!.Value;
        MatchCard seen = game.Look(copy);

        Assert.Equal(("bear", 0, 4, 4, 0, true), (seen.Printed.Name, seen.Side, seen.Attack, seen.HealthLeft, seen.Keywords.Count, seen.IsToken));
        game.Match.Table.Destroy(copy);
        Assert.Equal(game.Match.Places.Outside, game.State.Table.FindPlace(copy));
    }

    [Fact]
    public void ACardThatWasTakenGoesBackToItsOwner()
    {
        TestMatch game = new();
        int bear = game.PutOnTable(1, "bear");
        game.State.Cards[bear].AddedAttack = 3;
        Assert.True(game.Match.Table.TakeOver(bear, 0));
        Assert.False(game.Match.Table.TakeOver(bear, 0));

        Assert.Equal((0, 1, 7, true), (game.Look(bear).Side, game.Look(bear).Home, game.Look(bear).Attack, game.Look(bear).CameThisTurn));
        game.Match.Table.Destroy(bear);
        Assert.True(game.IsInGraveyard(bear, side: 1));
        Assert.Equal(4, game.Look(bear).Attack);
    }

    [Fact]
    public void ACaptainThatIsTakenReplacesTheOwnOne()
    {
        TestMatch game = new();
        int queen = game.PutOnTable(0, "queen");
        PutManyOnTable(game, 6);
        int king = game.PutOnTable(1, "king");
        game.State.Cards[king].AddedAttack = 2;
        Assert.True(game.Match.Table.TakeOver(king, 0));

        Assert.True(game.IsInGraveyard(queen, side: 0));
        Assert.Equal((0, 6), (game.Look(king).Side, game.Look(king).Attack));
        Assert.Equal(7, game.GetNames(0).Count);
        Assert.Equal(
            [MatchEventKind.Sacrificed, MatchEventKind.SideChanged],
            game.GetEvents().Select(happened => happened.Kind).Where(kind => kind is MatchEventKind.Sacrificed or MatchEventKind.SideChanged));
    }

    [Fact]
    public void AFullRowKeepsNobodyWhoIsTaken()
    {
        TestMatch game = new();
        PutManyOnTable(game, 7);

        Assert.False(game.Match.Table.TakeOver(game.PutOnTable(1, "wolf"), 0));
        Assert.False(game.Match.Table.TakeOver(game.PutOnTable(1, "king"), 0));
    }

    [Fact]
    public void ACardForAFullHandIsPutAway()
    {
        TestMatch game = new();
        int wolf = game.PutOnTable(1, "wolf");
        int bear = game.PutOnTable(1, "bear");
        game.Match.Table.Draw(1, 9);
        game.Match.Table.ReturnToHand(wolf);
        game.Match.Table.ReturnToHand(bear);

        Assert.Equal(game.Match.Places.GetHand(1), game.State.Table.FindPlace(wolf));
        Assert.True(game.IsInGraveyard(bear, side: 1));
    }

    [Fact]
    public void ATokenHasAPlaceInTheCatalogLikeEveryCard()
    {
        Assert.True(Sprout.IsToken);
        Assert.Contains(Sprout, TestGames.Forest.Cards);
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => new CardMatch(TestGames.Forest, new MatchStart { Deck = ["sprout"], OtherDeck = [], Seed = 1 }));
        Assert.Contains("is a token", exception.Message, StringComparison.Ordinal);
    }

    private static void PutManyOnTable(TestMatch game, int count)
    {
        foreach (string name in new[] { "mouse", "wolf", "bear", "hawk", "hound", "bat", "boar" }.Take(count))
        {
            _ = game.PutOnTable(0, name);
        }
    }
}
