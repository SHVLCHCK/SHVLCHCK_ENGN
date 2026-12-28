// 261227_code
// 261227_documentation
using System.Text.Json;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.CallASpade;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Graphics;

namespace Shvlchck.CallASpade.Tests.Opponent;

/// <summary>Plays the real game against the computer, without a window, with the actions of its input.json.</summary>
[Collection(GraphicsCardTests.CollectionName)]
public sealed class ComputerGameTests
{
    private const int Seed = 3;

    /// <summary>More steps than the computer needs for one card, however long it thinks.</summary>
    private const int MostStepsForACard = 1000;

    [Theory]
    [InlineData("easy", 1)]
    [InlineData("normal", 2)]
    [InlineData("hard", 3)]
    public void AWholeGameIsPlayedAgainstTheComputerWithTheKeys(string level, int seed)
    {
        using TemporaryGameFolder folder = new();
        folder.Replace("planning.json", "\"level\": \"normal\"", $"\"level\": \"{level}\"");
        folder.Replace("planning.json", "\"thinkSeconds\": 0.9, \"showSeconds\": 1.3, \"nextSeconds\": 0.6", "\"thinkSeconds\": 0, \"showSeconds\": 0.1, \"nextSeconds\": 0.1");
        using HeadlessGame<CallASpadeGame> game = HeadlessGame.Start(start => new CallASpadeGame(start), seed, data: folder.Data);
        TestMatches.BeginFreeGame(game);
        RandomNumbers choices = new(seed);
        Assert.Equal(level, game.Game.Desk.Level.ToString().ToLowerInvariant());

        while (game.Game.Flow.Screen == GameScreen.Playing)
        {
            if (game.Game.Desk.Duel.Turn == Side.Near)
            {
                PlayACardWithTheKeys(game, choices);
            }
            else
            {
                WaitUntil(game, desk => !desk.IsComputersTurn);
            }
        }

        Duel duel = game.Game.Desk.Duel;
        Assert.True(duel.IsOver);
        Assert.Equal(duel.Winner == Side.Near ? "You won" : "The baker won", game.Game.Flow.Menu?.Screen.Heading);

        // The computer begins the next one, and plays without waiting for the player.
        game.Play("press menu-select");
        Assert.True(game.Game.Desk.IsComputersTurn);
        WaitUntil(game, desk => desk.Duel.PlayedCount > 0);
    }

    [Fact]
    public void TheComputerThinksThenShowsItsCardAndThenPlaysIt()
    {
        using HeadlessGame<CallASpadeGame> game = StartWithComputersTurn();
        DuelDesk desk = game.Game.Desk;
        int[] hand = Hand(desk, Side.Far);
        Assert.True(desk.IsComputerThinking);
        Assert.Null(desk.CarriedCard);

        // It never plays at once, also when it has calculated everything.
        game.Play($"wait {(int)(TestFiles.Game.Planning.Pace.ThinkSeconds * 120f) - 20} steps");
        Assert.True(desk.IsComputerThinking);

        WaitUntil(game, shown => shown.CarriedCard is not null);
        int card = desk.CarriedCard!.Value;
        int hole = desk.TargetHole!.Value;
        PlayOutcome preview = desk.Preview!.Value;
        Assert.Contains(card, hand);
        Assert.Equal((1, false), (desk.Duel.PlayedCount, desk.IsComputerThinking));
        Assert.Equal(desk.Layout.GetPoseAboveHole(hole), desk.CarriedPose);
        Assert.Equal((3, 0), (desk.CountCardsInHand(Side.Far), desk.GetOpenHand(Side.Far).Length));

        WaitUntil(game, played => played.Duel.PlayedCount == 2);
        Assert.Equal(card, desk.Duel.GetPlayed()[^1]);
        Assert.Equal(preview.Holes[hole].EmptiesHole ? 0 : preview.Holes[hole].Dug, desk.Duel.GetHole(hole).Dug);
        Assert.StartsWith("The baker", desk.News);
    }

