// 270102_code
// 270102_documentation
using static Shvlchck.CardMatches.Tests.TestCards;

namespace Shvlchck.CardMatches.Tests;

public sealed class TurnTests
{
    private static readonly IReadOnlyList<string> Deck = [.. TestGames.AllCards.Concat(TestGames.AllCards).Take(40)];

    [Fact]
    public void BothSidesDrawAndPutTheirHandBackOnce()
    {
        CardMatch match = new(TestGames.Forest, new MatchStart { Deck = Deck, OtherDeck = Deck, Seed = 3, FirstSide = 1 });
        MatchView view = match.CreateView(1);

        Assert.Equal((MatchPhase.FirstHand, 1, 0), (match.Phase, match.Chooser, match.Turn));
        Assert.Equal((5, 5), (CountHand(view, 0), CountHand(view, 1)));
        match.Do(MatchChoice.PutHandBack());
        Assert.Equal((0, 4, 36), (match.Chooser, CountHand(view, 1), view.Cards.Count(match.Places.GetDeck(1))));
        match.Do(MatchChoice.KeepHand());
        Assert.Equal((MatchPhase.Turn, 1, 1), (match.Phase, match.Chooser, match.Turn));
        Assert.Equal((5, 4), (CountHand(view, 0), CountHand(view, 1)));
    }

    [Fact]
    public void AHandGoesBackAsOftenAsTheRulesSay()
    {
        CardCatalog twice = TestGames.Change(rules => rules with { Hand = rules.Hand with { TimesPutBack = 2 } });
        CardMatch match = new(twice, new MatchStart { Deck = Deck, OtherDeck = Deck, Seed = 3, FirstSide = 0 });
        match.Do(MatchChoice.PutHandBack());
        Assert.Equal(0, match.Chooser);
        Assert.Equal([MatchChoice.KeepHand(), MatchChoice.PutHandBack()], match.ListChoices());
        match.Do(MatchChoice.PutHandBack());
        Assert.Equal(1, match.Chooser);
    }

    [Fact]
    public void TheFirstPlayerDrawsNothingInTheFirstTurn()
    {
        CardMatch match = BeginPlaying();
        Assert.Equal(5, CountHand(match.CreateView(0), 0));
        match.Do(MatchChoice.EndTurn());
        Assert.Equal((2, 1), (match.Turn, match.Chooser));
        Assert.Equal(6, CountHand(match.CreateView(1), 1));
    }

    [Fact]
    public void AMatchCanBeginWithDecksInOrder()
    {
        CardMatch match = new(TestGames.Forest, new MatchStart { Deck = Deck, OtherDeck = Deck, Seed = 3, FirstSide = 0, AreDecksInOrder = true });
        MatchView view = match.CreateView(0);

        Assert.Equal(
            Deck.Reverse().Take(5), view.Cards.GetCards(match.Places.GetHand(0)).ToArray().Select(card => view.GetCard(card!.Value)!.Value.Printed.Name));
    }

    [Fact]
    public void AllChanceGoesThroughOnePlace()
    {
        CountingChance chance = new();
        CardMatch match = new(TestGames.Forest, new MatchStart { Deck = Deck, OtherDeck = Deck, Seed = 3 }, chance);

        // First both decks from the top down, and then who begins.
        Assert.Equal([.. Enumerable.Range(2, 39).Reverse(), .. Enumerable.Range(2, 39).Reverse(), 2], chance.Asked);
        Assert.Equal(1, match.Chooser);
        _ = Assert.Throws<InvalidOperationException>(() => new CardMatch(
            TestGames.Forest, new MatchStart { Deck = Deck, OtherDeck = Deck, Seed = 3 }, new CountingChance { Extra = 1 }));
    }

