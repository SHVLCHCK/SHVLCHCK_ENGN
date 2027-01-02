// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;
using Shvlchck.CardMatches.Tests;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Graphics.Tests;

namespace Shvlchck.CardMatchViews.Tests;

/// <summary>Which effects begin, and for whom.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class MatchEffectChoiceTests(GraphicsCard graphicsCard) : IDisposable
{
    private const string UseForCardsThatEnter = """[{ "effect": "ring", "at": "card" }]""";
    private readonly TestEffects files = new();
    private readonly TestMatch game = new();

    public void Dispose()
    {
        files.Dispose();
    }

    [Theory]
    [InlineData("", "wolf", 0, 1)]
    [InlineData(""" "side": "own", """, "wolf", 0, 1)]
    [InlineData(""" "side": "own", """, "wolf", 1, 0)]
    [InlineData(""" "side": "other", """, "wolf", 1, 1)]
    [InlineData(""" "side": "nobody", """, "wolf", 1, 0)]
    [InlineData(""" "kinds": ["captain"], """, "wolf", 0, 0)]
    [InlineData(""" "kinds": ["captain"], """, "queen", 0, 1)]
    [InlineData(""" "grades": ["rare"], """, "wolf", 0, 0)]
    [InlineData(""" "grades": ["rare"], """, "giant", 0, 1)]
    [InlineData(""" "tokens": true, """, "wolf", 0, 0)]
    [InlineData(""" "tokens": false, """, "wolf", 0, 1)]
    [InlineData(""" "least": 1, """, "wolf", 0, 0)]
    [InlineData(""" "most": 1, """, "wolf", 0, 1)]
    [InlineData(""" "calm": true, """, "wolf", 0, 0)]
    [InlineData(""" "calm": false, """, "wolf", 0, 1)]
    public void AnEffectBeginsOnlyWhenItsConditionsFit(string condition, string card, int side, int expected)
    {
        MatchEffects effects = files.Load(UseForCardsThatEnter, $$"""[{ {{condition}} "effect": "ring", "at": "card" }]""");
        using TestShow shown = new(game.Match, effects, graphicsCard.Device);
        game.PutOnTable(side, card);
        shown.StepUntil(() => shown.Show.Events.Count > 0);

        Assert.Equal(MatchEventKind.CardEntered, shown.Show.Events[0].Kind);
        Assert.Equal(expected, shown.Show.EffectCount);
    }

    [Fact]
    public void TokensHaveEffectsOfTheirOwn()
    {
        MatchEffects effects = files.Load(
            "\"tokenMade\": { \"seconds\": 0.2, \"shows\": [{", "\"tokenMade\": { \"seconds\": 0.2, \"shows\": [{ \"effect\": \"word\", \"at\": \"card\", \"tokens\": true }, {");
        using TestShow shown = new(game.Match, effects, graphicsCard.Device);
        _ = game.Match.Table.MakeToken(game.Match.Catalog.Find("sprout")!, 0);
        shown.StepUntil(() => shown.Show.Events.Any(happened => happened.Kind == MatchEventKind.TokenMade));

        Assert.Equal(2, shown.Show.EffectCount);
    }

    [Fact]
    public void AnEffectCanWaitAWhile()
    {
        MatchEffects effects = files.Load(UseForCardsThatEnter, """[{ "effect": "ring", "at": "card", "wait": 0.5 }]""");
        using TestShow shown = new(game.Match, effects, graphicsCard.Device);
        game.PutOnTable(0, "wolf");

        Assert.InRange(shown.StepUntil(() => shown.Show.EffectCount > 0), 29, 32);
    }

    [Fact]
    public void EachShardThatIsUsedOrReadyAgainHasAnEffect()
    {
        game.PutShards(0, "wolf", 2);
        game.PutShards(0, "bear", 2);
        int wolf = game.PutInHand(0, "wolf");
        using TestShow shown = new(game.Match, files.Load(UseForCardsThatEnter, "[]"), graphicsCard.Device);
        game.Do(MatchChoice.Play(wolf));
        Assert.Equal(2, CountMostEffects(shown));

        game.PassARound();
        Assert.Equal(2, CountMostEffects(shown));
    }

    [Fact]
    public void AKeywordSaysItsNameWhereItWorks()
    {
        int wolf = game.PutOnTable(0, "wolf");
        int monk = game.PutOnTable(1, "monk");
        using TestShow shown = new(game.Match, files.Load(), graphicsCard.Device);
        game.Fight(wolf, monk);
        shown.StepUntil(() => shown.Show.Events.Any(happened => happened.Kind == MatchEventKind.DamageStopped));

        MatchEvent stopped = shown.Show.Events.First(happened => happened.Kind == MatchEventKind.DamageStopped);
        MatchEffectWords words = new(files.Load());
        Assert.Equal("Ward", words.Write(MatchEffectWord.Keyword, stopped));
    }

    [Fact]
    public void ACardThatGetsAKeywordSaysItsName()
    {
        MatchEffects effects = files.Load("\"cardDamaged\": {", "\"keywordGiven\": { \"shows\": [{ \"effect\": \"word\", \"at\": \"card\", \"says\": \"keyword\" }] }, \"cardDamaged\": {");
        int wolf = game.PutOnTable(0, "wolf");
        using TestShow shown = new(game.Match, effects, graphicsCard.Device);

        game.Match.Table.GiveKeyword(wolf, CardKeyword.Flies, isForThisTurn: true);
        shown.StepUntil(() => shown.Show.HasEffects);

        MatchEvent given = Assert.Single(shown.Show.Events);
        Assert.Equal("Wings", new MatchEffectWords(effects).Write(MatchEffectWord.Keyword, given));
    }

    /// <summary>The text in the file of the effect is there instead.</summary>
    [Fact]
    public void WhereNoKeywordWorksThereIsNoName()
    {
        MatchEffects effects = files.Load(UseForCardsThatEnter, """[{ "effect": "word", "at": "card", "says": "keyword" }]""");
        using TestShow shown = new(game.Match, effects, graphicsCard.Device);
        game.PutOnTable(0, "wolf");

        shown.StepUntil(() => shown.Show.HasEffects);

        Assert.Null(new MatchEffectWords(effects).Write(MatchEffectWord.Keyword, shown.Show.Events[0]));
    }

    [Fact]
    public void WordsSayHowMuchItWas()
    {
        MatchEffectWords words = new(files.Load());
        MatchEvent happened = new() { Kind = MatchEventKind.NumbersChanged, Amount = 2, HealthAmount = -1 };

        Assert.Equal("2", words.Write(MatchEffectWord.Amount, happened));
        Assert.Equal("-2", words.Write(MatchEffectWord.Loss, happened));
        Assert.Equal("+2", words.Write(MatchEffectWord.Gain, happened));
        Assert.Equal("+2/-1", words.Write(MatchEffectWord.Numbers, happened));
        Assert.Same(words.Write(MatchEffectWord.Numbers, happened), words.Write(MatchEffectWord.Numbers, happened));
    }

    [Fact]
    public void AnEffectCanBeLookedAtWithoutAnEvent()
    {
        int wolf = game.PutOnTable(0, "wolf");
        using TestShow shown = new(game.Match, files.Load(), graphicsCard.Device);
        shown.Show.ShowEffect("burn", "ash", wolf);
        Assert.Equal(1, shown.Show.EffectCount);
        Assert.True(shown.Show.IsHidden(wolf));

        int fast = shown.StepUntil(() => !shown.Show.IsShowing);
        shown.Show.ShowEffect("burn", "oak", wolf);
        Assert.True(shown.StepUntil(() => !shown.Show.IsShowing) > fast);
        Assert.False(shown.Show.IsHidden(wolf));
    }

    /// <summary>Only the beginning of an effect may make some, which is rare. Steps and pictures come all the time.</summary>
    [Fact]
    public void StepsAndPicturesMakeNoGarbage()
    {
        int[] cards = [game.PutOnTable(0, "bear"), game.PutOnTable(1, "wall")];
        using TestShow shown = new(game.Match, files.Load(), graphicsCard.Device);
        Frame frame = new(graphicsCard.Device);
        Camera camera = new() { ViewHeight = 20f };
        long least = long.MaxValue;

        for (int attempt = 0; attempt < 6; attempt++)
        {
            foreach (int card in cards)
            {
                shown.Show.ShowEffect("burn", "oak", card);
                shown.Show.ShowEffect("ring", "ash", card);
            }

            // The first picture draws the cards that burn.
            Show();
            long before = GC.GetAllocatedBytesForCurrentThread();

            for (int step = 0; step < 90; step++)
            {
                Show();
            }

            least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        Assert.Equal(0, least);

        void Show()
        {
            shown.Show.Step();
            frame.Begin(blend: 0.5f, new ScreenSize(640, 360));
            frame.UseCamera(camera);
            shown.Show.Draw(frame, 0.5f, cardLayer: 1, effectLayer: 2);
        }
    }

    /// <summary>A tail of light goes on by itself, so somebody has to end it when it arrives.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnEffectWithoutAnEndEndsWhenItArrives(bool isHurried)
    {
        MatchEffects effects = files.Load(UseForCardsThatEnter, """[{ "effect": "tail", "at": "deck", "to": "card", "flySeconds": 0.3 }]""");
        using TestShow shown = new(game.Match, effects, graphicsCard.Device);
        game.PutOnTable(0, "wolf");
        shown.StepUntil(() => shown.Show.EffectCount > 0);

        if (isHurried)
        {
            shown.Show.Finish();
        }

        Assert.InRange(shown.StepUntil(() => !shown.Show.HasEffects), 0, 60);
    }

    [Fact]
    public void AnEffectWithoutAnEndCanBeLookedAt()
    {
        int card = game.PutOnTable(0, "wolf");
        using TestShow shown = new(game.Match, files.Load(), graphicsCard.Device);

        shown.Show.ShowEffect("tail", group: null, card);
        shown.Show.Step();

        Assert.True(shown.Show.HasEffects);
        Assert.InRange(shown.StepUntil(() => !shown.Show.HasEffects), 1, 120);
    }

    [Fact]
    public void WordsNeedAFont()
    {
        using TestShow shown = new(game.Match, files.Load(), graphicsCard.Device);

        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
            () => new MatchShow(shown.Shown, shown.Movement, TestShow.Size, files.Load(), shown, graphicsCard.Device, wordFont: null, TestShow.StepsPerSecond));
        Assert.Contains("\"Word\"", exception.Message, StringComparison.Ordinal);
    }

    private static int CountMostEffects(TestShow shown)
    {
        int most = 0;
        shown.StepUntil(() =>
        {
            most = Math.Max(most, shown.Show.EffectCount);
            return !shown.Show.IsShowing && !shown.Show.HasEffects;
        });
        return most;
    }
}