    [Fact]
    public void ThePlayerCannotTouchAnythingInTheTurnOfTheComputer()
    {
        using HeadlessGame<CallASpadeGame> game = StartWithComputersTurn();
        Duel before = Rules.TestDuels.Copy(game.Game.Desk.Duel);

        game.Play("press next\npress next\npress choose\npress choose\npress choose\npress hide-hand");

        Assert.Null(game.Game.Desk.Drag.Pointed);
        Assert.Null(game.Game.Desk.Drag.Carried);
        Assert.False(game.Game.Desk.CanGoBack);
        Assert.False(game.Game.Desk.HidesWaitingHand);
        Assert.True(before.IsSameAs(game.Game.Desk.Duel));
    }

    [Fact]
    public void TheHandOfTheComputerIsHiddenButTheSpectaclesShowIt()
    {
        using TemporaryGameFolder folder = new();
        PutInManySpectacles(folder);
        using HeadlessGame<CallASpadeGame> game = HeadlessGame.Start(start => new CallASpadeGame(start), Seed, data: folder.Data);
        TestMatches.BeginFreeGame(game);
        DuelDesk desk = game.Game.Desk;
        Assert.Equal((4, 0), (desk.GetOpenHand(Side.Near).Length, desk.GetOpenHand(Side.Far).Length));
        int spectacles = Hand(desk, Side.Near).First(card => desk.Duel.Setup.Cards[card].Kind == CardKind.Spectacles);

        while (desk.Drag.Pointed != spectacles)
        {
            game.Play("press next");
        }

        game.Play("press choose\npress choose");

        Assert.Equal((Side.Near, true), (desk.Duel.Turn, desk.Duel.MustPlayOnceMore));
        Assert.Equal(Hand(desk, Side.Far), desk.GetOpenHand(Side.Far).ToArray().Select(card => (int)card));
    }

