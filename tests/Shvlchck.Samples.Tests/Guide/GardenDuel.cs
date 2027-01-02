// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;
using Shvlchck.Core;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A card game against the computer. Its rules and its cards are only data.</summary>
internal sealed class GardenDuel
{
    private const int Computer = 1;

    private readonly CardMatch match;
    private readonly CardWords words;
    private readonly MatchView computerView;
    private readonly CardMatch guess;
    private readonly RandomNumbers random;

    public GardenDuel(GameData data, int seed)
    {
        CardRulesFile rules = CardRulesFile.Load(data, "card-rules.json");
        CardCatalog catalog = CardCatalog.Load(data, rules, "garden-cards.json");
        words = CardWords.Load(data, catalog, "card-words.json");
        IReadOnlyList<string> deck = CardDecksFile.Load(data, catalog, "card-decks.json").Decks["busy-garden"].ListCards();
        match = new CardMatch(catalog, new MatchStart { Deck = deck, OtherDeck = deck, Seed = seed });
        View = match.CreateView(side: 0);

        computerView = match.CreateView(Computer);
        guess = computerView.CreateGuess(seed);
        random = new RandomNumbers(seed);
    }

    /// <summary>Gets what the player sees.</summary>
    public MatchView View { get; }

    /// <summary>Does what the player has chosen, when it is allowed, and then what the computer chooses.</summary>
    /// <returns>A text for the player when it is not allowed, or null.</returns>
    public string? Choose(MatchChoice choice)
    {
        MatchRefusal refusal = View.Check(choice);

        if (refusal != MatchRefusal.None)
        {
            return Explain(refusal);
        }

        match.Do(choice);
        LetComputerChoose();
        return null;
    }

    /// <summary>Lists whom the player can choose for a card in the hand, to light them up. It is empty when the card asks for nobody.</summary>
    public IReadOnlyList<MatchTarget> ListTargets(int card)
    {
        List<MatchTarget> targets = [];
        View.ListTargets(MatchChoice.Play(card), targets);
        return targets;
    }

    /// <summary>Writes what a card says, such as for a large view of it. The player cannot read a card that is face down.</summary>
    public string? Read(int card)
    {
        return View.GetCard(card)?.Printed is PrintedCard printed ? $"{printed.Title}\n{words.Describe(printed)}" : null;
    }

    /// <summary>The computer goes on until the match waits for the player.</summary>
    public void LetComputerChoose()
    {
        while (computerView.IsChoosing)
        {
            match.Do(computerView.ListChoices().MaxBy(Rate)!);
        }
    }

    /// <summary>Writes what happened since the last time, as the player saw it.</summary>
    public IEnumerable<string> Tell(int firstEvent)
    {
        for (int number = firstEvent; number < View.EventCount; number++)
        {
            MatchEvent happened = View.GetEvent(number);
            string who = happened.Side == View.Side ? "You" : "The computer";
            string card = happened.Printed?.Title ?? "a card";
            string? line = happened.Kind switch
            {
                MatchEventKind.CardDrawn => $"{who} drew {card}",
                MatchEventKind.ShardPut => $"{who} put down a shard: {happened.Group ?? "no group"}",
                MatchEventKind.CardPlayed => $"{who} played {card}",
                MatchEventKind.AbilityBegan => $"{card} does something",
                MatchEventKind.PlayerDamaged => $"{who} took {happened.Amount} damage from {happened.OtherPrinted?.Title}",
                MatchEventKind.Destroyed => $"{card} was destroyed",
                _ => null,
            };

            if (line is not null)
            {
                yield return line;
            }
        }
    }

    /// <summary>Tries a choice in a guess, so the computer never knows more than it sees.</summary>
    private int Rate(MatchChoice choice)
    {
        guess.FillWithGuess(computerView, random);
        guess.Do(choice);
        MatchView after = guess.CreateView(Computer);
        int onTable = after.Cards.Count(after.Places.GetRow(Computer, "creature")) - after.Cards.Count(after.Places.GetRow(0, "creature"));
        int shards = after.Cards.Count(after.Places.GetShards(Computer));
        int ending = choice.Kind == MatchChoiceKind.EndTurn ? 1 : 0;
        return (10 * (after.GetLife(Computer) - after.GetLife(0))) + (5 * onTable) + (3 * shards) - ending;
    }

    private static string Explain(MatchRefusal refusal)
    {
        return refusal switch
        {
            MatchRefusal.TooFewShards => "You cannot pay for it yet.",
            MatchRefusal.TooFewShardsOfGroup => "You need more shards of its group.",
            MatchRefusal.ShardPutAlready => "Only one shard in each turn.",
            MatchRefusal.NeedsTarget => "Choose a target first.",
            MatchRefusal.CameThisTurn => "It came in this turn, and is still tired.",
            _ => "That is not possible now.",
        };
    }
}
