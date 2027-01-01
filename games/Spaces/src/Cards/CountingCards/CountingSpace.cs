// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Cards;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;

namespace Shvlchck.Games.Spaces.Cards.CountingCards;

/// <summary>A small game of 21 against a dealer with fixed rules. Nobody can win or lose more than a round.</summary>
internal sealed class CountingSpace : ISpace, IDisposable
{
    private readonly SpaceTools tools;
    private readonly CountingFile file;
    private readonly Sound wonSound;
    private readonly Sound lostSound;

    /// <summary>How many rounds ended in each way, as far as the player has seen it.</summary>
    private readonly Dictionary<RoundEnd, int> ends = new() { [RoundEnd.None] = 0, [RoundEnd.Won] = 0, [RoundEnd.Lost] = 0, [RoundEnd.Even] = 0 };

    /// <summary>The end of the round that the player can see. The rules know it earlier, while the cards of the dealer are still dealt.</summary>
    private RoundEnd shownEnd;

    public CountingSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(CountingFile.FileName, CountingFile.Format);
        CardDeck deck = CardDeck.Load(tools.Data, CountingFile.DeckFileName);
        ThrowIfWrong(deck);
        Round = new CountingRound(deck, file.Rules, tools.Random);
        Cards = new PlainCards(tools.Placeholders, tools.Mixer, Round.Table, [file.Deck, file.Player, file.Dealer, file.Used], new Vector2(file.TilesWide, file.TilesHigh));
        wonSound = Sound.Load(tools.Data, file.WonSound);
        lostSound = Sound.Load(tools.Data, file.LostSound);
        Cards.Play(Round.Deal);
    }

    public CountingRound Round { get; }

    public PlainCards Cards { get; }

    public string TopText
    {
        get
        {
            string text = shownEnd switch
            {
                RoundEnd.Won => file.Texts.Won,
                RoundEnd.Lost => file.Texts.Lost,
                RoundEnd.Even => file.Texts.Even,
                _ => Round.End == RoundEnd.None ? file.Texts.Playing : file.Texts.Waiting,
            };
            return text.Fill(
                ("own", CountSeen(CountingRound.Player)),
                ("dealer", CountSeen(CountingRound.Dealer)),
                ("won", ends[RoundEnd.Won]),
                ("lost", ends[RoundEnd.Lost]),
                ("even", ends[RoundEnd.Even]));
        }
    }

    public string HelpText => Round.End == RoundEnd.None ? file.Texts.Help : file.Texts.Again;

    public void Step(InputState input)
    {
        int? clicked = input.WasPressed("press") ? Cards.FindPlace(input.MousePosition, input.ScreenSize) : null;

        if (Round.End != RoundEnd.None)
        {
            if (input.WasPressed("card-deal") || clicked == CountingRound.Deck)
            {
                ShowEnd(isAtOnce: true);
                shownEnd = RoundEnd.None;
                Cards.Play(Round.Clear, Round.Deal);
            }
        }
        else if (input.WasPressed("card-draw") || clicked == CountingRound.Deck)
        {
            Cards.Play(Round.TakeCard);
        }
        else if (input.WasPressed("card-stop") || clicked == CountingRound.Dealer)
        {
            Cards.Play(Round.Stop);
        }

        Cards.Movement.IsCalm ^= input.WasPressed("change");
        Cards.Step();
        ShowEnd(isAtOnce: false);
    }

    public void Draw(Frame frame, float blend)
    {
        Cards.Draw(frame, blend, goal: null, CountingRound.Deck, CountingRound.Used);
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Cards.WriteCards(CountingRound.Player));
        state.Add("playerCount", CountSeen(CountingRound.Player));
        state.Add("dealer", Cards.WriteCards(CountingRound.Dealer));
        state.Add("dealerCount", CountSeen(CountingRound.Dealer));
        state.Add("end", shownEnd);
    }

    public void Dispose()
    {
        Cards.Dispose();
    }

    /// <summary>Shows how the round ended, once its last card lies there or the player does not want to wait for it.</summary>
    private void ShowEnd(bool isAtOnce)
    {
        if (shownEnd == Round.End || (Cards.IsMoving && !isAtOnce))
        {
            return;
        }

        shownEnd = Round.End;
        ends[shownEnd]++;

        if (shownEnd is RoundEnd.Won or RoundEnd.Lost)
        {
            tools.Mixer.PlayEffect(shownEnd == RoundEnd.Won ? wonSound : lostSound);
        }
    }

    /// <summary>Counts only what the player sees, so the line at the top cannot give the hidden card away.</summary>
    private int CountSeen(int side)
    {
        return CountingRound.Count(Round.Table.Deck, file.Rules, Cards.View.GetCards(side));
    }

    private void ThrowIfWrong(CardDeck deck)
    {
        if (deck.Count < file.Rules.LeastInDeck || Enumerable.Range(0, deck.Count).Any(card => deck[card].Number is null or < 1))
        {
            throw DataMistake.In(CountingFile.DeckFileName, "Every card needs a number of at least 1, and the deck at least 'leastInDeck' cards.");
        }

        if (file.Rules.DealerStopsAt > file.Rules.Goal)
        {
            throw DataMistake.In(CountingFile.FileName, "'dealerStopsAt' is above 'goal', so the dealer would always lose.");
        }
    }
}
