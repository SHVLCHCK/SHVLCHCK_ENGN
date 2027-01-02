// 270102_code
// 270102_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.CardMatches;
using Shvlchck.CardOpponents;
using Shvlchck.CardTables;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Cards.CardsWithPowers;

namespace Shvlchck.Spaces.Tests.Cards;

/// <summary>Plays the card match of the space Cards as a person does, with its real data.</summary>
public sealed class CardsWithPowersTests
{
    private const string Name = "cards/cards-with-powers";

    private static readonly MatchChoiceKind[] KindsInEachMatch =
        [MatchChoiceKind.KeepHand, MatchChoiceKind.PutShard, MatchChoiceKind.Play, MatchChoiceKind.Attack, MatchChoiceKind.EndTurn];

    /// <summary>A whole match, and the beginning of the next one. A gamepad has the same actions as the keys.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AWholeMatchIsPlayedByHand(bool usesMouse)
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        CardMatchTable table = game.Get<CardMatchSpace>().Table;
        CardTablePlayer hand = new(table, new CardOpponent(table.View.Catalog).Choose, Press, () => game.Play("wait 1 step"));
        hand.PlayToTheEnd();

        Assert.Matches("^You have (won!|lost[.])", table.Message);
        Assert.Superset(KindsInEachMatch.ToHashSet(), hand.Done.Keys.ToHashSet());
        game.AssertPlayed("sounds/placeholder_menu-select.wav");
        game.AssertPlayed("sounds/placeholder_sword.wav");

        Press(new TableSpot(TableButtonNames.PlayAgain));
        Assert.False(table.View.IsOver);
        hand.WaitForTurn();
        Assert.Equal("Keep these cards, or put them back once.", table.Message);

        void Press(TableSpot spot)
        {
            if (usesMouse)
            {
                PointWithMouse(game, table, spot);
                game.Play("press press\nwait 1 step");
            }
            else
            {
                game.PlayUntil("press card-next", () => table.Pointed == spot, mostTimes: 100);
                game.Play("press use");
            }
        }
    }

    [Fact]
    public void ThereAreTwelveCardsAndFourKeywords()
    {
        CardMatch match = BeginMatch(seed: 1);

        Assert.Equal(12, match.Catalog.Cards.Count(card => !card.IsToken));
        Assert.Equal(4, match.Catalog.Rules.Keywords!.Count);
    }

    /// <summary>A match that only one side can win would be no example of a game. Both sides have the same deck.</summary>
    [Fact]
    public void TheComputerFinishesEveryMatchAndBothSidesWin()
    {
        using GameData data = GameData.OpenFolder(Path.Combine(SpaceGames.Source, "data"));
        int[] won = new int[2];

        for (int seed = 0; seed < 30; seed++)
        {
            CardMatch match = BeginMatch(seed);
            CardOpponent opponent = new CardOpponent(match.Catalog, CardOpponentFile.Load(data, match.Catalog, "cards/cards-with-powers/placeholder_card-opponent.json"));
            MatchView[] views = [match.CreateView(0), match.CreateView(1)];

            while (!match.IsOver)
            {
                match.Do(opponent.Choose(views[match.Chooser]));
            }

            won[views[0].GetLife(0) > 0 ? 0 : 1]++;
        }

        Assert.All(won, times => Assert.InRange(times, 6, 24));
    }

    [Fact]
    public void CalmCardsStandStillUnderTheMouse()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        CardMatchTable table = game.Get<CardMatchSpace>().Table;
        game.Play("press card-calm");
        Assert.True(table.IsCalm);
        game.Play("press card-calm");
        Assert.False(table.IsCalm);
    }

    private static CardMatch BeginMatch(int seed)
    {
        using GameData data = GameData.OpenFolder(Path.Combine(SpaceGames.Source, "data"));
        CardRulesFile rules = CardRulesFile.Load(data, "cards/cards-with-powers/placeholder_card-rules.json");
        CardCatalog catalog = CardCatalog.Load(data, rules, "cards/cards-with-powers/placeholder_cards.json");
        IReadOnlyList<string> deck = CardDecksFile.Load(data, catalog, "cards/cards-with-powers/placeholder_card-decks.json").Decks["two-of-each"].ListCards();
        return new CardMatch(catalog, new MatchStart { Deck = deck, OtherDeck = deck, Seed = seed });
    }

    /// <summary>Moves the mouse to where a card is not covered by another one.</summary>
    private static void PointWithMouse(HeadlessGame<SpacesGame> game, CardMatchTable table, TableSpot spot)
    {
        Vector2 middle = table.FindOnScreen(spot);

        foreach (int aside in Enumerable.Range(0, 15).SelectMany(number => new[] { -4 * number, 4 * number }))
        {
            game.Play(string.Create(CultureInfo.InvariantCulture, $"move mouse to {middle.X + aside} {middle.Y}\nwait 1 step"));

            if (table.Pointed == spot)
            {
                return;
            }
        }

        Assert.Fail($"Nothing of {spot} can be reached with the mouse. The table says: {table.Message}");
    }
}