    [Fact]
    public void OneShardInEachTurnPaysForCards()
    {
        TestMatch game = new();
        int mouse = game.PutInHand(0, "mouse");
        int shard = game.PutInHand(0, "wolf");
        int another = game.PutInHand(0, "wolf");
        Assert.Equal(MatchRefusal.TooFewShardsOfGroup, game.Match.Check(MatchChoice.Play(mouse)));
        game.Do(MatchChoice.PutShard(shard));
        Assert.Equal(MatchRefusal.ShardPutAlready, game.Match.Check(MatchChoice.PutShard(another)));
        game.Do(MatchChoice.Play(mouse));

        Assert.Equal(0, game.State.CountReadyShards(0));
        Assert.True(game.IsOnTable(mouse));
        Assert.Equal(MatchRefusal.CameThisTurn, game.Match.Check(MatchChoice.Attack(mouse)));
        game.Do(MatchChoice.EndTurn());
        game.Do(MatchChoice.EndTurn());
        Assert.Equal(1, game.State.CountReadyShards(0));
        Assert.Equal(MatchRefusal.None, game.Match.Check(MatchChoice.PutShard(another)));
        Assert.Equal(MatchRefusal.None, game.Match.Check(MatchChoice.Attack(mouse)));
    }

    [Fact]
    public void ACardNeedsShardsOfItsGroupAlsoSpentOnes()
    {
        TestMatch game = new();
        int bear = game.PutInHand(0, "bear");
        int mouse = game.PutInHand(0, "mouse");
        int wall = game.PutInHand(0, "wall");
        game.PutShards(0, "mouse", 1);
        game.PutShards(0, "giant", 3);
        Assert.Equal(MatchRefusal.TooFewShardsOfGroup, game.Match.Check(MatchChoice.Play(bear)));
        game.Do(MatchChoice.Play(wall));
        Assert.Equal(2, game.State.CountReadyShards(0));
        game.Do(MatchChoice.Play(mouse));
        game.PutShards(0, "wolf", 1);
        Assert.Equal(MatchRefusal.TooFewShards, game.Match.Check(MatchChoice.Play(bear)));
    }

    [Fact]
    public void ShardsOfThisTurnAreSpentFirst()
    {
        TestMatch game = new();
        game.PutShards(0, "mouse", 2);
        game.State.Sides[0].ExtraShards = 1;
        game.Do(MatchChoice.Play(game.PutInHand(0, "wall")));

        Assert.Equal((0, 1), (game.State.Sides[0].ExtraShards, game.State.CountReadyShards(0)));
    }

    [Fact]
    public void ThereIsALimitForShards()
    {
        TestMatch game = new();
        int card = game.PutInHand(0, "giant");

        foreach (string name in new[] { "mouse", "wolf", "bear", "hawk", "hound" })
        {
            game.PutShards(0, name, 2);
        }

        Assert.Equal(MatchRefusal.ShardsAreFull, game.Match.Check(MatchChoice.PutShard(card)));
    }

    [Fact]
    public void ALoanKeepsShardsSpentInTheNextTurn()
    {
        TestMatch game = new();
        game.PutShards(0, "giant", 3);
        game.Do(MatchChoice.Play(game.PutInHand(0, "loan")));
        game.Do(MatchChoice.EndTurn());
        game.Do(MatchChoice.EndTurn());
        Assert.Equal(1, game.State.CountReadyShards(0));
        game.Do(MatchChoice.EndTurn());
        game.Do(MatchChoice.EndTurn());
        Assert.Equal(3, game.State.CountReadyShards(0));
    }

    [Fact]
    public void WhatIsFrozenRestsForOneMoreTurn()
    {
        TestMatch game = new();
        int wolf = game.PutOnTable(1, "wolf");
        game.Match.Table.Freeze(wolf);
        game.Do(MatchChoice.EndTurn());
        Assert.Equal((true, false), (game.Look(wolf).IsExhausted, game.Look(wolf).IsFrozen));
        Assert.Equal(MatchRefusal.IsExhausted, game.Match.Check(MatchChoice.Attack(wolf)));
        game.Do(MatchChoice.EndTurn());
        game.Do(MatchChoice.EndTurn());
        Assert.False(game.Look(wolf).IsExhausted);
    }

