// 261227_code
// 261227_documentation
using System.Numerics;
using System.Text.Json;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.CallASpade;
using Shvlchck.Games.CallASpade.Dragging;
using Shvlchck.Games.CallASpade.Drawing;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Graphics;

namespace Shvlchck.CallASpade.Tests;

/// <summary>Plays the real game with its real data, without a window, with the actions of its input.json. One person plays both sides here.</summary>
public sealed class CallASpadeGameTests
{
    /// <summary>With this number, nobody can finish a hole with their first card, and the first hand has only digging cards.</summary>
    private const int Seed = 3;

    private static readonly ScreenSize UsualScreen = new(1280, 720);
    private static readonly Vector2 Nowhere = new(900f, 660f);

    [Fact]
    public void BothSidesPlayACardByDraggingItIntoAHole()
    {
        using HeadlessGame<CallASpadeGame> game = Start();
        int card = game.Game.Desk.Duel.GetHand(Side.Near)[1];

        Carry(game, index: 1, hole: 2);
        Assert.Equal((card, 2, true), (game.Game.Desk.CarriedCard, game.Game.Desk.TargetHole, game.Game.Desk.Preview.HasValue));
        Assert.Equal(0, game.Game.Desk.Duel.PlayedCount);
        PlayOutcome preview = game.Game.Desk.Preview!.Value;
        game.Play("wait 1 step");

        Assert.Equal(preview.Holes[2].Dug, game.Game.Desk.Duel.GetHole(2).Dug);
        Assert.Equal((Side.Far, DragEnd.Dropped), (game.Game.Desk.Duel.Turn, game.Game.Desk.LastEnd));
        Assert.Null(game.Game.Desk.CarriedPose);

        Drag(game, index: 0, hole: 0);
        Assert.Equal((Side.Near, 2), (game.Game.Desk.Duel.Turn, game.Game.Desk.Duel.PlayedCount));
    }

    [Fact]
    public void ACardStaysBelowTheMouseWhereItWasGrabbed()
    {
        using HeadlessGame<CallASpadeGame> game = Start();
        Vector2 center = FindCard(game, 1);
        Vector2 grabbed = center + new Vector2(30f, 40f);
        game.Play($"{MoveMouse(grabbed)}\nwait 1 step\nhold grab for 2 steps\n{MoveMouse(new Vector2(700f, 300f))}\nhold grab for 2 steps");

        Vector2 carried = game.Game.Desk.Layout.Camera.WorldToScreen(game.Game.Desk.CarriedPose!.Value.Position, UsualScreen)!.Value;

        Assert.True(Vector2.Distance(carried, new Vector2(670f, 260f)) < 1f, $"The card is at {carried}.");
    }

    [Theory]
    [InlineData("elsewhere", (int)DragEnd.LetGoElsewhere)]
    [InlineData("outside", (int)DragEnd.LeftWindow)]
    [InlineData("pause", (int)DragEnd.Interrupted)]
    [InlineData("focus", (int)DragEnd.Interrupted)]
    [InlineData("back", (int)DragEnd.TakenBack)]
    [InlineData("escape", (int)DragEnd.TakenBack)]
    public void EveryOtherEndBringsTheCardBack(string way, int end)
    {
        using HeadlessGame<CallASpadeGame> game = Start();
        Duel before = Copy(game);
        Carry(game, index: 0, hole: 1);

        game.Play(way switch
        {
            "elsewhere" => $"{MoveMouse(Nowhere)}\nhold grab for 1 step\nwait 1 step",
            "outside" => "move mouse to 640 -5\nhold grab for 1 step",
            "pause" => "hold grab and pause for 1 step\nwait 1 step",
            "focus" => "lose focus\nwait 1 step",
            "back" => "hold grab and back for 1 step",
            _ => "hold grab and back and pause for 1 step",
        });

        Assert.Equal((DragEnd)end, game.Game.Desk.LastEnd);
        Assert.Null(game.Game.Desk.CarriedCard);
        Assert.Null(game.Game.Desk.Preview);
        Assert.True(before.IsSameAs(game.Game.Desk.Duel));
        Assert.Equal(way is "pause" or "focus" ? GameScreen.Paused : GameScreen.Playing, game.Game.Flow.Screen);
    }

    [Fact]
    public void LettingGoInTheStepInWhichTheFocusIsLostDropsNothing()
    {
        using HeadlessGame<CallASpadeGame> game = Start();
        Carry(game, index: 0, hole: 1);

        game.Play("lose focus\nwait 3 steps");
        game.Play("press menu-back\nwait 3 steps");

        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        Assert.Equal(0, game.Game.Desk.Duel.PlayedCount);
    }

