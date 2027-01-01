// 270101_code
// 270101_documentation
using System.Numerics;
using System.Text.Json.Nodes;
using Shvlchck.Cards;
using Shvlchck.CardViews;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about card games, with a table in 3D.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class CardGameTests : IDisposable
{
    private readonly GuideGameData folder = new("card-game");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheKeysPlayACardAndTheOtherSideAnswers()
    {
        using HeadlessGame<CardGame> game = Start();
        game.Play("wait 90 steps");
        string[] before = ReadHand(game);
        Assert.Equal(4, before.Length);
        Assert.Null(Read(game)["top"]);

        game.Play("press menu-right\npress menu-select\nwait 10 steps\npress menu-select\nwait 1 step");

        Assert.Equal(before[1..], ReadHand(game));
        Assert.NotNull(Read(game)["top"]);
    }

    [Fact]
    public void TheMouseDragsACardInSpace()
    {
        using HeadlessGame<CardGame> game = Start();
        game.Play("wait 90 steps");
        string[] before = ReadHand(game);

        // From the first card of the hand to the pile.
        game.Play("move mouse to 470 580\nwait 1 step\nhold menu-click for 2 steps\nmove mouse to 725 330\nhold menu-click for 20 steps\nwait 1 step");

        Assert.Equal(before.Length - 1, ReadHand(game).Length);
        Assert.DoesNotContain(before[0], ReadHand(game));
    }

    [Fact]
    public void ACardMustBeHigherAndACrownFitsAlways()
    {
        CardDeck deck = CardDeck.Load(folder.Data, "cards.json");
        CardRules rules = new(deck, new RandomNumbers(1));
        int Find(string name) => Enumerable.Range(0, deck.Count).First(card => deck[card].Name == name);
        rules.Table.Move(Find("red-3"), CardRules.Pile);

        Assert.True(rules.Fits(Find("blue-4")));
        Assert.False(rules.Fits(Find("blue-3")));
        Assert.True(rules.Fits(Find("crown")));
        rules.Table.Move(Find("crown"), CardRules.Pile);
        Assert.True(rules.Fits(Find("green-1")));
    }

    /// <summary>A computer player thinks with a copy. Its hidden cards are guesses, and the real table stays as it is.</summary>
    [Fact]
    public void AGuessHasTheCardsThatOneSideSees()
    {
        CardDeck deck = CardDeck.Load(folder.Data, "cards.json");
        CardRules rules = new(deck, new RandomNumbers(1));
        rules.Deal();
        CardRules thought = new(deck, new RandomNumbers(2));
        CardView seen = new(rules.Table, side: 1);

        thought.Table.FillWithGuess(seen, new RandomNumbers(3));

        Assert.Equal(rules.Table.GetCards(CardRules.OtherHand).ToArray(), thought.Table.GetCards(CardRules.OtherHand).ToArray());
        Assert.NotEqual(rules.Table.GetCards(CardRules.Hand).ToArray(), thought.Table.GetCards(CardRules.Hand).ToArray());
    }

    [Fact]
    public void TheTableLooksLikeTheSavedPicture()
    {
        Image picture = SavedPicture.Draw(() =>
        {
            using HeadlessGame<CardGame> game = Start(canTakeScreenshots: true);
            game.Play("wait 90 steps\npress menu-right\npress menu-select\nwait 10 steps\npress menu-select\nwait 14 steps");
            return game.TakeScreenshot();
        });

        SavedPicture.AssertLooksLike("Cards.png", picture);
    }

    private HeadlessGame<CardGame> Start(bool canTakeScreenshots = false)
    {
        return HeadlessGame.Start(start => new CardGame(start), canTakeScreenshots: canTakeScreenshots, data: folder.Data);
    }

    private static JsonNode Read(HeadlessGame<CardGame> game)
    {
        return JsonNode.Parse(game.GetState().ToJson())!;
    }

    private static string[] ReadHand(HeadlessGame<CardGame> game)
    {
        return Read(game)["hand"]!.GetValue<string>().Split(", ");
    }
}
