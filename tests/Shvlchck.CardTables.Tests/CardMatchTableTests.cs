// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardMatches;
using Shvlchck.CardMatches.Tests;
using Shvlchck.CardOpponents;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Graphics.Tests;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CardTables.Tests;

/// <summary>Matches at the table, with two games that have nothing but their rules from the engine's tests.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class CardMatchTableTests(GraphicsCard graphicsCard)
{
    private static readonly MatchChoiceKind[] KindsInEachMatch =
        [MatchChoiceKind.KeepHand, MatchChoiceKind.PutShard, MatchChoiceKind.Play, MatchChoiceKind.Attack, MatchChoiceKind.EndTurn];

    /// <summary>The forest, with cards that the player can use and cards that need a target.</summary>
    private static readonly CardCatalog Skilled = TestGames.Add(
        """
        "archer": { "title": "Archer", "kind": "creature", "group": "ash", "cost": 2, "attack": 1, "health": 2, "abilities": [{ "kind": "used", "shards": 1, "exhausts": true, "effects": [{ "do": "damage", "amount": 1, "target": "chosenEnemyOrPlayer" }] }] },
        "healer": { "title": "Healer", "kind": "creature", "group": "oak", "cost": 2, "attack": 1, "health": 3, "abilities": [{ "kind": "used", "shards": 1, "exhausts": true, "effects": [{ "do": "heal", "amount": 3, "target": "chosenAnybody" }] }] },
        "arrow": { "title": "Arrow", "kind": "trick", "group": "ash", "cost": 1, "abilities": [{ "kind": "moment", "when": "played", "effects": [{ "do": "damage", "amount": 2, "target": "chosenAnybody" }] }] },
        "seeds": { "title": "Seeds", "kind": "trick", "group": "oak", "cost": 1, "abilities": [{ "kind": "moment", "when": "played", "effects": [{ "do": "makeTokens", "token": "sprout", "amount": 2 }] }] },
        "snare": { "title": "Snare", "kind": "answer", "group": "oak", "cost": 1, "abilities": [{ "kind": "moment", "when": "played", "effects": [{ "do": "damage", "amount": 3, "target": "chosenAttacker" }] }] }
        """,
        rules => rules with { Hand = TestGames.Forest.Rules.Hand });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WholeMatchesArePlayedWithTheMouseOrWithKeys(bool usesMouse)
    {
        HashSet<MatchChoiceKind> done = [];
        int targets = 0;

        for (int number = 0; number < 4; number++)
        {
            using TestTable test = new(graphicsCard.Device, RandomMatches.Begin(number, Skilled));
            TableHand hand = new(test, usesMouse);
            hand.Player.PlayToTheEnd();
            done.UnionWith(hand.Player.Done.Keys);
            targets += hand.Targets;
            Assert.Contains(test.Table.Page.Buttons, button => button is { IsMain: true, Spot.Name: TableButtonNames.PlayAgain });
        }

        Assert.Superset(KindsInEachMatch.ToHashSet(), done);
        Assert.Contains(MatchChoiceKind.Block, done);
        Assert.Contains(MatchChoiceKind.UseAbility, done);
        Assert.True(targets > 5);
    }

    /// <summary>Other kinds of cards, no shards, no fights and no first hand.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AGameWithoutShardsAndFightsIsPlayedToo(bool usesMouse)
    {
        using TestTable test = new(graphicsCard.Device, BeginCrowns());
        TableHand hand = new(test, usesMouse);
        hand.Player.PlayToTheEnd();

        Assert.Equal([MatchChoiceKind.Play, MatchChoiceKind.EndTurn], hand.Player.Done.Keys.Order());
        Draw(test);
    }

    [Fact]
    public void AfterAMatchThePlayerCanPlayAgainOrLeave()
    {
        using TestTable test = new(graphicsCard.Device, BeginCrowns());
        TableHand hand = new(test, usesMouse: false);
        hand.Player.PlayToTheEnd();

        Assert.Equal(TableWish.Leave, hand.Press(TableButtonNames.Leave));
        Assert.Equal(TableWish.PlayAgain, hand.Press(TableButtonNames.PlayAgain));
        Assert.Equal(TableWish.PlayAgain, test.Step(new TableInput { IsMainPressed = true }));
    }

    /// <summary>The game can keep a match after it left the table, such as to save it.</summary>
    [Fact]
    public void TheTableStopsFollowingAMatchThatLeftIt()
    {
        CardMatch first = BeginCrowns();
        using TestTable test = new(graphicsCard.Device, first);
        ShownMatch ofFirst = test.Table.Shown;
        CardMatch second = BeginCrowns();
        test.Table.Begin(second, view => view.ListChoices()[0], "Me", "You");
        ShownMatch ofSecond = test.Table.Shown;
        first.Do(first.ListChoices()[0]);
        Assert.False(ofFirst.HasNext);

        test.Table.Dispose();
        second.Do(second.ListChoices()[0]);
        Assert.False(ofSecond.HasNext);
    }

    [Fact]
    public void ACardIsDraggedOntoTheTable()
    {
        TestMatch game = new();
        int lantern = game.PutInHand(0, "lantern");
        game.PutShards(0, "wolf", 2);
        using TestTable test = new(graphicsCard.Device, game.Match);
        test.Step();
        test.Table.CatchUp();
        new TableHand(test, usesMouse: true).Drag(TableSpot.OfCard(lantern), new Vector2(640f, 300f));

        Assert.Equal(test.Table.View.Places.GetRow(0, "tool"), test.Table.View.GetCard(lantern)!.Value.Place);
    }

    [Fact]
    public void ThePlayerIsToldWhyACardCannotBePlayed()
    {
        TestMatch game = new();
        int giant = game.PutInHand(0, "giant");
        game.PutShards(0, "wolf", 1);
        game.Do(MatchChoice.PutShard(game.PutInHand(0, "mouse")));
        using TestTable test = new(graphicsCard.Device, game.Match);
        test.Step();
        test.Table.CatchUp();
        _ = new TableHand(test, usesMouse: false).Press(TableSpot.OfCard(giant));

        Assert.True(test.Table.IsRefusal);
        Assert.Contains(TableSound.Refuse, test.Heard);
        Assert.Equal("You need more coins of this color.", test.Table.Message);
        test.Step(new TableInput { IsBackPressed = true });
        Assert.False(test.Table.IsRefusal);
    }

    [Fact]
    public void AGraveyardOpensAsAPageAndClosesAgain()
    {
        TestMatch game = new();
        int feast = game.Play(0, "feast");
        using TestTable test = new(graphicsCard.Device, game.Match);
        test.Step();
        test.Table.CatchUp();
        TableHand hand = new(test, usesMouse: true);
        _ = hand.Press(new TableSpot(TableSpot.Graveyard, CardMatchTable.OwnSide));

        Assert.Equal(CardMatchTable.OwnSide, test.Table.GraveyardSide);
        Assert.Equal([feast], test.Table.GraveyardCards);
        Draw(test);
        _ = hand.Press(TableButtonNames.Close);
        Assert.Null(test.Table.GraveyardSide);
    }

    [Fact]
    public void ACardUnderTheMouseIsShownLargeAfterAMoment()
    {
        using TestTable test = new(graphicsCard.Device, RandomMatches.Begin(1, TestGames.Forest));
        test.Step();
        test.Table.CatchUp();
        int card = test.Table.View.Cards.GetCards(test.Table.View.Places.GetHand(0))[0]!.Value;
        Vector2 place = new TableHand(test, usesMouse: true).FindFree(TableSpot.OfCard(card));
        Assert.Null(test.Table.Reading);

        for (int step = 0; step < TestTable.StepsPerSecond / 2; step++)
        {
            test.Step(new TableInput { MousePosition = place });
        }

        Assert.Equal(test.Table.View.GetCard(card)!.Value.Printed, test.Table.Reading);
    }

    /// <summary>The other side gets a view of its own. The table never gives away what the player must not know.</summary>
    [Fact]
    public void TheStateSaysNothingAboutHiddenCards()
    {
        using TestTable test = new(graphicsCard.Device, RandomMatches.Begin(2, TestGames.Forest), view =>
        {
            Assert.Equal(CardMatchTable.OtherSide, view.Side);
            return new CardOpponent(TestGames.Forest).Choose(view);
        });
        new TableHand(test, usesMouse: false).Player.WaitForTurn();
        GameState state = new();
        test.Table.ReportState(state);

        Assert.All(test.Table.View.Cards.GetCards(test.Table.View.Places.GetHand(1)).ToArray(), card => Assert.Null(card));
        Assert.Contains("Keep hand", state.ToJson(), StringComparison.Ordinal);
    }

    [Fact]
    public void DrawingATableAtRestMakesNoGarbage()
    {
        using TestTable test = new(graphicsCard.Device, RandomMatches.Begin(3, Skilled));
        CardTablePlayer player = new TableHand(test, usesMouse: false).Player;
        player.WaitForTurn();

        while (test.Table.View.Turn < 8)
        {
            player.Choose(new CardOpponent(Skilled).Choose(test.Table.View));
            player.WaitForTurn();
        }

        Frame frame = new(graphicsCard.Device);

        GarbageCheck.AssertMakesNone(() =>
        {
            frame.Begin(blend: 1f, TestTable.Screen);
            test.Table.Draw(frame, blend: 1f);
        });
    }

    [Theory]
    [InlineData("frozen", "needs these marks in the files of the faces of the cards: frozen.")]
    [InlineData("grave", "needs these signs in the files of the faces of the cards: grave.")]
    public void WhatTheFacesDoNotHaveIsNamed(string name, string expected)
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => new TestTable(graphicsCard.Device, BeginCrowns(), missing: name));

        Assert.Equal(CardTableErrorCodes.WrongTable, exception.Code);
        Assert.Contains(expected, exception.Message, StringComparison.Ordinal);
    }

    private static CardMatch BeginCrowns()
    {
        string[] deck = [.. Enumerable.Repeat(new[] { "gold-crown", "iron-crown", "whisper" }, 4).SelectMany(cards => cards)];
        return new CardMatch(TestGames.Crowns, new MatchStart { Deck = deck, OtherDeck = deck, Seed = 1 });
    }

    private void Draw(TestTable test)
    {
        Frame frame = new(graphicsCard.Device);
        frame.Begin(blend: 1f, TestTable.Screen);
        test.Table.Draw(frame, blend: 1f);
    }
}
