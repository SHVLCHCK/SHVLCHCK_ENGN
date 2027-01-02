// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Cards.DeckAndHand;

namespace Shvlchck.Spaces.Tests.Cards;

/// <summary>Takes and lays cards in the space Cards, with its real data.</summary>
public sealed class DeckAndHandTests
{
    private const string Name = "cards/deck-and-hand";
    private const int FirstPlace = MatchingCards.FirstPlace;

    [Fact]
    public void BothSidesGetTheirCards()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        DeckAndHandSpace space = game.Get<DeckAndHandSpace>();
        game.Play("wait 3 steps");
        Assert.True(space.Cards.Movement.IsMoving);
        Assert.True(space.Cards.Movement.CountLying(MatchingCards.Deck) > 30);

        Assert.Equal([23, 5, 5, 1, 1, 1], Enumerable.Range(0, 6).Select(space.Game.Table.Count));
        Assert.All(space.Cards.View.GetCards(MatchingCards.OtherHand).ToArray(), card => Assert.Null(card));
        game.PlayUntil("wait 1 step", () => !space.Cards.Movement.IsMoving, mostTimes: 120);
        Assert.Equal(23, space.Cards.Movement.CountLying(MatchingCards.Deck));
        game.AssertPlayed("sounds/placeholder_menu-move.wav");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheMouseLaysACardByDraggingAndByClicking(bool isDragged)
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        DeckAndHandSpace space = game.Get<DeckAndHandSpace>();
        (int card, int place) = FindWay(game, space, fits: true);
        string script = isDragged
            ? $"{MoveTo(FindCard(space, card))}\nwait 1 step\nhold press for 2 steps\n{MoveTo(FindPlace(place))}\nhold press for 10 steps\nwait 1 step"
            : $"{MoveTo(FindCard(space, card))}\nwait 1 step\npress press\n{MoveTo(FindPlace(place))}\nwait 1 step\npress press";
        game.Play(script);

