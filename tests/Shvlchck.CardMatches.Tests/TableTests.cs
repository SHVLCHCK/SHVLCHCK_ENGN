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

    /// <summary>The old captain would make room, but the row is full before it goes.</summary>
    [Fact]
    public void AFullRowRefusesANewCaptain()
    {
        Assert.True(KeptMistakes.FullRowRefusesReplacement);
        TestMatch game = new();
        _ = game.PutOnTable(0, "queen");
        PutManyOnTable(game, 6);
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
    public void TakingLooksOnlyAtTheRoomInTheRow()
    {
        Assert.True(KeptMistakes.TakenCardsIgnoreTheirOwnLimit);
        TestMatch game = new();
        _ = game.PutOnTable(0, "queen");
        Assert.True(game.Match.Table.TakeOver(game.PutOnTable(1, "king"), 0));
        PutManyOnTable(game, 5);
        Assert.False(game.Match.Table.TakeOver(game.PutOnTable(1, "wolf"), 0));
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
    public void WaitingPowersComeInTheirOrderAndTheDeadGoBeforeEachOne()
    {
        ScriptedPowers powers = new();
        TestMatch game = new(powers: powers);
        int wolf = game.PutOnTable(1, "wolf");
        powers.WhenNoticed = (table, moment, card, side) =>
        {
            if (moment == MatchMoment.Used)
            {
                table.Enqueue(new WaitingPower(1, card, 0, side, wolf, 0));
                table.Enqueue(new WaitingPower(2, card, 0, side, wolf, 0));
            }

            if (moment == MatchMoment.Leaves)
            {
                table.Enqueue(new WaitingPower(3, card, 0, side, card, 0));
            }
        };
        List<string> done = [];
        powers.WhenResolved = (table, power) =>
        {
            done.Add($"{power.Power} {(table.State.IsOnTable(wolf) ? "before" : "after")}");

            if (power.Power == 1)
            {
                _ = table.DealDamage(power.Card, wolf, 2);
            }
        };
        game.Do(MatchChoice.Play(game.PutInHand(0, "feast")));

        Assert.Equal(["1 before", "2 after", "3 after"], done);
    }

    [Fact]
    public void PowersThatNeverEndAreStopped()
    {
        ScriptedPowers powers = new();
        int count = 0;
        powers.WhenNoticed = (table, moment, card, side) => table.Enqueue(new WaitingPower(1, card, 0, side, card, 0));
        powers.WhenResolved = (table, power) =>
        {
            count++;
            table.Enqueue(power);
        };
        TestMatch game = new(powers: powers);

        Assert.InRange(count, 1000, 10000);
        Assert.Equal(MatchPhase.Turn, game.Match.Phase);
    }

    [Fact]
    public void AReactionCanTakeTheAttackerOutOfTheFight()
    {
        ScriptedPowers powers = new();
        TestMatch game = new(powers: powers);
        powers.WhenNoticed = (table, moment, card, side) =>
        {
            if (moment == MatchMoment.Used)
            {
                table.LeaveFight(table.State.Attackers[0]);
            }
        };
        int wolf = game.PutOnTable(0, "wolf");
        game.PutShards(1, "mouse", 1);
        int fog = game.PutInHand(1, "fog");
        game.Do(MatchChoice.Attack(wolf));
        game.Do(MatchChoice.Play(fog));

        Assert.Equal((MatchPhase.Turn, 0, 20), (game.Match.Phase, game.Match.Chooser, game.LifeOfDefender));
        Assert.Equal((true, false), (game.Look(wolf).IsExhausted, game.Look(wolf).IsAttacking));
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

    private sealed class ScriptedPowers : IMatchPowers
    {
        public Action<MatchTable, MatchMoment, int, int>? WhenNoticed { get; set; }

        public Action<MatchTable, WaitingPower>? WhenResolved { get; set; }

        public void Notice(MatchTable table, MatchMoment moment, int card, int side)
        {
            WhenNoticed?.Invoke(table, moment, card, side);
        }

        public void Resolve(MatchTable table, in WaitingPower power)
        {
            WhenResolved?.Invoke(table, power);
        }
    }
}