    [Fact]
    public void AfterItsSpectaclesTheComputerPlansAgain()
    {
        using TemporaryGameFolder folder = new();
        PutInManySpectacles(folder);
        using HeadlessGame<CallASpadeGame> game = StartWithComputersTurn(folder.Data);
        DuelDesk desk = game.Game.Desk;

        // With so many spectacles, it plays some sooner or later.
        for (int turn = 0; turn < 20 && !WasShown(); turn++)
        {
            WaitUntil(game, next => !next.IsComputersTurn || WasShown());

            if (!desk.IsComputersTurn)
            {
                PlayACardWithTheKeys(game, new RandomNumbers(turn));
            }
        }

        Assert.True(WasShown());
        Assert.True(desk.IsComputerThinking);

        bool WasShown()
        {
            return desk.IsComputersTurn && desk.Duel.IsOtherHandSeen;
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PausingStopsTheComputerAndChangesNothing(bool isCardShown)
    {
        using HeadlessGame<CallASpadeGame> undisturbed = StartWithComputersTurn();
        using HeadlessGame<CallASpadeGame> paused = StartWithComputersTurn();
        DuelDesk desk = paused.Game.Desk;
        WaitUntil(paused, shown => shown.CarriedCard is not null == isCardShown);
        int? card = desk.CarriedCard;

        paused.Play("press pause\nwait 600 steps");
        Assert.Equal((GameScreen.Paused, 1, card), (paused.Game.Flow.Screen, desk.Duel.PlayedCount, desk.CarriedCard));
        Assert.Equal(isCardShown, desk.CarriedPose is not null);
        paused.Play("press menu-back");

        WaitUntil(undisturbed, next => !next.IsComputersTurn);
        WaitUntil(paused, next => !next.IsComputersTurn);
        Assert.True(undisturbed.Game.Desk.Duel.IsSameAs(desk.Duel));
    }

    [Fact]
    public void ReadingTheDataAgainLeadsToTheSameTurn()
    {
        using HeadlessGame<CallASpadeGame> undisturbed = StartWithComputersTurn();
        using HeadlessGame<CallASpadeGame> game = StartWithComputersTurn();
        game.Play("press show-plans\nwait 150 steps\npress read-data-again");
        Assert.Equal((true, true, true), (game.Game.Desk.IsComputersTurn, game.Game.Desk.IsComputerThinking, game.Game.Desk.ArePlansShown));

        WaitUntil(undisturbed, next => !next.IsComputersTurn);
        WaitUntil(game, next => !next.IsComputersTurn);

        Assert.True(undisturbed.Game.Desk.Duel.IsSameAs(game.Game.Desk.Duel));
    }

    [Fact]
    public void AKeyLetsOnePersonPlayBothSidesAndTheComputerComesBack()
    {
        using HeadlessGame<CallASpadeGame> game = StartWithComputersTurn();
        DuelDesk desk = game.Game.Desk;
        WaitUntil(game, shown => shown.CarriedCard is not null);

        game.Play("press play-both-sides\nwait 600 steps");
        Assert.Equal((1, false, null), (desk.Duel.PlayedCount, desk.IsComputersTurn, desk.CarriedCard));
        Assert.Equal(4, desk.GetOpenHand(Side.Far).Length);

        game.Play("press next\npress play-both-sides");
        Assert.True(desk.IsComputerThinking);
        Assert.Null(desk.Drag.Carried);
        WaitUntil(game, next => next.Duel.PlayedCount == 2);
    }

    [Fact]
    public void AnExportedGameHasNoKeysForDevelopment()
    {
        using HeadlessGame<CallASpadeGame> game = HeadlessGame.Start(start => new CallASpadeGame(start), isExported: true);
        TestMatches.BeginFreeGame(game);

        game.Play("press play-both-sides\npress show-plans");

        Assert.Equal((true, false), (game.Game.Desk.IsComputerPlaying, game.Game.Desk.ArePlansShown));
    }

    [Fact]
    public void AnotherLevelCountsFromTheNextPlanOnAndStaysForTheNextGame()
    {
        using HeadlessGame<CallASpadeGame> game = HeadlessGame.Start(start => new CallASpadeGame(start), Seed);
        TestMatches.BeginFreeGame(game);

        game.Play("press pause\npress menu-down\npress menu-down\npress menu-down\npress menu-down\npress menu-down\npress menu-select\npress menu-back");
        Assert.Equal(ComputerLevel.Hard, game.Game.Desk.Level);
        PlayACardWithTheKeys(game, new RandomNumbers(1));
        WaitUntil(game, desk => !desk.IsComputersTurn);
        Assert.All(game.Game.Desk.Computer.Explanation, plan => Assert.NotEmpty(plan.Answers));

        game.Play("press pause\npress menu-down\npress menu-select");
        Assert.Equal((0, ComputerLevel.Hard), (game.Game.Desk.Duel.PlayedCount, game.Game.Desk.Level));
    }

    [Fact]
    public void TheStateExplainsThePlansOfTheComputer()
    {
        using TemporaryGameFolder folder = new();
        folder.Replace("planning.json", "\"level\": \"normal\"", "\"level\": \"hard\"");
        using HeadlessGame<CallASpadeGame> game = StartWithComputersTurn(folder.Data);
        WaitUntil(game, desk => desk.CarriedCard is not null);

        using JsonDocument document = JsonDocument.Parse(game.GetState().ToJson());
        JsonElement computer = document.RootElement.GetProperty("duel").GetProperty("computer");
        JsonElement plans = computer.GetProperty("bestPlans");

        Assert.Equal((true, "hard", false), (computer.GetProperty("isPlaying").GetBoolean(), computer.GetProperty("level").GetString(), computer.GetProperty("isThinking").GetBoolean()));
        Assert.Equal(3, plans.GetArrayLength());
        Assert.Single(plans.EnumerateArray(), plan => plan.GetProperty("isChosen").GetBoolean());
        Assert.All(plans.EnumerateArray(), plan =>
        {
            Assert.Contains("in hole", plan.GetProperty("cards").GetString());
            Assert.InRange(plan.GetProperty("guessesWithIt").GetInt32(), 1, 10);
            Assert.NotNull(plan.GetProperty("usualAnswer").GetString());
        });
    }

    /// <summary>The guesses would mean nothing if they came from the number that says where the real cards are.</summary>
    [Fact]
    public void TheNumberOfTheComputerIsNeverTheNumberOfADeck()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            using HeadlessGame<CallASpadeGame> game = HeadlessGame.Start(start => new CallASpadeGame(start), seed);
            TestMatches.BeginFreeGame(game);

            Assert.InRange(game.Game.Desk.Duel.Seed, 1, 999_999);
            Assert.InRange(game.Game.Desk.Computer.Seed, 1_000_000, 1_999_998);
        }
    }

