// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Cards;
using Shvlchck.Core;
using Shvlchck.Dragging;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;

namespace Shvlchck.Games.Spaces.Cards.DeckAndHand;

/// <summary>The player takes cards from a deck and lays them on places, with the mouse, with keys or with a gamepad.</summary>
internal sealed class DeckAndHandSpace : ISpace, IDragGame<int, int>, IDisposable
{
    private readonly DeckAndHandFile file;
    private readonly SpaceTools tools;
    private readonly PlainCards cards;
    private readonly DragAndDrop<int, int> drag;
    private readonly List<int> hand = [];
    private readonly int[] places;
    private readonly Sound refusedSound;
    private string topText;

    public DeckAndHandSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(DeckAndHandFile.FileName, DeckAndHandFile.Format);
        Game = new MatchingCards(CardDeck.Load(tools.Data, DeckAndHandFile.DeckFileName), file, tools.Random);

        if (Game.Table.Deck.Count < (2 * file.CardsDealt) + file.Places.Count || file.Places.Count == 0 || file.CardsDealt > file.MostInHand)
        {
            throw DataMistake.In(
                DeckAndHandFile.FileName, "'cardsDealt' has to fit to the size of the deck and to 'mostInHand', and there has to be at least one place.");
        }

        places = [.. Enumerable.Range(MatchingCards.FirstPlace, file.Places.Count)];
        cards = new PlainCards(tools.Placeholders, tools.Mixer, Game.Table, [file.Deck, file.Hand, file.OtherHand, .. file.Places], new Vector2(file.TilesWide, file.TilesHigh));
        drag = new DragAndDrop<int, int>(file.Dragging);
        refusedSound = Sound.Load(tools.Data, file.RefusedSound);
        cards.Play(Game.Collect, Game.Deal);
        topText = file.TopText;
    }

    public MatchingCards Game { get; }

    public PlainCards Cards => cards;

    public string TopText => topText.Fill(("deck", cards.View.Count(MatchingCards.Deck)));

    public string HelpText => file.HelpText;

    /// <summary>The cards that the player can pick up.</summary>
    IReadOnlyList<int> IDragGame<int, int>.Things => hand;

    IReadOnlyList<int> IDragGame<int, int>.Places => places;

    public void Step(InputState input)
    {
        ListHand();
        DragResult<int, int> result = drag.Step(ReadDrag(input), this);
        bool isOnDeck = input.WasPressed("press") && cards.FindPlace(input.MousePosition, input.ScreenSize) == MatchingCards.Deck;
        bool isDeckEmpty = cards.View.Count(MatchingCards.Deck) == 0;

        if (result is { End: DragEnd.Dropped, Thing: int card, Place: int place })
        {
            cards.Play(() => Game.Lay(card, place));
            topText = file.TopText;
        }
        else if (result.End == DragEnd.Refused)
        {
            Refuse(file.RefusedText);
        }
        else if (drag.Carried is null && (input.WasPressed("card-deal") || (isOnDeck && isDeckEmpty)))
        {
            cards.Play(Game.Collect, Game.Deal);
            topText = file.TopText;
        }
        else if (drag.Carried is null && (input.WasPressed("card-draw") || isOnDeck))
        {
            bool hasDrawn = false;
            cards.Play(() => hasDrawn = Game.TryDraw(MatchingCards.Hand));
            topText = file.TopText;

            if (!hasDrawn)
            {
                Refuse(file.NoCardText);
            }
        }

        ShowDragging(input);
        cards.Movement.IsCalm ^= input.WasPressed("change");
        cards.Step();
    }

    /// <summary>A pause puts the carried card back, so that letting go of the button behind the menu drops nothing.</summary>
    public void Rest()
    {
        _ = drag.Interrupt();
    }

    public void Draw(Frame frame, float blend)
    {
        cards.Draw(frame, blend, drag.IsAccepted ? drag.Place : null, MatchingCards.Deck);
    }

    public void ReportState(GameState state)
    {
        state.Add("deck", cards.View.Count(MatchingCards.Deck));
        state.Add("hand", string.Join(", ", hand.Select(card => Game.Table.Deck[card].Name)));
        state.Add("otherHand", cards.View.Count(MatchingCards.OtherHand));
        state.Add("places", string.Join(", ", places.Select(place => cards.View.GetTop(place) is int top ? Game.Table.Deck[top].Name : "-")));
        state.Add("carried", drag.Carried is int carried ? Game.Table.Deck[carried].Name : null);
        state.Add("isCalm", cards.Movement.IsCalm);
    }

    public int? FindThing(Vector2 mouse, ScreenSize screen)
    {
        return cards.FindCard(mouse, screen, MatchingCards.Hand);
    }

    int? IDragGame<int, int>.FindPlace(Vector2 mouse, ScreenSize screen)
    {
        return cards.FindPlace(mouse, screen) is int place && place >= MatchingCards.FirstPlace ? place : null;
    }

    public bool CanDrop(int thing, int place)
    {
        return Game.Fits(thing, place);
    }

    public void Dispose()
    {
        cards.Dispose();
    }

    private static DragInput ReadDrag(InputState input)
    {
        return new DragInput
        {
            MousePosition = input.MousePosition,
            HasMouseMoved = input.HasMouseMoved,
            ScreenSize = input.ScreenSize,
            IsGrabPressed = input.WasPressed("press"),
            IsGrabReleased = input.WasReleased("press"),
            StepsToNext = (input.WasPressed("move-right") ? 1 : 0) - (input.WasPressed("move-left") ? 1 : 0),

            // The left mouse button chooses too, but here it already drags.
            IsChoosePressed = input.WasPressed("choose") && !input.WasPressed("press"),
            IsBackPressed = input.WasPressed("take-back"),
        };
    }

    /// <summary>Only the cards that the player sees can be picked up, so this comes from the view.</summary>
    private void ListHand()
    {
        hand.Clear();

        foreach (int? card in cards.View.GetCards(MatchingCards.Hand))
        {
            hand.Add(card!.Value);
        }
    }

    private void ShowDragging(InputState input)
    {
        cards.Movement.Pointed = drag.Pointed;

        if (drag.Carried is not int carried)
        {
            return;
        }

        if (drag.FollowsMouse && input.MousePosition is Vector2 mouse)
        {
            cards.CarryWithMouse(carried, mouse, input.ScreenSize);
        }
        else
        {
            cards.Movement.CarryAbove(carried, drag.IsAccepted ? drag.Place : null);
        }
    }

    private void Refuse(string text)
    {
        topText = text;
        tools.Mixer.PlayEffect(refusedSound);
    }
}
