// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CardMatches.Tests;

public sealed class RandomMatchTests
{
    private const int Matches = 300;

    [Fact]
    public void NoRuleIsBrokenInManyRandomMatches()
    {
        Dictionary<MatchEnd, int> ends = [];
        HashSet<MatchEventKind> happened = [];
        int choices = 0;

        for (int number = 0; number < Matches; number++)
        {
            CardMatch match = RandomMatches.Begin(number);
            RandomNumbers random = new(number);

            while (!match.IsOver)
            {
                if (random.NextBool(0.1f))
                {
                    Assert.All(match.ListChoices(), choice => Assert.Equal(MatchRefusal.None, match.Check(choice)));
                }

                match.Do(RandomMatches.Choose(match, random));
                choices++;
                CheckEverything(match, hasPowers: number % 2 == 1);
            }

            ends[match.End] = ends.GetValueOrDefault(match.End) + 1;
            happened.UnionWith(match.Events.Select(written => written.Event.Kind));
        }

        // These matches are worth something only when everything happens in them.
        Assert.True(choices > 10000, $"Only {choices} choices.");
        Assert.True(ends.GetValueOrDefault(MatchEnd.NoLife) > 50 && ends.GetValueOrDefault(MatchEnd.EmptyDeck) > 2, string.Join(", ", ends));
        Assert.Empty(Enum.GetValues<MatchEventKind>().Except(happened).Except([MatchEventKind.CardFoundTooMany, MatchEventKind.AbilitiesStopped]));
    }

    [Fact]
    public void EverythingThatIsOfferedCanBeDone()
    {
        for (int number = 0; number < 20; number++)
        {
            CardMatch match = RandomMatches.Begin(number);
            CardMatch copy = match.CreateCopy(1);
            RandomNumbers random = new(number);

            while (!match.IsOver)
            {
                foreach (MatchChoice choice in match.ListChoices())
                {
                    copy.CopyFrom(match);
                    copy.Do(choice);
                    CheckEverything(copy, hasPowers: number % 2 == 1);
                }

                match.Do(RandomMatches.Choose(match, random));
            }
        }
    }

    [Fact]
    public void TheSameChoicesGiveTheSameMatchAgain()
    {
        for (int number = 0; number < 40; number++)
        {
            CardMatch match = RandomMatches.Begin(number);
            RandomNumbers random = new(number);

            while (!match.IsOver)
            {
                match.Do(RandomMatches.Choose(match, random));
            }

            SavedMatch saved = match.Save();
            CardMatch again = CardMatch.Continue(RandomMatches.GetCatalog(number), saved);

            Assert.Equal(match.Events, again.Events);
            Assert.Equal(TestText.DescribeAll(match), TestText.DescribeAll(again));
            Assert.Equal(saved.Choices, again.Save().Choices);
        }
    }

    [Fact]
    public void ACopyGoesTheSameWayAndLeavesTheMatchAlone()
    {
        for (int number = 0; number < 40; number++)
        {
            CardMatch match = RandomMatches.Begin(number);
            RandomNumbers random = new(number);
            PlaySome(match, random, 25);
            CardMatch copy = match.CreateCopy(1);
            string before = TestText.DescribeAll(match);
            Assert.Equal(before, TestText.DescribeAll(copy));
            List<MatchChoice> choices = [];

            // After the first hands, only abilities ask chance, and the copy has its own. Without them it has to go the same way.
            for (int count = 0; count < 30 && !copy.IsOver && copy.Phase != MatchPhase.FirstHand; count++)
            {
                choices.Add(RandomMatches.Choose(copy, random));
                copy.Do(choices[^1]);
            }

            Assert.Equal(before, TestText.DescribeAll(match));

            if (!match.Catalog.Cards.Any(card => card.Abilities.Count > 0))
            {
                choices.ForEach(match.Do);
                Assert.Equal(TestText.DescribeAll(copy), TestText.DescribeAll(match));
            }
        }
    }

    [Fact]
    public void CopyingAndGuessingMakeNoGarbage()
    {
        CardMatch match = RandomMatches.Begin(1);
        RandomNumbers random = new(1);
        PlaySome(match, random, 40);
        CardMatch copy = match.CreateCopy(1);
        MatchView view = match.CreateView(0);
        GarbageCheck.AssertMakesNone(() => copy.CopyFrom(match));
        GarbageCheck.AssertMakesNone(() => copy.FillWithGuess(view, random));
    }

    [Fact]
    public void PlayingInACopyMakesNoGarbage()
    {
        TestMatch game = new();
        int[] attackers = [game.PutOnTable(0, "bear"), game.PutOnTable(0, "juggler")];
        int[] blockers = [game.PutOnTable(1, "wolf"), game.PutOnTable(1, "turtle")];
        game.PutShards(0, "mouse", 2);
        MatchChoice[] choices =
        [
            MatchChoice.Play(game.PutInHand(0, "wolf")),
            MatchChoice.PutShard(game.PutInHand(0, "giant")),
            MatchChoice.Attack(attackers),
            MatchChoice.Block(new MatchBlock(blockers[0], attackers[0]), new MatchBlock(blockers[1], attackers[0])),
            MatchChoice.EndTurn(),
        ];
        CardMatch copy = game.Match.CreateCopy(1);
        GarbageCheck.AssertMakesNone(() =>
        {
            copy.CopyFrom(game.Match);

            foreach (MatchChoice choice in choices)
            {
                copy.Do(choice);
            }
        });
        Assert.Equal(16, copy.State.Sides[1].Life);
    }