    [Fact]
    public void TheTurnOfTheComputerCanBeDrawn()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");

        try
        {
            using TemporaryGameFolder folder = new();
            folder.Replace("planning.json", "\"level\": \"normal\"", "\"level\": \"hard\"");
            using HeadlessGame<CallASpadeGame> game = HeadlessGame.Start(
                start => new CallASpadeGame(start), Seed, canTakeScreenshots: true, data: folder.Data);
            TestMatches.BeginFreeGame(game);
            List<Image> pictures = [];
            Look();
            PlayACardWithTheKeys(game, new RandomNumbers(1));
            Look();
            WaitUntil(game, desk => desk.CarriedCard is not null);
            Look();
            WaitUntil(game, desk => !desk.IsComputersTurn);
            Look();
            game.Play("press show-plans");
            Look();
            game.Play("press pause");
            Look();

            Assert.All(pictures.Zip(pictures.Skip(1)), pair => CallASpadeGameTests.AssertDiffer(pair.First, pair.Second));

            void Look()
            {
                pictures.Add(game.TakeScreenshot());
            }
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
        }
    }

    private static HeadlessGame<CallASpadeGame> StartWithComputersTurn(GameData? data = null)
    {
        HeadlessGame<CallASpadeGame> game = HeadlessGame.Start(start => new CallASpadeGame(start), Seed, data: data);
        TestMatches.BeginFreeGame(game);

        // Somebody may have to play more than one card.
        for (int count = 0; !game.Game.Desk.IsComputersTurn; count++)
        {
            Assert.True(count < 4);
            PlayACardWithTheKeys(game, new RandomNumbers(Seed));
        }

        return game;
    }

    /// <summary>Makes a deck in which nearly every second card is a pair of spectacles.</summary>
    private static void PutInManySpectacles(TemporaryGameFolder folder)
    {
        folder.ClearLesson();
        folder.Replace("guests.json", "\"honeyCake\", \"count\": 3", "\"spectacles\", \"count\": 20");
        folder.Replace("deck.json", "\"copies\": 2", "\"copies\": 1");
    }

    private static void PlayACardWithTheKeys(HeadlessGame<CallASpadeGame> game, RandomNumbers choices)
    {
        int played = game.Game.Desk.Duel.PlayedCount;
        string way = string.Concat(Enumerable.Repeat("press next\n", choices.NextInteger(1, 4)));
        string where = string.Concat(Enumerable.Repeat("press next\n", choices.NextInteger(0, 3)));
        game.Play($"{way}press choose\n{where}press choose");

        if (game.Game.Desk.Question is not null)
        {
            game.Play("press choose");
        }

        Assert.Equal(played + 1, game.Game.Desk.Duel.PlayedCount);
    }

    private static void WaitUntil(HeadlessGame<CallASpadeGame> game, Func<DuelDesk, bool> isReady)
    {
        for (int step = 0; !isReady(game.Game.Desk); step++)
        {
            Assert.True(step < MostStepsForACard * 4, "The computer does not play.");
            game.Play("wait 1 step");
        }
    }

    private static int[] Hand(DuelDesk desk, Side side)
    {
        return [.. desk.Duel.GetHand(side).ToArray().Select(card => (int)card)];
    }
}