    [Fact]
    public void ClickingACardAndThenAHolePlaysIt()
    {
        using HeadlessGame<CallASpadeGame> game = Start();
        game.Play($"{MoveMouse(FindCard(game, 0))}\npress grab\n{MoveMouse(FindHole(game, 3))}\nwait 1 step");
        Assert.True(game.Game.Desk.Preview.HasValue);

        game.Play("press grab");

        Assert.Equal((1, Side.Far), (game.Game.Desk.Duel.PlayedCount, game.Game.Desk.Duel.Turn));
    }

    [Fact]
    public void TheKeysPlayACard()
    {
        using HeadlessGame<CallASpadeGame> game = Start();
        int card = game.Game.Desk.Duel.GetHand(Side.Near)[2];

        game.Play("press next\npress next\npress next\npress choose\npress next\npress choose");

        Assert.Equal([card], game.Game.Desk.Duel.GetPlayed().ToArray().Select(played => (int)played));
        Assert.True(game.Game.Desk.Duel.GetHole(1).Dug > 0);
    }

    /// <summary>A recording keeps the size of its window, so the same shares of the picture must mean the same.</summary>
    [Theory]
    [InlineData(1920, 1080)]
    [InlineData(640, 360)]
    [InlineData(1000, 1000)]
    public void ADragWorksInEveryWindow(int width, int height)
    {
        ScreenSize screen = new(width, height);
        using HeadlessGame<CallASpadeGame> game = Start(screen: screen);

        Drag(game, index: 3, hole: 0, screen);

        Assert.Equal((1, DragEnd.Dropped), (game.Game.Desk.Duel.PlayedCount, game.Game.Desk.LastEnd));
    }

    [Theory]
    [InlineData((int)CardKind.HoneyCake)]
    [InlineData((int)CardKind.Bees)]
    [InlineData((int)CardKind.Hammer)]
    [InlineData((int)CardKind.Spectacles)]
    [InlineData((int)CardKind.Claw)]
    public void AWholeDuelIsPlayedWithTheMouse(int guestCard)
    {
        using TemporaryGameFolder folder = new();
        folder.Replace("guests.json", "\"honeyCake\"", JsonSerializer.Serialize(JsonNamingPolicy.CamelCase.ConvertName(((CardKind)guestCard).ToString())));
        using HeadlessGame<CallASpadeGame> game = Start(folder.Data);
        RandomNumbers choices = new(guestCard);
        int cards = game.Game.Desk.Duel.Setup.Cards.Count;

        for (int count = 0; count < cards && game.Game.Flow.Screen == GameScreen.Playing; count++)
        {
            Duel duel = game.Game.Desk.Duel;
            int[] open = [.. Enumerable.Range(0, Duel.HoleCount).Where(duel.IsOpen)];
            int played = duel.PlayedCount;
            Drag(game, choices.NextInteger(0, duel.GetHand(duel.Turn).Length - 1), choices.Pick(open));

            if (game.Game.Desk.Question is not null)
            {
                game.Play("press choose");
            }

            Assert.Equal(played + 1, duel.PlayedCount);
        }

        Assert.Equal(GameScreen.DuelOver, game.Game.Flow.Screen);
        Assert.Contains($"front: {game.Game.Desk.Duel.GetHoney(Side.Near)}", game.Game.Flow.GetNote());
        Side beginner = game.Game.Desk.Duel.Beginner;

        game.Play("press menu-select");

        Assert.Equal((GameScreen.Playing, 0, beginner.GetOther()), (game.Game.Flow.Screen, game.Game.Desk.Duel.PlayedCount, game.Game.Desk.Duel.Beginner));
    }

    [Fact]
    public void TheClawAsksHowDeepItDigs()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<CallASpadeGame> game = StartWithOnly("claw", folder);

        // Going back brings the card back to the hand.
        foreach (string way in (string[])["press back", $"{MoveMouse(Nowhere)}\npress grab", "lose focus\nwait 1 step\npress menu-back"])
        {
            Drag(game, index: 0, hole: 0);
            Assert.NotNull(game.Game.Desk.Question);
            game.Play(way);
            Assert.Null(game.Game.Desk.Question);
            Assert.Equal((0, GameScreen.Playing), (game.Game.Desk.Duel.PlayedCount, game.Game.Flow.Screen));
        }

