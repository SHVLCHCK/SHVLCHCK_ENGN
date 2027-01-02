// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;
using Shvlchck.CardMatches.Tests;
using Shvlchck.Core;

namespace Shvlchck.CardOpponents.Tests;

/// <summary>The opponent in whole matches, with every building block of cards and with very different rules.</summary>
public sealed class WholeMatchTests
{
    private static readonly Dictionary<string, CardCatalog> Games = new()
    {
        ["forest"] = TestGames.Forest,
        ["every block"] = TestGames.Wild,
        ["every form of ability"] = TestGames.Lines,
        ["no shards"] = OpponentGames.WithoutShards,
        ["shards of any group"] = TestGames.Change(rules => rules with { Shards = new ShardRules { InEachTurn = 2, Most = 8 } }),
        ["nobody loses with an empty deck"] = TestGames.Change(rules => rules with { Deck = rules.Deck with { WhenEmpty = EmptyDeck.DrawsNothing } }),
        ["many first hands"] = TestGames.Change(rules => rules with { Hand = rules.Hand with { TimesPutBack = 5, Most = null } }),
        ["little life"] = TestGames.Change(rules => rules with { Life = 1 }),
    };

    public static TheoryData<string> Names => [.. Games.Keys];

    /// <summary>The match itself refuses a choice that is not allowed, and an opponent that never ended its turn would never end the match.</summary>
    [Theory]
    [MemberData(nameof(Names))]
    public void TwoOpponentsAlwaysFinishAMatch(string game)
    {
        CardOpponent opponent = new(Games[game]);

        for (int number = 0; number < 40; number++)
        {
            CardMatch match = RandomMatches.Begin(number, Games[game]);
            Play(match, opponent, opponent);
            Assert.True(match.IsOver);
        }
    }

    [Fact]
    public void AGameWithoutFightsAndShardsIsPlayedToo()
    {
        CardOpponent opponent = new(TestGames.Crowns);
        string[] deck = [.. Enumerable.Repeat(new[] { "gold-crown", "iron-crown", "whisper" }, 4).SelectMany(cards => cards)];
        CardMatch match = new(TestGames.Crowns, new MatchStart { Deck = deck, OtherDeck = deck, Seed = 1 });
        HashSet<MatchChoiceKind> chosen = Play(match, opponent, opponent);

        Assert.Equal([MatchChoiceKind.Play, MatchChoiceKind.EndTurn], chosen.Order());
    }

    /// <summary>Somebody who does strange things leads the opponent into situations to which it would never come by itself.</summary>
    [Fact]
    public void ItAlsoFinishesMatchesAgainstSomebodyWhoChoosesByChance()
    {
        CardOpponent opponent = new(TestGames.Wild);
        int won = 0;
        const int Matches = 60;

        for (int number = 0; number < Matches; number++)
        {
            CardMatch match = RandomMatches.Begin(number, TestGames.Wild);
            RandomNumbers random = new(number);

            while (!match.IsOver)
            {
                match.Do(match.Chooser == 0 ? opponent.Choose(match.CreateView(0)) : RandomMatches.Choose(match, random));
            }

            won += match.Winner == 0 ? 1 : 0;
        }

        Assert.InRange(won, Matches * 9 / 10, Matches);
    }

    [Fact]
    public void TheSameSituationAlwaysLeadsToTheSameChoice()
    {
        CardMatch[] matches = [RandomMatches.Begin(7, TestGames.Wild), RandomMatches.Begin(7, TestGames.Wild)];
        CardOpponent[] opponents = [new(TestGames.Wild), new(TestGames.Wild)];

        while (!matches[0].IsOver)
        {
            MatchChoice[] choices = [.. matches.Zip(opponents, (match, opponent) => opponent.Choose(match.CreateView(match.Chooser)))];
            Assert.Equal(choices[0], choices[1]);
            matches[0].Do(choices[0]);
            matches[1].Do(choices[1]);
        }
    }

    /// <summary>
    /// A guess has the same as the match everywhere where the side can see, and something else where it cannot. So the same choice in both proves
    /// that nothing hidden matters.
    /// </summary>
    [Fact]
    public void WhatIsHiddenNeverChangesAChoice()
    {
        CardOpponent opponent = new(TestGames.Wild);
        int asked = 0;

        for (int number = 0; number < 12; number++)
        {
            CardMatch match = RandomMatches.Begin(number, TestGames.Wild);

            while (!match.IsOver)
            {
                MatchView view = match.CreateView(match.Chooser);
                MatchChoice choice = opponent.Choose(view);
                Assert.Equal(choice, opponent.Choose(view.CreateGuess(asked).CreateView(view.Side)));
                match.Do(choice);
                asked++;
            }
        }

        Assert.InRange(asked, 500, int.MaxValue);
    }

    [Fact]
    public void ItChoosesOnlyForTheSideForWhichTheMatchWaits()
    {
        CardMatch match = RandomMatches.Begin(1, TestGames.Forest);
        CardOpponent opponent = new(TestGames.Forest);

        _ = Assert.Throws<InvalidOperationException>(() => opponent.Choose(match.CreateView(1 - match.Chooser)));
        _ = Assert.Throws<InvalidOperationException>(() => opponent.Choose(match.CreateView(side: null)));
        _ = Assert.Throws<ArgumentException>(() => new CardOpponent(TestGames.Wild).Choose(match.CreateView(match.Chooser)));
    }

    private static HashSet<MatchChoiceKind> Play(CardMatch match, params CardOpponent[] opponents)
    {
        HashSet<MatchChoiceKind> chosen = [];

        for (int choices = 0; !match.IsOver; choices++)
        {
            Assert.InRange(choices, 0, 5000);
            MatchChoice choice = opponents[match.Chooser].Choose(match.CreateView(match.Chooser));
            match.Do(choice);
            _ = chosen.Add(choice.Kind);
        }

        return chosen;
    }
}