        Assert.Contains(card, space.Game.Table.GetCards(place).ToArray());
        Assert.Equal(4, space.Game.Table.Count(MatchingCards.Hand));
    }

    [Fact]
    public void TheKeysLayACardToo()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        DeckAndHandSpace space = game.Get<DeckAndHandSpace>();
        (int card, int place) = FindWay(game, space, fits: true);
        int steps = space.Game.Table.GetCards(MatchingCards.Hand).IndexOf(card) + 1;
        game.Play(string.Join('\n', Enumerable.Repeat("press move-right", steps)));
        Assert.Equal(card, space.Cards.Movement.Pointed);

        // The keys offer only places that take the card, the first one first.
        game.Play("press choose\nwait 20 steps");
        Assert.True(Assert.Single(space.Cards.Movement.FromBelow, shown => shown.Card == card).IsCarried);
        game.Play("press choose");
        Assert.Equal(place, space.Game.Table.FindPlace(card));
    }

    [Fact]
    public void ACardThatDoesNotFitGoesBack()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        DeckAndHandSpace space = game.Get<DeckAndHandSpace>();
        (int card, int place) = FindWay(game, space, fits: false);
        game.Play($"{MoveTo(FindCard(space, card))}\nwait 1 step\nhold press for 2 steps\n{MoveTo(FindPlace(place))}\nhold press for 10 steps\nwait 1 step");

        Assert.Equal(MatchingCards.Hand, space.Game.Table.FindPlace(card));
        Assert.Contains("does not fit", space.TopText, StringComparison.Ordinal);
        game.AssertPlayed("sounds/placeholder_locked.wav");
    }

    [Fact]
    public void APauseDropsNothing()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        DeckAndHandSpace space = game.Get<DeckAndHandSpace>();
        (int card, int place) = FindWay(game, space, fits: true);
        game.Play($"{MoveTo(FindCard(space, card))}\nwait 1 step\nhold press for 2 steps\n{MoveTo(FindPlace(place))}\nhold press for 5 steps");
        Assert.Contains("\"carried\": \"", game.GetState().ToJson(), StringComparison.Ordinal);
        game.Play("lose focus\nwait 5 steps\npress menu-back\nwait 5 steps");

        Assert.Equal(MatchingCards.Hand, space.Game.Table.FindPlace(card));
        Assert.Contains("\"carried\": null", game.GetState().ToJson(), StringComparison.Ordinal);
    }

    [Fact]
    public void TheDeckGivesCardsUntilTheHandIsFull()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        DeckAndHandSpace space = game.Get<DeckAndHandSpace>();
        game.Play($"press card-draw\n{MoveTo(FindPlace(MatchingCards.Deck))}\nwait 1 step\npress press");
        Assert.Equal(7, space.Game.Table.Count(MatchingCards.Hand));

        game.Play("press card-draw\npress card-draw\npress card-draw");
        Assert.Equal(9, space.Game.Table.Count(MatchingCards.Hand));
        Assert.Contains("Your hand is full", space.TopText, StringComparison.Ordinal);

        // All cards come back first, and then they are dealt.
        game.Play("press card-deal");
        Assert.Equal(36, space.Game.Table.Count(MatchingCards.Deck));
        game.PlayUntil("wait 1 step", () => space.Game.Table.Count(MatchingCards.Hand) > 0, mostTimes: 200);
        Assert.Equal([23, 5, 5, 1, 1, 1], Enumerable.Range(0, 6).Select(space.Game.Table.Count));

        game.Play("press change");
        Assert.True(space.Cards.Movement.IsCalm);
    }

    /// <summary>The other hand lays only what fits, and no card gets lost.</summary>
    [Fact]
    public void AllCardsStayInTheGameHoweverItIsPlayed()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        game.Play("wait 3 steps");
        MatchingCards cards = game.Get<DeckAndHandSpace>().Game;
        RandomNumbers random = new(3);

        for (int turn = 0; turn < 3_000; turn++)
        {
            (int Card, int Place)[] ways = [.. ListWays(cards, fits: true)];

            if (ways.Length > 0 && random.NextBool(0.8f))
            {
                (int card, int place) = random.Pick(ways);
                int[] tops = [.. Enumerable.Range(FirstPlace, 3).Select(goal => cards.Table.GetTop(goal)!.Value)];
                int others = cards.Table.Count(MatchingCards.OtherHand);
                cards.Lay(card, place);
                tops[place - FirstPlace] = card;

                if (cards.Table.Count(MatchingCards.OtherHand) < others)
                {
                    int changed = Enumerable.Range(0, 3).Single(goal => cards.Table.GetTop(goal + FirstPlace) != tops[goal]);
                    (CardName top, CardName below) = (new(cards, cards.Table.GetTop(changed + FirstPlace)!.Value), new(cards, tops[changed]));
                    Assert.True(top.Group == below.Group || top.Number == below.Number);
                }
            }
            else if (!cards.TryDraw(MatchingCards.Hand))
            {
                cards.Collect();
                cards.Deal();
            }

            Assert.Equal(36, Enumerable.Range(0, 6).Sum(cards.Table.Count));
        }
    }

    /// <summary>Waits until all cards lie still, and finds a card of the player and a place. The first place that fits comes first.</summary>
    private static (int Card, int Place) FindWay(HeadlessGame<SpacesGame> game, DeckAndHandSpace space, bool fits)
    {
        game.Play("wait 3 steps");
        game.PlayUntil("wait 1 step", () => !space.Cards.Movement.IsMoving, mostTimes: 200);
        return ListWays(space.Game, fits).First();
    }

    private static IEnumerable<(int Card, int Place)> ListWays(MatchingCards cards, bool fits)
    {
        return from card in cards.Table.GetCards(MatchingCards.Hand).ToArray()
               from place in Enumerable.Range(FirstPlace, 3)
               where cards.Fits(card, place) == fits
               select (card, place);
    }

    /// <summary>The picture is 1280 by 720 and shows 11 tiles from top to bottom, with the middle of the table in its middle.</summary>
    private static string MoveTo(Vector2 tiles)
    {
        Vector2 pixels = new Vector2(640f, 360f) + (tiles * (720f / 11f));
        return FormattableString.Invariant($"move mouse to {(int)pixels.X} {(int)pixels.Y}");
    }

    private static Vector2 FindCard(DeckAndHandSpace space, int card)
    {
        Vector3 place = space.Cards.Movement.FromBelow.Single(shown => shown.Card == card).Pose.Position;
        return new Vector2(place.X, place.Z);
    }

    private static Vector2 FindPlace(int place)
    {
        return place == MatchingCards.Deck ? new Vector2(-6.5f, 0f) : new Vector2((place - FirstPlace - 1) * 2.5f, 0f);
    }

    private readonly record struct CardName(string? Group, int? Number)
    {
        public CardName(MatchingCards cards, int card)
            : this(cards.Table.Deck[card].Group, cards.Table.Deck[card].Number)
        {
        }
    }
}