        // The mouse and the keys choose a number, and the preview follows.
        Drag(game, index: 0, hole: 0);
        HudLayout hud = new(TestFiles.Game.Hud);
        game.Play($"{MoveMouse(hud.GetDepthCorner(2, 6) + new Vector2(5f))}\nwait 1 step");
        Assert.Equal((3, 3), (game.Game.Desk.Question?.Digs, game.Game.Desk.Preview?.Holes[0].Dug));
        game.Play("press next");
        Assert.Equal(4, game.Game.Desk.Question?.Digs);
        game.Play($"{MoveMouse(hud.GetDepthCorner(1, 6) + new Vector2(5f))}\npress grab");

        Assert.Equal((1, 2), (game.Game.Desk.Duel.PlayedCount, game.Game.Desk.Duel.GetHole(0).Dug));
    }

    [Fact]
    public void AHoleWithBeesRefusesACard()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<CallASpadeGame> game = StartWithOnly("bees", folder);
        Drag(game, index: 0, hole: 1);

        Drag(game, index: 0, hole: 1);
        Assert.Equal((DragEnd.Refused, 1), (game.Game.Desk.LastEnd, game.Game.Desk.Duel.PlayedCount));

        Drag(game, index: 0, hole: 2);
        Assert.Equal(2, game.Game.Desk.Duel.PlayedCount);
    }

    [Fact]
    public void TheWaitingHandCanBeHiddenAndTheSpectaclesShowIt()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<CallASpadeGame> game = StartWithOnly("spectacles", folder);
        Assert.Equal(4, game.Game.Desk.GetOpenHand(Side.Far).Length);

        game.Play("press hide-hand");
        Assert.Equal((4, 0), (game.Game.Desk.GetOpenHand(Side.Near).Length, game.Game.Desk.GetOpenHand(Side.Far).Length));

        Drag(game, index: 0, hole: 0);
        Assert.Equal((Side.Near, 4), (game.Game.Desk.Duel.Turn, game.Game.Desk.GetOpenHand(Side.Far).Length));

        HudButton button = TestFiles.Game.Hud.Buttons.Hide;
        game.Play($"{MoveMouse(new Vector2(button.X + 5f, button.Y + 5f))}\npress grab");
        Assert.False(game.Game.Desk.HidesWaitingHand);
    }

    [Fact]
    public void TheMenuOpensWithItsButtonAndWithEscape()
    {
        using HeadlessGame<CallASpadeGame> game = Start();
        HudButton button = TestFiles.Game.Hud.Buttons.Menu;

        game.Play($"{MoveMouse(new Vector2(button.X + 5f, button.Y + 5f))}\npress grab");
        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);

        game.Play("hold menu-back and pause for 1 step\nwait 1 step");
        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);

        // The key does both of these in input.json.
        game.Play("hold back and pause for 1 step\nwait 1 step");
        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);
    }

    [Fact]
    public void AnotherGuestBeginsANewDuelWithOtherCards()
    {
        using HeadlessGame<CallASpadeGame> game = Start();
        Drag(game, index: 0, hole: 0);

        game.Play("press pause\npress menu-down\npress menu-down\npress menu-select\npress menu-down\npress menu-select");

        Assert.Equal((1, 0), (game.Game.Desk.Guest, game.Game.Desk.Duel.PlayedCount));
        Assert.Contains(new Card(CardKind.Bees), game.Game.Desk.Duel.Setup.Cards);
    }

    [Fact]
    public void TheMenuCanQuitAndShowTheLicenses()
    {
        using HeadlessGame<CallASpadeGame> game = Start();
        game.Play("press pause\npress menu-up\npress menu-up");

        // Without a window nothing opens, but the game must ask for it.
        game.Play("hold menu-select for 1 step");
        Assert.True(game.Game.Flow.AreLicensesRequested);

        game.Play("wait 1 step\npress menu-down\npress menu-select");
        Assert.True(game.IsClosed);
    }

    [Fact]
    public void ADamagedSettingsFileNeverStopsTheGame()
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-settings-");

        try
        {
            File.WriteAllText(Path.Combine(folder.FullName, "settings.json"), "this is not JSON");
            using HeadlessGame<CallASpadeGame> game = Start(playerFiles: PlayerFiles.InFolder(folder.FullName));

            Drag(game, index: 0, hole: 0);

            Assert.Equal(1, game.Game.Desk.Duel.PlayedCount);
            Assert.Contains("\"playerFileProblem\": \"unreadable\"", game.GetState().ToJson());
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public void TheDataCanBeReadAgainWhileTheDuelGoesOn()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<CallASpadeGame> game = Start(folder.Data);
        game.Play("press hide-hand");
        Drag(game, index: 0, hole: 0);
        Duel before = Copy(game);

        folder.Replace("deck.json", "\"heapDepth\": 4", "\"heapDepth\": 5");
        folder.Replace("dragging.json", "\"carryHeight\": 1.5", "\"carryHeight\": 1.9");
        game.Play("press read-data-again");

        Assert.True(before.IsSameAs(game.Game.Desk.Duel));
        Assert.Equal(5, game.Game.Desk.Duel.Setup.Numbers.HeapDepth);
        Assert.Equal(1.9f, game.Game.Desk.Layout.GetPoseAboveHole(0).Position.Y);
        Assert.True(game.Game.Desk.HidesWaitingHand);
        Assert.Equal("The data files were read again.", game.Game.Notice?.Text);

        game.Play("wait 400 steps");
        Assert.Null(game.Game.Notice);
    }

    [Fact]
    public void OtherTreasuresBeginANewDuel()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<CallASpadeGame> game = Start(folder.Data);
        Drag(game, index: 0, hole: 0);

        folder.Replace("treasures.json", "\"depth\": 12, \"worth\": 5", "\"depth\": 12, \"worth\": 6");
        game.Play("press read-data-again");

        Assert.Equal(0, game.Game.Desk.Duel.PlayedCount);
        Assert.StartsWith("The cards or treasures have changed", game.Game.Notice?.Text);
    }

    [Fact]
    public void AMistakeInAFileLeavesEverythingAsItWas()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<CallASpadeGame> game = Start(folder.Data);
        Drag(game, index: 0, hole: 0);

        folder.Replace("deck.json", "\"heaps\": 3", "\"heaps\": -3");
        game.Play("press read-data-again\nwait 600 steps");
        Assert.True(game.Game.Notice?.IsMistake);
        Assert.Contains("heaps", game.Game.Notice?.Text);
        Assert.Equal(1, game.Game.Desk.Duel.PlayedCount);

        folder.Replace("deck.json", "\"heaps\": -3", "\"heaps\": 3");
        game.Play("press read-data-again");
        Assert.False(game.Game.Notice?.IsMistake);
    }

    [Fact]
    public void AnExportedGameDoesNotReadItsDataAgain()
    {
        using HeadlessGame<CallASpadeGame> game = HeadlessGame.Start(start => new CallASpadeGame(start), isExported: true);

        game.Play("press read-data-again");

        Assert.Null(game.Game.Notice);
    }

    [Fact]
    public void TheStateSaysWhatIsOnTheTableAndInBothHands()
    {
        using HeadlessGame<CallASpadeGame> game = Start();
        Carry(game, index: 0, hole: 1);

        using JsonDocument document = JsonDocument.Parse(game.GetState().ToJson());
        JsonElement duel = document.RootElement.GetProperty("duel");

        Assert.Equal(game.Game.Desk.Duel.Seed, duel.GetProperty("seed").GetInt32());
        Assert.Equal(("near", 34, 12), (duel.GetProperty("turn").GetString(), duel.GetProperty("deckCount").GetInt32(), duel.GetProperty("treasuresToCome").GetInt32()));
        Assert.Equal("Pick 6, Shovel 5, Shovel 6, Hoe 5", duel.GetProperty("nearHand").GetString());
        Assert.Equal(11, duel.GetProperty("holes")[1].GetProperty("depth").GetInt32());
        Assert.Equal(("Pick 6", "1"), (duel.GetProperty("drag").GetProperty("carried").GetString(), duel.GetProperty("drag").GetProperty("hole").GetString()));
    }

    [Fact]
    public void EveryScreenCanBeDrawn()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");
        using TemporaryGameFolder folder = new();

        try
        {
            folder.Replace("guests.json", "\"honeyCake\", \"count\": 3", "\"claw\", \"count\": 20");
            using HeadlessGame<CallASpadeGame> game = HeadlessGame.Start(
                start => new CallASpadeGame(start), Seed, canTakeScreenshots: true, data: folder.Data);
            game.Play("press play-both-sides");
            List<Image> pictures = [game.TakeScreenshot()];
            Carry(game, index: 0, hole: 1);
            pictures.Add(game.TakeScreenshot());
            game.Play("wait 1 step");
            pictures.Add(game.TakeScreenshot());
            game.Play("press choose\npress hide-hand");
            pictures.Add(game.TakeScreenshot());
            folder.Replace("deck.json", "\"copies\": 2", "\"copies\": -1");
            game.Play("press read-data-again");
            pictures.Add(game.TakeScreenshot());
            game.Play("press pause");
            pictures.Add(game.TakeScreenshot());

            Assert.All(pictures.Zip(pictures.Skip(1)), pair => AssertDiffer(pair.First, pair.Second));
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
        }
    }

    private static HeadlessGame<CallASpadeGame> Start(GameData? data = null, PlayerFiles? playerFiles = null, ScreenSize? screen = null)
    {
        HeadlessGame<CallASpadeGame> game = HeadlessGame.Start(
            start => new CallASpadeGame(start), Seed, screenSize: screen, data: data, playerFiles: playerFiles);
        game.Play("press play-both-sides");
        return game;
    }

    /// <summary>Starts a game in which nearly every card is the same, and chooses a number with which both hands have one at the left.</summary>
    private static HeadlessGame<CallASpadeGame> StartWithOnly(string guestCard, TemporaryGameFolder folder)
    {
        folder.Replace("guests.json", "\"honeyCake\", \"count\": 3", $"\"{guestCard}\", \"count\": 20");
        folder.Replace("deck.json", "\"copies\": 2", "\"copies\": 1");
        folder.Replace("deck.json", "\"highestNumber\": 6", "\"highestNumber\": 2");
        folder.Replace("deck.json", "\"heaps\": 3", "\"heaps\": 0");

        for (int seed = 0; seed < 100; seed++)
        {
            HeadlessGame<CallASpadeGame> game = HeadlessGame.Start(start => new CallASpadeGame(start), seed, data: folder.Data);
            game.Play("press play-both-sides");
            Duel duel = game.Game.Desk.Duel;

            if (duel.Setup.Cards[duel.GetHand(Side.Near)[0]].Tool == Tool.None && duel.Setup.Cards[duel.GetHand(Side.Far)[0]].Tool == Tool.None)
            {
                return game;
            }

            game.Dispose();
        }

        throw new InvalidOperationException("No number gives such hands.");
    }

    private static Duel Copy(HeadlessGame<CallASpadeGame> game)
    {
        return Rules.TestDuels.Copy(game.Game.Desk.Duel);
    }

    /// <summary>Picks a card of whoever plays up, and holds it above a hole.</summary>
    private static void Carry(HeadlessGame<CallASpadeGame> game, int index, int hole, ScreenSize? screen = null)
    {
        game.Play(
            $"""
            {MoveMouse(FindCard(game, index, screen))}
            wait 1 step
            hold grab for 1 step
            {MoveMouse(FindHole(game, hole, screen))}
            hold grab for 2 steps
            """);
    }

    private static void Drag(HeadlessGame<CallASpadeGame> game, int index, int hole, ScreenSize? screen = null)
    {
        Carry(game, index, hole, screen);
        game.Play("wait 1 step");
    }

    private static Vector2 FindCard(HeadlessGame<CallASpadeGame> game, int index, ScreenSize? screen = null)
    {
        DuelDesk desk = game.Game.Desk;
        Vector3 place = desk.Layout.GetHandPose(desk.Duel.Turn, index, desk.Duel.GetHand(desk.Duel.Turn).Length).Position;
        return FindOnScreen(desk.Layout, place, screen);
    }

    private static Vector2 FindHole(HeadlessGame<CallASpadeGame> game, int hole, ScreenSize? screen = null)
    {
        return FindOnScreen(game.Game.Desk.Layout, game.Game.Desk.Layout.GetHoleCenter(hole), screen);
    }

    private static Vector2 FindOnScreen(TableLayout layout, Vector3 place, ScreenSize? screen)
    {
        return layout.Camera.WorldToScreen(place, screen ?? UsualScreen) ?? throw new InvalidOperationException("The place is behind the camera.");
    }

    private static string MoveMouse(Vector2 place)
    {
        return FormattableString.Invariant($"move mouse to {(int)place.X} {(int)place.Y}");
    }

    internal static void AssertDiffer(Image first, Image second)
    {
        IEnumerable<(int X, int Y)> everyFourthPixel =
            from y in Enumerable.Range(0, first.Height / 4)
            from x in Enumerable.Range(0, first.Width / 4)
            select (x * 4, y * 4);
        Assert.Contains(everyFourthPixel, pixel => first.GetPixel(pixel.X, pixel.Y) != second.GetPixel(pixel.X, pixel.Y));
    }
}
