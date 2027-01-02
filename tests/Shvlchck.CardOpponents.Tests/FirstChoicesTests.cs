// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;
using Shvlchck.CardMatches.Tests;

namespace Shvlchck.CardOpponents.Tests;

/// <summary>Which first hands the opponent keeps, and which cards it gives up as shards.</summary>
public sealed class FirstChoicesTests
{
    [Theory]
    [InlineData("mouse mouse bear giant giant", MatchChoiceKind.KeepHand)]
    [InlineData("mouse bear bear giant giant", MatchChoiceKind.PutHandBack)]
    [InlineData("mouse mouse giant giant giant", MatchChoiceKind.PutHandBack)]
    [InlineData("mouse fog fog fog bear", MatchChoiceKind.PutHandBack)]
    public void AGoodHandHasCheapCardsAndNotTooManyExpensiveOnes(string cards, MatchChoiceKind expected)
    {
        Assert.Equal(expected, AskWithFirstHand(TestGames.Forest, cards).Choose().Kind);
    }

    [Fact]
    public void ItPutsAHandBackOnlyAsOftenAsTheRulesAllow()
    {
        (CardMatch match, Func<MatchChoice> choose) = AskWithFirstHand(TestGames.Forest, "giant giant giant bear bear");

        Assert.Equal(MatchChoiceKind.PutHandBack, choose().Kind);
        match.Do(MatchChoice.PutHandBack());
        Assert.Equal(1, match.Chooser);
    }

    [Fact]
    public void WhenCardsCostNothingEveryHandIsGood()
    {
        Assert.Equal(MatchChoiceKind.KeepHand, AskWithFirstHand(OpponentGames.WithoutShards, "giant giant fog fog fog").Choose().Kind);
    }

    [Fact]
    public void TheFileSaysWhatIsCheap()
    {
        CardOpponentFile numbers = new() { FirstHand = new FirstHandNumbers { CheapCost = 6, ExpensiveCost = 7 } };
        Assert.Equal(MatchChoiceKind.KeepHand, AskWithFirstHand(TestGames.Forest, "giant giant giant giant giant", numbers).Choose().Kind);
    }

    /// <summary>A card that it could play now stays. So does one without a group, which helps no other card. Of two that are equal, the older one goes.</summary>
    [Theory]
    [InlineData("giant mouse", "giant")]
    [InlineData("turtle boar", "boar")]
    [InlineData("queen boar", "boar")]
    public void ItPutsDownTheCardThatItMissesTheLeast(string hand, string expected)
    {
        TestMatch game = new();
        int[] cards = [.. hand.Split(' ').Select(name => game.PutInHand(0, name))];

        Assert.Equal(MatchChoice.PutShard(cards[Array.IndexOf(hand.Split(' '), expected)]), OpponentTest.Ask(game));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(-3, false)]
    public void AKindCanBeWorthMoreOrLess(double points, bool putsDownBoar)
    {
        TestMatch game = new();
        int queen = game.PutInHand(0, "queen");
        int boar = game.PutInHand(0, "boar");
        Dictionary<string, double> kinds = new() { ["captain"] = points };

        Assert.Equal(
            MatchChoice.PutShard(putsDownBoar ? boar : queen),
            OpponentTest.Ask(game, new CardOpponentFile { Shards = new ShardNumbers { Cards = new ShardCardNumbers { Kinds = kinds } } }));
    }

    [Theory]
    [InlineData(4, 1, true)]
    [InlineData(5, 2, false)]
    [InlineData(5, 3, true)]
    [InlineData(7, 6, false)]
    [InlineData(7, 7, true)]
    public void WithManyShardsItWantsMoreOnlyWhenTheHandIsFull(int shards, int cardsInHand, bool expected)
    {
        TestMatch game = new(TestCards.Creature("one") + "," + TestCards.Creature("two") + "," + TestCards.Creature("three"));
        game.PutShards(0, "mouse", 3);
        game.PutShards(0, "wolf", 3);
        game.PutShards(0, "wall", 3);
        TakeAwayShards(game, 9 - shards);

        foreach (string name in new[] { "one", "one", "one", "two", "two", "two", "three" }.Take(cardsInHand))
        {
            _ = game.PutInHand(0, name);
        }

        Assert.Equal(expected, OpponentTest.Ask(game).Kind == MatchChoiceKind.PutShard);
    }

    /// <summary>The label is a word that only the game knows, such as how rare a card is.</summary>
    [Fact]
    public void ALabelOfTheGameCanMakeACardWorthKeeping()
    {
        TestMatch game = new();
        int first = game.PutInHand(0, "wolf");
        int second = game.PutInHand(0, "snake");
        MatchView view = game.Match.CreateView(0);
        CardOpponentFile numbers = new()
        {
            Shards = new ShardNumbers { Cards = new ShardCardNumbers { Labels = new Dictionary<string, double> { ["rare"] = 3 } } },
        };

        Assert.Equal(MatchChoice.PutShard(first), new CardOpponent(view.Catalog).Choose(view));
        Assert.Equal(
            MatchChoice.PutShard(second),
            new CardOpponent(view.Catalog, numbers, card => card.Name == "wolf" ? "rare" : null).Choose(view));
    }

    private static void TakeAwayShards(TestMatch game, int count)
    {
        foreach (int shard in game.State.Table.GetCards(game.Match.Places.GetShards(0))[..count].ToArray())
        {
            game.State.Table.Move(shard, game.Match.Places.GetDeck(0));
        }
    }

    private static (CardMatch Match, Func<MatchChoice> Choose) AskWithFirstHand(CardCatalog catalog, string cards, CardOpponentFile? numbers = null)
    {
        string[] hand = cards.Split(' ');
        string[] deck = [.. Enumerable.Repeat(TestGames.AllCards, 3).SelectMany(names => names).Take(35), .. hand];
        CardMatch match = new(catalog, new MatchStart { Deck = deck, OtherDeck = deck, Seed = 1, FirstSide = 0, AreDecksInOrder = true });
        CardOpponent opponent = new(catalog, numbers);
        Assert.Equal(
            hand.Order(), match.State.Table.GetCards(match.Places.GetHand(0)).ToArray().Select(card => match.State.GetPrinted(card).Name).Order());
        return (match, () => opponent.Choose(match.CreateView(0)));
    }
}