    [Fact]
    public void ACardTooManyForTheHandGoesAwayAndEverybodySeesIt()
    {
        TestMatch game = new();

        for (int card = 0; card < 10; card++)
        {
            game.Match.Table.Draw(1, 1);
        }

        int next = game.State.Table.GetTop(game.Match.Places.GetDeck(1))!.Value;
        game.Do(MatchChoice.EndTurn());
        Assert.True(game.IsInGraveyard(next, side: 1));
        Assert.Contains(AllEvents(game.Match.CreateView(0)), happened => happened.Kind == MatchEventKind.CardDrawnTooMany && happened.Card == next);
    }

    [Fact]
    public void ALimitOfCardsInATurnHolds()
    {
        CardMatch match = new(TestGames.Crowns, new MatchStart { Deck = CrownDeck(), OtherDeck = CrownDeck(), Seed = 1 });
        match.Do(match.ListChoices()[0]);

        Assert.Equal([MatchChoice.EndTurn()], match.ListChoices());
        Assert.Contains(MatchRefusal.PlayedEnoughCards, CheckHand(match));
    }

    /// <summary>The shard comes back from another ability of the card, so the price stops nobody.</summary>
    [Fact]
    public void AnAbilityThatPaysForItselfEndsSomeTime()
    {
        TestMatch game = new(CreatePaidByItself());
        int cycler = game.PutOnTable(0, "cycler");
        game.PutShards(0, "wolf", 1);
        MatchChoice use = MatchChoice.UseAbility(cycler, 0);
        int count = 0;

        while (game.Match.Check(use) == MatchRefusal.None)
        {
            game.Do(use);
            count++;
        }

        Assert.Equal((MatchPermissions.MostThingsDone, MatchRefusal.DidEnoughThisTurn), (count, game.Match.Check(use)));
        Assert.Equal(MatchRefusal.DidEnoughThisTurn, game.Match.Check(MatchChoice.Play(game.PutInHand(0, "wolf"))));
        game.PassARound();
        Assert.Equal(MatchRefusal.None, game.Match.Check(use));
    }

    [Fact]
    public void AWholeMatchIsWonByLife()
    {
        IReadOnlyList<string> deck = [.. TestGames.Repeat("hound", 20), .. TestGames.Repeat("hawk", 20)];
        CardMatch match = new(TestGames.Forest, new MatchStart { Deck = deck, OtherDeck = deck, Seed = 5 });

        while (!match.IsOver)
        {
            match.Do(ChooseBoldly(match));
        }

        Assert.Equal(MatchEnd.NoLife, match.End);
        MatchView view = match.CreateView(side: null);
        Assert.True(view.GetLife(1 - match.Winner!.Value) <= 0);
        Assert.True(view.GetLife(match.Winner!.Value) > 0);
        Assert.Equal(match.Winner, view.GetEvent(view.EventCount - 1).Side);
        Assert.InRange(match.Turn, 5, 60);
    }

    [Fact]
    public void AWholeMatchIsLostWithAnEmptyDeck()
    {
        CardMatch match = BeginPlaying();

        while (!match.IsOver)
        {
            match.Do(MatchChoice.EndTurn());
        }

        // Side 1 draws from its second turn of the match on, so its 35 cards are gone first.
        Assert.Equal((MatchEnd.EmptyDeck, 0, 72), (match.End, match.Winner, match.Turn));
    }

    [Theory]
    [InlineData(0, 0, null)]
    [InlineData(3, 0, 1)]
    [InlineData(0, 1, 0)]
    public void AfterTheLastTurnTheHigherLifeWins(int lostByFirst, int lostBySecond, int? winner)
    {
        CardCatalog shorter = TestGames.Change(rules => rules with { Turns = rules.Turns with { LastTurn = 6 } });
        CardMatch match = new(shorter, new MatchStart { Deck = Deck, OtherDeck = Deck, Seed = 5 });
        match.State.Sides[0].Life -= lostByFirst;
        match.State.Sides[1].Life -= lostBySecond;
        match.Do(MatchChoice.KeepHand());
        match.Do(MatchChoice.KeepHand());

        for (int turn = 1; turn <= 6; turn++)
        {
            Assert.Equal(turn, match.Turn);
            match.Do(MatchChoice.EndTurn());
        }

        Assert.Equal((MatchEnd.LastTurn, winner, 6), (match.End, match.Winner, match.Turn));
    }

