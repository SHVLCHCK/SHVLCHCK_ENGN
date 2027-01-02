// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;
using Shvlchck.Core;

namespace Shvlchck.CardCollections;

/// <summary>Fills a deck with good cards that fit to those in it. What is good comes from the data of the game.</summary>
/// <remarks>
/// It takes one card after the other, always the one that helps the deck the most now: with a cost and a kind of which too few are there, that is
/// good for its cost, and that has something in common with the deck. It never takes a card out.
/// </remarks>
public sealed class DeckFiller
{
    private readonly CardCatalog catalog;
    private readonly DeckFillingFile numbers;
    private readonly CardTrait[] common;
    private readonly Candidate[] candidates;

    /// <summary>Prepares the cards, so that filling a deck is fast.</summary>
    /// <param name="catalog">All cards of the game.</param>
    /// <param name="numbers">What makes a good deck, from <see cref="DeckFillingFile.Load"/>.</param>
    /// <param name="common">What cards of a good deck have in common, such as <see cref="CardTrait.ForKeywords"/>, or null for nothing.</param>
    /// <param name="getLabel">Gives the label of a card for <see cref="DeckFillingFile.Labels"/>, such as how rare it is, or null for none.</param>
    /// <exception cref="ShvlchckException">Thrown when the file has a label that no card has.</exception>
    public DeckFiller(
        CardCatalog catalog, DeckFillingFile numbers, IReadOnlyList<CardTrait>? common = null, Func<PrintedCard, string?>? getLabel = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(numbers);
        this.catalog = catalog;
        this.numbers = numbers;
        this.common = [.. common ?? []];
        ThrowIfLabelIsUnknown(getLabel);
        IReadOnlyDictionary<PrintedCard, double> worth = CardWorth.Compare(catalog);
        candidates = [.. catalog.Cards.Where(card => !card.IsToken).Select(card => CreateCandidate(card, worth[card], getLabel?.Invoke(card)))];
    }

    /// <summary>A card that can be taken, with the points that it has in every deck.</summary>
    private sealed record Candidate(PrintedCard Card, double Points, IReadOnlyList<string>[] Values);

    /// <summary>Fills a deck up to the number of cards that the rules want.</summary>
    /// <param name="deck">The deck, which itself does not change. It can be empty.</param>
    /// <param name="random">Chooses a group for a deck without one, and adds a little chance to the points.</param>
    /// <param name="group">The group from which to take cards when the deck has none yet, or null for any.</param>
    /// <returns>
    /// The full deck. When the deck was right but for missing cards, and the game has enough cards, it passes <see cref="CardCatalog.CheckDeck"/>.
    /// </returns>
    public DeckEntry Fill(DeckEntry deck, RandomNumbers random, string? group = null)
    {
        ArgumentNullException.ThrowIfNull(deck);
        ArgumentNullException.ThrowIfNull(random);
        string? mainGroup = DeckDraft.FindMainGroup(catalog, deck.Cards) ?? group ?? PickGroup(random);
        Filling filling = new(this, deck.Cards, mainGroup);

        while (filling.CardCount < catalog.Rules.Deck.Cards && filling.FindBest(random) is Candidate best)
        {
            filling.Add(best);
        }

        return deck with { Cards = filling.Cards, Group = DeckDraft.FindMainGroup(catalog, filling.Cards) };
    }

    private void ThrowIfLabelIsUnknown(Func<PrintedCard, string?>? getLabel)
    {
        if (numbers.Labels is not { Count: > 0 } labels)
        {
            return;
        }

        HashSet<string> known = [.. catalog.Cards.Select(card => getLabel?.Invoke(card)).OfType<string>()];
        string[] unknown = [.. labels.Keys.Where(label => !known.Contains(label))];

        if (unknown.Length > 0)
        {
            throw new ShvlchckException(
                CardCollectionErrorCodes.WrongFilling,
                $"No card has these labels, which the file for filling decks names: {string.Join(", ", unknown)}. The cards have "
                    + $"{(known.Count == 0 ? "none" : string.Join(", ", known))}. Correct the names, or remove them.");
        }
    }

    private Candidate CreateCandidate(PrintedCard card, double worth, string? label)
    {
        double points = (worth * (numbers.ForWorth ?? 0)) + (label is null ? 0 : numbers.Labels?.GetValueOrDefault(label) ?? 0);
        return new Candidate(card, points, [.. common.Select(trait => trait.GetValues(card))]);
    }

    private string? PickGroup(RandomNumbers random)
    {
        string[] groups = [.. candidates.Select(candidate => candidate.Card.Group).OfType<string>().Distinct()];
        return groups.Length == 0 ? null : random.Pick(groups);
    }

