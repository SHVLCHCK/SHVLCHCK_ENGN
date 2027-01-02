// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardMatches;
using Shvlchck.CardMatches.Tests;
using Shvlchck.CardViews;
using Shvlchck.Core;
using Shvlchck.Graphics.Tests;

namespace Shvlchck.CardMatchViews.Tests;

/// <summary>The order in which a match is shown, and what the cards do meanwhile.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class MatchShowTests(GraphicsCard graphicsCard) : IDisposable
{
    private readonly TestEffects files = new();
    private readonly TestMatch game = new(
        string.Join(
            ", ",
            TestCards.Trick("gust", TestCards.Do("returnToHand", "chosenEnemy")),
            TestCards.Trick("storm", TestCards.Do("destroy", "allEnemies")),
            TestCards.Trick("trick", TestCards.Heal(1))));

    public void Dispose()
    {
        files.Dispose();
    }

    [Fact]
    public void ACardRushesAtItsTargetBeforeItsDamageIsSeen()
    {
        int bear = game.PutOnTable(0, "bear");
        using TestShow shown = Begin();
        game.Fight(bear);
        Assert.True(shown.Show.IsShowing);
        shown.StepUntil(() => shown.Show.Events.Any(happened => happened.Kind == MatchEventKind.Attacked));

        Assert.Equal(20, shown.Show.View.GetLife(1));
        float nearest = float.MaxValue;
        int steps = shown.StepUntil(() =>
        {
            nearest = MathF.Min(nearest, Vector3.Distance(FindCard(shown, bear), shown.FindPlayer(1)));
            return shown.Show.View.GetLife(1) < 20;
        });

        Assert.InRange(steps, 20, 40);
        Assert.InRange(nearest, 0f, 1.5f);
        shown.StepUntilQuiet();
        Assert.Equal(shown.Movement.Find(bear)!.Pose, shown.Show.Arrange(bear, shown.Movement.Find(bear)!.Pose, 1f));
    }

    [Fact]
    public void BothHitsOfAClashAreSeenAtTheSameMoment()
    {
        int bear = game.PutOnTable(0, "bear");
        int giant = game.PutOnTable(1, "giant");
        using TestShow shown = Begin();
        game.Fight(bear, giant);

        shown.StepUntil(() => GetDamage(shown, giant) > 0);
        Assert.True(GetDamage(shown, bear) > 0);
        Assert.Equal(game.Match.Places.GetRow(0, "creature"), shown.Show.View.GetCard(bear)!.Value.Place);
    }

    [Fact]
    public void SeveralAttackersRushOneAfterTheOther()
    {
        int bear = game.PutOnTable(0, "bear");
        int wolf = game.PutOnTable(0, "wolf");
        using TestShow shown = Begin();
        game.Fight([bear, wolf]);

        shown.StepUntil(() => shown.Show.View.GetLife(1) < 20);
        Assert.Contains(shown.Show.View.GetLife(1), new[] { 16, 18 });
        Assert.InRange(shown.StepUntil(() => shown.Show.View.GetLife(1) == 14), 10, 60);
    }

    /// <summary>A second strike, and armor that stops a part, have hits of their own.</summary>
    [Theory]
    [InlineData("juggler", "turtle")]
    [InlineData("fencer", "troll")]
    [InlineData("bat", "monk")]
    [InlineData("snake", "giant")]
    [InlineData("boar", "mouse")]
    public void KeywordsDoNotStopAFightFromEnding(string attacker, string blocker)
    {
        int first = game.PutOnTable(0, attacker);
        int second = game.PutOnTable(1, blocker);
        using TestShow shown = Begin();
        game.Do(MatchChoice.Attack(first));

        if (game.Match.Phase == MatchPhase.Block && game.Match.Check(MatchChoice.Block(new MatchBlock(second, first))) == MatchRefusal.None)
        {
            game.Do(MatchChoice.Block(new MatchBlock(second, first)));
        }

        shown.StepUntilQuiet();
        AssertIsAsTheMatch(shown);
    }

    [Fact]
    public void ABlockerStandsInTheWayUntilTheFightIsOver()
    {
        int bear = game.PutOnTable(0, "bear");
        int wall = game.PutOnTable(1, "wall");
        using TestShow shown = Begin();
        float before = Vector3.Distance(FindCard(shown, wall), FindCard(shown, bear));
        game.Fight(bear, wall);
        shown.StepUntil(() => shown.Show.Events.Any(happened => happened.Kind == MatchEventKind.Blocked));

        float nearest = before;
        shown.StepUntil(() =>
        {
            nearest = MathF.Min(nearest, Vector3.Distance(FindCard(shown, wall), FindCard(shown, bear)));
            return GetDamage(shown, wall) > 0;
        });

        Assert.True(nearest < before / 2f, $"It was {before}, and {nearest} at the nearest.");
        shown.StepUntilQuiet();
        Assert.Equal(before, Vector3.Distance(FindCard(shown, wall), FindCard(shown, bear)), 0.3f);
    }

    [Fact]
    public void ACardThatBurnsIsSeenInItsPlaceUntilItIsGone()
    {
        int wolf = game.PutOnTable(1, "wolf");
        using TestShow shown = Begin();
        game.Play(0, "storm");
        Assert.False(shown.Show.IsHidden(wolf));
        shown.StepUntil(() => shown.Show.IsHidden(wolf));

        // Its picture burns while the card itself is in the graveyard at once, without a flight that nobody should see.
        shown.StepUntil(() => shown.Movement.Find(wolf)!.Place == game.Match.Places.GetGraveyard(1));
        Assert.False(shown.Movement.Find(wolf)!.IsFlying);
        shown.StepUntilQuiet();
        Assert.False(shown.Show.IsHidden(wolf));
    }

    /// <summary>Three that are destroyed by the same card burn almost together.</summary>
    [Fact]
    public void SeveralEventsOfTheSameKindComeQuickly()
    {
        int[] wolves = [game.PutOnTable(1, "wolf"), game.PutOnTable(1, "wolf"), game.PutOnTable(1, "wolf")];
        using TestShow shown = Begin();
        game.Play(0, "storm");
        shown.StepUntil(() => wolves.Any(shown.Show.IsHidden));

        Assert.InRange(shown.StepUntil(() => wolves.All(shown.Show.IsHidden)), 6, 20);
    }

    [Fact]
    public void ATokenThatLeavesVanishesAndFliesNowhere()
    {
        int token = game.Match.Table.MakeToken(game.Match.Catalog.Find("sprout")!, 1)!.Value;
        using TestShow shown = Begin();
        game.Play(0, "gust", MatchTarget.OfCard(token));
        shown.StepUntil(() => shown.Movement.Find(token)!.Place == game.Match.Places.Outside);

        Assert.False(shown.Movement.Find(token)!.IsFlying);
        shown.StepUntilQuiet();
    }

    [Fact]
    public void ACardThatGoesBackToTheHandFlies()
    {
        int wolf = game.PutOnTable(1, "wolf");
        using TestShow shown = Begin();
        game.Play(0, "gust", MatchTarget.OfCard(wolf));
        shown.StepUntil(() => shown.Movement.FromBelow.Any(card => card.IsFlying && card.Place == game.Match.Places.GetHand(1)));

        Assert.False(shown.Show.IsHidden(wolf));
        shown.StepUntilQuiet();
        AssertIsAsTheMatch(shown);
    }

    /// <summary>However much happens, the picture comes to the same end as one without effects, and that does not take long.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WholeMatchesEndAsTheyAreAndNothingStaysBehind(bool isCalm)
    {
        MatchEffects effects = files.Load();

        for (int number = 0; number < 6; number++)
        {
            CardMatch match = RandomMatches.Begin(number);
            using TestShow shown = new(match, effects, graphicsCard.Device);
            shown.Show.IsCalm = isCalm;
            RandomNumbers random = new(number);

            while (!match.IsOver && match.Turn < 30)
            {
                match.Do(RandomMatches.Choose(match, random));

                if (random.NextBool(0.3f))
                {
                    // In the middle of it the player does not want to wait.
                    shown.Show.Step();
                    shown.Show.Finish();
                    Assert.False(shown.Show.IsShowing);
                    AssertIsAsTheMatch(shown);
                }
                else if (random.NextBool(0.5f))
                {
                    shown.StepUntilQuiet();
                    AssertIsAsTheMatch(shown);
                }
            }

            shown.StepUntilQuiet();
            AssertIsAsTheMatch(shown);
            shown.StepUntil(() => !shown.Show.HasEffects);
        }
    }

    [Fact]
    public void EveryEventIsGivenOnceAndInItsOrder()
    {
        CardMatch match = RandomMatches.Begin(3);
        using TestShow shown = new(match, files.Load(), graphicsCard.Device);
        MatchView view = match.CreateView(side: 0);
        RandomNumbers random = new(3);
        List<MatchEvent> seen = [];
        int before = view.EventCount;

        for (int choice = 0; choice < 60 && !match.IsOver; choice++)
        {
            match.Do(RandomMatches.Choose(match, random));
            shown.Show.Step();

            if (random.NextBool())
            {
                shown.Show.Finish();
            }

            seen.AddRange(shown.Show.Events);
            shown.Show.ClearEvents();
        }

        shown.Show.Finish();
        seen.AddRange(shown.Show.Events);
        Assert.Equal(Enumerable.Range(before, view.EventCount - before).Select(view.GetEvent), seen);
    }

    [Fact]
    public void ALongTurnIsShownFaster()
    {
        int slow = Measure(files.Load("\"hurryFrom\": 30", "\"hurryFrom\": 1000"));
        int fast = Measure(files.Load("\"hurryFrom\": 30", "\"hurryFrom\": 2"));
        Assert.True(fast < slow * 0.8f, $"It took {fast} and {slow} steps.");

        int Measure(MatchEffects effects)
        {
            CardMatch match = RandomMatches.Begin(1);
            using TestShow shown = new(match, effects, graphicsCard.Device);
            RandomNumbers random = new(1);

            for (int choice = 0; choice < 80 && !match.IsOver; choice++)
            {
                match.Do(RandomMatches.Choose(match, random));
            }

            return shown.StepUntilQuiet();
        }
    }

    [Fact]
    public void TheGameCanLetTheNextThingWait()
    {
        int bear = game.PutOnTable(0, "bear");
        using TestShow shown = Begin();
        game.Fight(bear);
        shown.Show.Hold(1f);

        Assert.InRange(shown.StepUntil(() => shown.Show.Events.Count > 0), 58, 62);
    }

    private TestShow Begin()
    {
        return new TestShow(game.Match, files.Load(), graphicsCard.Device);
    }

    private static Vector3 FindCard(TestShow shown, int card)
    {
        return shown.Show.Arrange(card, shown.Movement.Find(card)!.Pose, 1f).Position;
    }

    private static int GetDamage(TestShow shown, int card)
    {
        return shown.Show.View.GetCard(card) is MatchCard known ? known.Damage : 0;
    }

    /// <summary>The table looks as if it had been filled just now: the same cards in the same places, and none is hidden by an effect.</summary>
    private static void AssertIsAsTheMatch(TestShow shown)
    {
        MatchView view = shown.Match.CreateView(side: 0);
        CardMovement still = TestShow.CreateMovement(view);

        for (int place = 0; place < view.Places.All.Count; place++)
        {
            Assert.Equal(view.Cards.GetCards(place).ToArray(), shown.Show.View.Cards.GetCards(place).ToArray());
            Assert.Equal(still.GetCards(place).Select(card => card.Card), shown.Movement.GetCards(place).Select(card => card.Card));

            foreach ((ShownCard card, ShownCard expected) in shown.Movement.GetCards(place).Zip(still.GetCards(place)))
            {
                Assert.InRange(Vector3.Distance(card.Pose.Position, expected.Pose.Position), 0f, 0.02f);
                Assert.False(card.Card is int number && shown.Show.IsHidden(number));
            }
        }

        Assert.Equal((view.GetLife(0), view.GetLife(1)), (shown.Show.View.GetLife(0), shown.Show.View.GetLife(1)));
    }
}