    [Fact]
    public void BothWithoutLifeIsADraw()
    {
        TestMatch game = new();
        game.State.Sides[0].Life = 0;
        game.State.Sides[1].Life = 0;
        game.Match.Table.Settle();

        Assert.Equal((MatchEnd.NoLife, null), (game.Match.End, game.Match.Winner));
    }

    /// <summary>A game that is only data: no shards, no fights, one card in each turn, and an empty deck hurts nobody.</summary>
    [Fact]
    public void AVeryDifferentGameNeedsOnlyOtherData()
    {
        CardMatch match = new(TestGames.Crowns, new MatchStart { Deck = CrownDeck(), OtherDeck = CrownDeck(), Seed = 8 });
        MatchView view = match.CreateView(0);
        Assert.Equal((MatchPhase.Turn, 5), (match.Phase, CountHand(match.CreateView(match.Chooser), match.Chooser)));
        bool sawFullRow = false;

        while (!match.IsOver)
        {
            sawFullRow |= CheckHand(match).Contains(MatchRefusal.NoRoomOnTable);
            Assert.DoesNotContain(match.ListChoices(), choice => choice.Kind is MatchChoiceKind.PutShard or MatchChoiceKind.Attack);
            match.Do(match.ListChoices()[0]);
            Assert.InRange(view.Cards.Count(match.Places.GetRow(0, "crown")), 0, 2);
        }

        Assert.True(sawFullRow);
        Assert.Equal((MatchEnd.LastTurn, null, 10), (match.End, match.Winner, match.Turn));
        Assert.Equal(0, view.Cards.Count(match.Places.GetDeck(0)));
        _ = Assert.Throws<ArgumentException>(() => match.Places.GetRow(0, "secret"));
    }

    private static IReadOnlyList<string> CrownDeck()
    {
        return [.. TestGames.Repeat("gold-crown", 4), .. TestGames.Repeat("iron-crown", 4), .. TestGames.Repeat("whisper", 4)];
    }

    private static CardMatch BeginPlaying()
    {
        CardMatch match = new(TestGames.Forest, new MatchStart { Deck = Deck, OtherDeck = Deck, Seed = 3, FirstSide = 0 });
        match.Do(MatchChoice.KeepHand());
        match.Do(MatchChoice.KeepHand());
        return match;
    }

    private static int CountHand(MatchView view, int side)
    {
        return view.Cards.Count(view.Places.GetHand(side));
    }

    private static IReadOnlyList<MatchRefusal> CheckHand(CardMatch match)
    {
        return [.. match.State.Table.GetCards(match.Places.GetHand(match.Chooser)).ToArray().Select(card => match.Check(MatchChoice.Play(card)))];
    }

    private static IEnumerable<MatchEvent> AllEvents(MatchView view)
    {
        return Enumerable.Range(0, view.EventCount).Select(view.GetEvent);
    }

    /// <summary>Plays everything, attacks with everybody, and never blocks.</summary>
    private static MatchChoice ChooseBoldly(CardMatch match)
    {
        IReadOnlyList<MatchChoice> choices = match.ListChoices();
        return choices.LastOrDefault(choice => choice.Kind == MatchChoiceKind.Play)
            ?? choices.FirstOrDefault(choice => choice.Kind == MatchChoiceKind.PutShard)
            ?? choices.LastOrDefault(choice => choice.Kind == MatchChoiceKind.Attack)
            ?? choices[0];
    }

    private sealed class CountingChance : IMatchChance
    {
        public List<int> Asked { get; } = [];

        public int Extra { get; init; }

        public int Choose(int count)
        {
            Asked.Add(count);
            return count - 1 + Extra;
        }
    }
}