    /// <summary>A whole card game of 274 cards has these forms, so each of them has to be there, and has to work in a match.</summary>
    [Fact]
    public void EveryFormOfAWholeGameCanBeSaidAndPlayed()
    {
        HashSet<string> begun = [];

        for (int number = 0; number < 150; number++)
        {
            CardMatch match = RandomMatches.Begin(number, TestGames.Lines);
            RandomNumbers random = new(number);
            PlaySome(match, random, 5000);
            Assert.True(match.IsOver);
            CheckEverything(match, hasPowers: true);
            begun.UnionWith(match.Events.Select(it => it.Event).Where(it => it.Kind == MatchEventKind.AbilityBegan).Select(it => it.Printed!.Name));
        }

        string[] lines = [.. TestGames.Lines.Cards.Where(card => card.PreparedAbilities.Any(ability => !ability.IsLasting)).Select(card => card.Name)];
        Assert.Empty(lines.Except(begun));
    }

    /// <summary>With what lasts, abilities that wait and choose, a token that comes, and cards that are played with a target.</summary>
    [Fact]
    public void AbilitiesInACopyMakeNoGarbage()
    {
        TestMatch game = new(
            TestCards.Creature("chief", TestCards.Always("""{ "do": "strengthen", "attack": 1, "forEach": "allies", "target": "otherAllies" }"""))
            + "," + TestCards.Creature("ghost", TestCards.When("dies", """{ "do": "makeTokens", "token": "sprout" }""") + "," + TestCards.When("turnEnds", TestCards.Damage(1, "chosenEnemyOrPlayer")))
            + "," + TestCards.Creature("archer", TestCards.Use("\"exhausts\": true", TestCards.Damage(1, "chosenCard")))
            + "," + TestCards.Trick("quake", TestCards.Damage(1, "allOthers") + """, { "do": "draw", "amount": 2, "forEach": "allies" }, { "do": "findInDeck" }""")
            + "," + TestCards.Trick("axe", TestCards.Do("destroy", "chosenCard")));
        _ = game.PutOnTable(0, "chief");
        int ghost = game.PutOnTable(0, "ghost");
        _ = game.PutOnTable(1, "ghost");
        int archer = game.PutOnTable(0, "archer");
        int bear = game.PutOnTable(1, "bear");
        int quake = game.PutInHand(0, "quake");
        int axe = game.PutInHand(0, "axe");
        MatchChoice[] choices =
        [
            MatchChoice.UseAbility(archer, 0, MatchTarget.OfCard(bear)),
            MatchChoice.Play(quake),
            MatchChoice.Play(axe, MatchTarget.OfCard(ghost)),
            MatchChoice.EndTurn(),
        ];
        CardMatch copy = game.Match.CreateCopy(1);
        GarbageCheck.AssertMakesNone(() =>
        {
            copy.CopyFrom(game.Match);

            foreach (MatchChoice choice in choices)
            {
                copy.Do(choice);
            }
        });
        Assert.Contains(copy.State.Table.GetCards(copy.Places.GetRow(0, "creature")).ToArray(), card => copy.State.GetPrinted(card).IsToken);
    }

    private static void PlaySome(CardMatch match, RandomNumbers random, int count)
    {
        for (int done = 0; done < count && !match.IsOver; done++)
        {
            match.Do(RandomMatches.Choose(match, random));
        }
    }

    private static void CheckEverything(CardMatch match, bool hasPowers)
    {
        MatchState state = match.State;
        CardRulesFile rules = match.Catalog.Rules;
        bool[] isFound = new bool[state.Cards.Length];

        for (int place = 0; place < state.Places.All.Count; place++)
        {
            foreach (int card in state.Table.GetCards(place))
            {
                Assert.False(isFound[card], $"Card {card} is there twice.");
                Assert.Equal(place, state.Table.FindPlace(card));
                isFound[card] = true;
            }
        }

        Assert.DoesNotContain(false, isFound);
        Assert.Equal(match.IsOver, match.End != MatchEnd.None);
        Assert.InRange(match.Turn, 0, rules.Turns.LastTurn!.Value);

        for (int side = 0; side < 2; side++)
        {
            CheckSide(match, side, hasPowers);
        }

        foreach (int attacker in state.Attackers)
        {
            Assert.True(match.IsOver || state.FindSide(attacker) == state.ActiveSide && state.IsFighter(attacker));
        }
    }

    private static void CheckSide(CardMatch match, int side, bool hasPowers)
    {
        MatchState state = match.State;
        MatchPlaces places = match.Places;
        Assert.InRange(state.Table.Count(places.GetHand(side)), 0, 10);
        Assert.InRange(state.Table.Count(places.GetShards(side)), 0, 10);
        Assert.InRange(state.Table.Count(places.GetRow(side, "creature")), 0, 7);
        Assert.InRange(state.Table.Count(places.GetRow(side, "tool")), 0, 4);
        Assert.InRange(state.Table.Count(places.GetRow(side, "place")), 0, 1);
        int[] creatures = state.Table.GetCards(places.GetRow(side, "creature")).ToArray();
        Assert.True(hasPowers || creatures.Count(card => state.GetPrinted(card).Kind == "captain") <= 1);
        Assert.True(match.IsOver || state.Sides[side].Life > 0);
        Assert.True(match.IsOver || creatures.All(card => state.GetHealthLeft(card) > 0));

        foreach (int place in new[] { places.GetHand(side), places.GetShards(side), places.GetGraveyard(side), places.GetDeck(side) })
        {
            foreach (int card in state.Table.GetCards(place))
            {
                Assert.Equal(side, state.Cards[card].Home);
                Assert.False(state.GetPrinted(card).IsToken || state.Cards[card].Is(CardMarks.IsCopy));
                Assert.Equal(CardMarks.None, state.Cards[card].Marks & ~CardMarks.IsSpent);
            }
        }
    }
}
