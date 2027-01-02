// 270102_code
// 270102_documentation
using Shvlchck.Audio;
using Shvlchck.CardMatches;
using Shvlchck.CardMatchViews;
using Shvlchck.CardOpponents;
using Shvlchck.CardTables;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Spaces.Cards.CardsWithPowers;

/// <summary>A match against the computer, with cards that have rules of their own. All rules, cards, texts and places are in the data files.</summary>
internal sealed class CardMatchSpace : ISpace, IDisposable
{
    private readonly CardsWithPowersFile file;
    private readonly SpaceTools tools;
    private readonly CardCatalog catalog;
    private readonly IReadOnlyList<string> deck;
    private readonly CardOpponent opponent;
    private readonly MatchCardLooks looks;
    private readonly Sound moveSound;
    private readonly Sound chooseSound;
    private readonly Sound refusedSound;

    public CardMatchSpace(SpaceTools tools)
    {
        this.tools = tools;
        GameData data = tools.Data;
        file = data.Read(CardsWithPowersFile.FileName, CardsWithPowersFile.Format);

        // The rules of the game, its cards, a deck, and the computer that plays against the player.
        CardRulesFile rules = CardRulesFile.Load(data, "cards/cards-with-powers/placeholder_card-rules.json");
        catalog = CardCatalog.Load(data, rules, "cards/cards-with-powers/placeholder_cards.json");
        deck = CardDecksFile.Load(data, catalog, "cards/cards-with-powers/placeholder_card-decks.json").Decks[file.Deck].ListCards();
        opponent = new CardOpponent(catalog, CardOpponentFile.Load(data, catalog, "cards/cards-with-powers/placeholder_card-opponent.json"));

        // What the cards say and look like, and what one sees and hears when something happens.
        CardWords words = CardWords.Load(data, catalog, "cards/cards-with-powers/placeholder_card-words.json");
        looks = new MatchCardLooks(data, catalog, words, "cards/cards-with-powers/placeholder_card-faces.json", tools.Graphics)
        {
            UsualGroup = file.UsualGroup,
            Describe = card => new MatchCardPrint { KindLine = file.Kinds[card.Kind] },
        };
        MatchEffects effects = MatchEffects.Load(data, rules, "cards/cards-with-powers/placeholder_match-effects.json");
        MatchSounds sounds = MatchSounds.Load(data, effects, tools.Mixer);

        // The table does everything else: it shows the match, and turns what the player presses into choices.
        CardTableFile table = CardTableFile.Load(data, catalog, "cards/cards-with-powers/placeholder_card-table.json");
        Table = new CardMatchTable(table, looks, words, effects, sounds, tools.Graphics, tools.StepsPerSecond);

        moveSound = Sound.Load(data, file.MoveSound);
        chooseSound = Sound.Load(data, file.ChooseSound);
        refusedSound = Sound.Load(data, file.RefusedSound);
        BeginMatch();
    }

    public CardMatchTable Table { get; }

    /// <summary>The table says everything itself.</summary>
    public string TopText => "";

    public string HelpText => file.HelpText;

    public void Step(InputState input)
    {
        Table.IsCalm ^= input.WasPressed("card-calm");

        // The table has no button for leaving, so the only wish is another match.
        if (Table.Step(ReadInput(input)) == TableWish.PlayAgain)
        {
            BeginMatch();
        }

        foreach (TableSound sound in Table.Sounds)
        {
            tools.Mixer.PlayEffect(sound == TableSound.Move ? moveSound : sound == TableSound.Refuse ? refusedSound : chooseSound);
        }
    }

    /// <summary>A pause puts a carried card back, so that letting go of the button behind the menu plays nothing.</summary>
    public void Rest()
    {
        Table.Interrupt();
    }

    public void Draw(Frame frame, float blend)
    {
        Table.Draw(frame, blend);
    }

    public void ReportState(GameState state)
    {
        Table.ReportState(state);
    }

    public void Dispose()
    {
        Table.Dispose();
        looks.Dispose();
    }

    private static TableInput ReadInput(InputState input)
    {
        return new TableInput
        {
            MousePosition = input.MousePosition,
            HasMouseMoved = input.HasMouseMoved,
            ScreenSize = input.ScreenSize,
            WasFocusLost = input.WasFocusLost,
            IsPressed = input.WasPressed("press"),
            IsReleased = input.WasReleased("press"),
            IsUsed = input.WasPressed("use"),
            IsMainPressed = input.WasPressed("card-main"),
            IsBackPressed = input.WasPressed("take-back"),
            StepsToNext = (input.WasPressed("card-next") ? 1 : 0) - (input.WasPressed("card-previous") ? 1 : 0),
            StepsRight = (input.WasPressed("move-right") ? 1 : 0) - (input.WasPressed("move-left") ? 1 : 0),
            StepsUp = (input.WasPressed("move-up") ? 1 : 0) - (input.WasPressed("move-down") ? 1 : 0),
        };
    }

    private void BeginMatch()
    {
        CardMatch match = new(catalog, new MatchStart { Deck = deck, OtherDeck = deck, Seed = tools.Random.NextInteger(0, int.MaxValue - 1) });
        Table.Begin(match, opponent.Choose, file.OwnName, file.OtherName);
    }
}