    /// <summary>One deck while it is filled.</summary>
    private sealed class Filling
    {
        private readonly DeckFiller filler;
        private readonly string? group;
        private readonly double[] wantedCosts;
        private readonly Dictionary<string, double> wantedKinds;
        private readonly Dictionary<string, int>[] shared;

        public Filling(DeckFiller filler, IReadOnlyDictionary<string, int> cards, string? group)
        {
            this.filler = filler;
            this.group = group;
            int size = filler.catalog.Rules.Deck.Cards;
            IReadOnlyList<double> costs = filler.numbers.Costs ?? [];
            IReadOnlyDictionary<string, double> kinds = filler.numbers.Kinds ?? new Dictionary<string, double>();
            double allCosts = costs.Sum();
            double allKinds = kinds.Values.Sum();
            wantedCosts = [.. costs.Select(share => share / allCosts * size)];
            wantedKinds = kinds.ToDictionary(kind => kind.Key, kind => kind.Value / allKinds * size);
            shared = [.. filler.common.Select(_ => new Dictionary<string, int>())];
            Cards = new Dictionary<string, int>(cards);
            CardCount = cards.Values.Sum();

            foreach (Candidate candidate in filler.candidates)
            {
                Count(candidate, cards.GetValueOrDefault(candidate.Card.Name));
            }
        }

        public Dictionary<string, int> Cards { get; }

        public int CardCount { get; private set; }

        public void Add(Candidate candidate)
        {
            Cards[candidate.Card.Name] = Cards.GetValueOrDefault(candidate.Card.Name) + 1;
            CardCount++;
            Count(candidate, 1);
        }

        /// <summary>Finds the card with the most points. Cards of other groups come only when nothing else is left.</summary>
        public Candidate? FindBest(RandomNumbers random)
        {
            return FindBest(random, isOfOtherGroup: false) ?? FindBest(random, isOfOtherGroup: true);
        }

        private Candidate? FindBest(RandomNumbers random, bool isOfOtherGroup)
        {
            Candidate? best = null;
            double mostPoints = double.NegativeInfinity;

            foreach (Candidate candidate in filler.candidates)
            {
                PrintedCard card = candidate.Card;

                if (IsOfOtherGroup(card) != isOfOtherGroup || Cards.GetValueOrDefault(card.Name) >= filler.catalog.Rules.Deck.MostCopies)
                {
                    continue;
                }

                double points = GetPoints(candidate) + (random.NextFloat() * (filler.numbers.Chance ?? 0));

                if (points > mostPoints)
                {
                    (best, mostPoints) = (candidate, points);
                }
            }

            return best;
        }

        private bool IsOfOtherGroup(PrintedCard card)
        {
            return group is not null && card.Group is not null && card.Group != group;
        }

        private double GetPoints(Candidate candidate)
        {
            PrintedCard card = candidate.Card;
            DeckFillingFile numbers = filler.numbers;
            double points = candidate.Points - (Cards.GetValueOrDefault(card.Name) * (numbers.ForCopy ?? 0));
            points -= group is not null && card.Group is null ? numbers.ForNoGroup ?? 0 : 0;

            if (wantedCosts.Length > 0)
            {
                points += Math.Min(1, wantedCosts[FindCostPlace(card)]) * (numbers.ForCost ?? 0);
            }

            if (wantedKinds.Count > 0)
            {
                points += Math.Min(1, wantedKinds.GetValueOrDefault(card.Kind)) * (numbers.ForKind ?? 0);
            }

            return points + (GetCommonShare(candidate) * (numbers.ForCommon ?? 0));
        }

        /// <summary>Says which part of the deck has what this card has, from 0 to 1. Of several things, the one that most cards have counts.</summary>
        private double GetCommonShare(Candidate candidate)
        {
            int most = 0;

            for (int trait = 0; trait < shared.Length; trait++)
            {
                foreach (string value in candidate.Values[trait])
                {
                    most = Math.Max(most, shared[trait].GetValueOrDefault(value));
                }
            }

            return CardCount == 0 ? 0 : most / (double)CardCount;
        }

        /// <summary>Notes that some copies of a card are in the deck.</summary>
        private void Count(Candidate candidate, int copies)
        {
            if (copies == 0)
            {
                return;
            }

            if (wantedCosts.Length > 0)
            {
                wantedCosts[FindCostPlace(candidate.Card)] -= copies;
            }

            wantedKinds[candidate.Card.Kind] = wantedKinds.GetValueOrDefault(candidate.Card.Kind) - copies;

            for (int trait = 0; trait < shared.Length; trait++)
            {
                foreach (string value in candidate.Values[trait])
                {
                    shared[trait][value] = shared[trait].GetValueOrDefault(value) + copies;
                }
            }
        }

        private int FindCostPlace(PrintedCard card)
        {
            return Math.Min(card.Cost, wantedCosts.Length - 1);
        }
    }
}
