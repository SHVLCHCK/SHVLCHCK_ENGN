// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardCollections;
using Shvlchck.CardMatches;
using Shvlchck.CardViews;
using Shvlchck.Core;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A page on which a player looks through all cards and builds a deck. It has no pictures, so that the example stays short.</summary>
internal sealed class GardenDecks
{
    private const int StepsPerSecond = 60;

    private readonly CardCatalog catalog;
    private readonly CardSearch search;
    private readonly CardGrid grid;
    private readonly DeckFiller filler;
    private readonly DeckShelf shelf;
    private readonly RandomNumbers random = new(1);
    private DeckDraft? draft;
    private string? openDeck;

    public GardenDecks(GameData data, PlayerFiles playerFiles)
    {
        CardRulesFile rules = CardRulesFile.Load(data, "card-rules.json");
        catalog = CardCatalog.Load(data, rules, "garden-cards.json");
        CardWords words = CardWords.Load(data, catalog, "card-words.json");

        search = new CardSearch(
            catalog.Cards.Where(card => !card.IsToken),
            [CardTrait.ForKind(), CardTrait.ForCost(3), CardTrait.ForKeywords(rules)],
            new CardOrder("cost", CardOrder.ByCost),
            words.Describe);

        grid = new CardGrid(new CardGridSettings { Scale = 1f, ColumnWidth = 1.1f, RowHeight = 1.5f, SecondsBehind = 0.08f }, StepsPerSecond);

        filler = new DeckFiller(catalog, DeckFillingFile.Load(data, catalog, "deck-filling.json"), [CardTrait.ForKeywords(rules)]);

        shelf = new DeckShelf(catalog, CardDecksFile.Load(data, catalog, "card-decks.json").Decks, playerFiles);
    }

    public IReadOnlyList<PrintedCard> Found => search.Found;

    public CardGrid Grid => grid;

    public DeckShelf Shelf => shelf;

    public DeckDraft Draft => draft ?? throw new InvalidOperationException("No deck is open.");

    public void Step(Vector2 wheelTurn)
    {
        grid.Arrange(Vector3.Zero, width: 4.4f, height: 3f, search.Found.Count);
        grid.Scroll(-wheelTurn.Y);
        grid.Step();
    }

    public void Look(string kind, string words)
    {
        search.Toggle("kind", kind);
        search.LookFor(words);
        grid.GoToStart();
    }

    public void BeginDeck(string title)
    {
        ShelfDeck? deck = shelf.Add(new DeckEntry { Title = shelf.FindFreeTitle(title), Cards = new Dictionary<string, int>() });
        openDeck = deck?.Name;
        draft = deck is null ? null : new DeckDraft(catalog, deck.Deck);
    }

    public void Click(Vector3 place)
    {
        if (grid.Find(place) is int index && Draft.Add(search.Found[index]))
        {
            shelf.Save(openDeck!, Draft.Deck);
        }
    }

    public void FillTheRest()
    {
        Draft.Change(filler.Fill(Draft.Deck, random));
        shelf.Save(openDeck!, Draft.Deck);
    }
}
