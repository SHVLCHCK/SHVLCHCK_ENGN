// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.DeepSett.Tests.Saving;
using Shvlchck.Engine;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Games.DeepSett.Saving;
using Shvlchck.Games.DeepSett.Talking;
using Shvlchck.Games.DeepSett.Walking;
using Shvlchck.Graphics;

namespace Shvlchck.DeepSett.Tests.Talking;

/// <summary>Plays the whole game without a window, and talks. "1" is the beekeeper with the long conversation, and "2" the baker with the short one.</summary>
public sealed class TalkInGameTests : IDisposable
{
    private const string WalkToTheBaker = "hold move-right for 60 steps\nwait 10 steps";
    private const string ReadOn = "press use\npress use";

    private readonly TemporaryDataFolder folder = new();
    private readonly PlayerFiles player = PlayerFiles.InMemory();

    public TalkInGameTests()
    {
        folder.DrawTwoAreas(["##########", "#1S..2...#", "#.A.....E#", "##########"], ["F.........", "E..A.....S"]);
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void AVillagerSaysSomethingNewAfterwards()
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play(WalkToTheBaker);
        Assert.Equal("baker", game.Game.Run.CanTalkTo?.Mark);
        Assert.False(IsTalking(game));

        game.Play("press use\npress use");
        Assert.Contains("\"text\": \"Hello.\"", Report(game), StringComparison.Ordinal);
        game.Play("press use");
        Assert.False(IsTalking(game));

        game.Play("wait 5 steps\npress use\npress use");
        Assert.Contains("\"text\": \"Hello again.\"", Report(game), StringComparison.Ordinal);
    }

    /// <summary>The button that ends a conversation must not begin it again.</summary>
    [Theory]
    [InlineData("use")]
    [InlineData("menu-select")]
    public void AfterTheEndSheCanWalkAway(string button)
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play($"{WalkToTheBaker}\npress use\npress {button}\npress {button}\nwait 30 steps");
        Assert.False(IsTalking(game));
        float before = game.Game.Hero.Feet.X;

        game.Play("hold move-left for 20 steps");

        Assert.True(game.Game.Hero.Feet.X < before);
    }

    [Fact]
    public void SheStandsAndLooksAtWhomSheTalksTo()
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play("hold move-left for 2 steps\nhold move-right and use for 1 step");

        Assert.True(IsTalking(game));
        Assert.Equal((Facing.Left, Vector2.Zero), (game.Game.Hero.Walker.Facing, game.Game.Hero.Walker.Velocity));
        Vector2 feet = game.Game.Hero.Feet;
        int steps = game.Game.Run.Events.StepCount;

        game.Play("hold move-right and swing for 40 steps");
        Assert.Equal((feet, steps), (game.Game.Hero.Feet, game.Game.Run.Events.StepCount));
    }

    [Theory]
    [InlineData(0, "chose-the-first", true)]
    [InlineData(1, "chose-the-first", false)]
    public void AnAnswerDecidesHowItGoesOn(int downs, string fact, bool isSet)
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        ReachTheChoices(game);

        // The second answer is only for whoever has met somebody.
        string report = Report(game);
        Assert.Contains("First answer", report, StringComparison.Ordinal);
        Assert.DoesNotContain("after meeting", report, StringComparison.Ordinal);

        game.Play($"{string.Concat(Enumerable.Repeat("press menu-down\n", downs))}press use");
        Assert.Equal(isSet, game.Game.Playthrough!.Memory.HasFact(fact));
        Assert.Equal(isSet, IsTalking(game));
    }

    [Fact]
    public void WhoeverMetSomebodyElseGetsAnotherAnswer()
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play($"{WalkToTheBaker}\npress use\n{ReadOn}\nwait 5 steps\nhold move-left for 80 steps\nwait 10 steps");
        ReachTheChoices(game);
        Assert.Contains("Answer after meeting somebody", Report(game), StringComparison.Ordinal);

        game.Play("press menu-down\npress menu-select");

        Assert.True(game.Game.Playthrough!.Memory.HasFact("chose-the-second"));
    }

    [Theory]
    [InlineData("press pause")]
    [InlineData("lose focus\nwait 1 step")]
    public void APauseHoldsTheConversation(string pausingScript)
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        ReachTheChoices(game);
        string before = DescribeTalk(game);

        game.Play($"{pausingScript}\nwait 100 steps");
        Assert.Equal((GameScreen.Paused, before), (game.Game.Flow.Screen, DescribeTalk(game)));

        // The press that closes the menu does not choose an answer.
        game.Play("press menu-select");
        Assert.Equal((GameScreen.Playing, before), (game.Game.Flow.Screen, DescribeTalk(game)));
    }

    [Theory]
    [InlineData("press pause\npress menu-up\npress menu-select\npress menu-select")]
    [InlineData("press start-again")]
    [InlineData("press read-data-again")]
    [InlineData("press next-area")]
    public void WhateverBeginsAgainEndsTheConversation(string script)
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play("press use\nwait 10 steps");
        Assert.True(IsTalking(game));

        game.Play($"{script}\nwait 3 steps");

        Assert.False(IsTalking(game));
        float before = game.Game.Hero.Feet.X;
        game.Play("hold move-right for 10 steps\nhold move-left for 25 steps");
        Assert.NotEqual(before, game.Game.Hero.Feet.X);
    }

    [Fact]
    public void WhatWasSaidIsInTheSavedGameAfterTheNextArea()
    {
        using (HeadlessGame<DeepSettGame> game = StartPlaying())
        {
            game.Play($"{WalkToTheBaker}\npress use\n{ReadOn}\nwait 5 steps");
            Assert.DoesNotContain("met-somebody", ReadSlot().Facts);

            game.Play("hold move-down for 30 steps\nhold move-right for 80 steps\nwait 60 steps");
            Assert.Equal("Second", game.Game.Area.Name);
        }

        Assert.Equal(["met-somebody", "visited-first", "visited-second"], ReadSlot().Facts);
        using HeadlessGame<DeepSettGame> next = StartPlaying();
        Assert.True(next.Game.Playthrough!.Memory.HasFact("met-somebody"));
    }

    /// <summary>Both use the same button.</summary>
    [Fact]
    public void AVillagerBesideAFireComesFirst()
    {
        folder.DrawTwoAreas(["##########", "#1SF....E#", "#.A......#", "##########"], ["F.........", "E..A.....S"]);
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        Assert.Equal((false, "beekeeper"), (game.Game.Run.CanRest, game.Game.Run.CanTalkTo?.Mark));

        game.Play("press use");

        Assert.True(IsTalking(game));
        Assert.False(game.Game.Run.HasRested);
    }

    [Fact]
    public void NobodyTalksWhileAnEnemyIsAfterHer()
    {
        folder.DrawTwoAreas(["##########", "#1S..r..E#", "#.A......#", "##########"], ["F.........", "E..A.....S"]);
        using HeadlessGame<DeepSettGame> game = StartPlaying();

        for (int step = 0; step < 600 && !game.Game.Run.Enemies.IsAnyoneAfterHero; step++)
        {
            game.Play("wait 1 step");
        }

        Assert.True(game.Game.Run.Enemies.IsAnyoneAfterHero);
        game.Play("press use");
        Assert.False(IsTalking(game));
    }

    [Fact]
    public void TheNearerOfTwoVillagersAnswers()
    {
        folder.DrawTwoAreas(["##########", "#1S2....E#", "#.A......#", "##########"], ["F.........", "E..A.....S"]);
        using HeadlessGame<DeepSettGame> game = StartPlaying();

        game.Play("hold move-right for 10 steps");
        Assert.Equal("baker", game.Game.Run.CanTalkTo?.Mark);
        game.Play("hold move-left for 20 steps");
        Assert.Equal("beekeeper", game.Game.Run.CanTalkTo?.Mark);
    }

    /// <summary>The keyboard and the gamepad each have a button to talk and to read on, and ways to choose.</summary>
    [Theory]
    [InlineData("Key")]
    [InlineData("Gamepad")]
    public void ItCanBePlayedWithEitherDevice(string device)
    {
        using GameData data = GameData.Open(typeof(DeepSettGame).Assembly);
        IReadOnlyDictionary<string, IReadOnlyList<InputControl>> actions = data.ReadInputFile()!.Actions;

        Assert.All(["use", "menu-select", "menu-up", "menu-down"], action =>
            Assert.Contains(actions[action], control => control.ToString().StartsWith(device, StringComparison.Ordinal)));
    }

    [Fact]
    public void ANewLineIsThereAfterReadingTheDataAgain()
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play(WalkToTheBaker);
        folder.Change("conversations/short.json", "\"Hello.\"", "\"Good evening.\"");

        game.Play("press read-data-again\nwait 2 steps\npress use\npress use");

        Assert.Contains("Good evening.", Report(game), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("conversations/short.json", "\"goTo\": \"again\"", "\"goTo\": \"agian\"", "This leads to the part 'agian'")]
    [InlineData("conversations/long.json", "met-somebody", "met-nobody", "Nothing ever sets the fact 'met-nobody'")]
    [InlineData("talk.json", "conversations/long.json", "conversations/gone.json", "conversations/gone.json")]
    [InlineData("talk.json", "\"beekeeper\":", "\"beekeper\":", "The villager 'beekeeper' has nothing to say.")]
    public void AMistakeIsFoundWhileLoading(string file, string right, string wrong, string expected)
    {
        folder.Change(file, right, wrong);

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => GameFiles.Read(folder.Data, stepsPerSecond: 60));

        Assert.Contains(expected, mistake.Message, StringComparison.Ordinal);
    }

    /// <summary>The box is at the lower edge, the choices are above it, and both are gone behind a menu.</summary>
    [Fact]
    public void TheBoxIsInThePicture()
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying(canTakeScreenshots: true);
        Image before = game.TakeScreenshot();
        game.Play("press use\npress use");
        Image line = game.TakeScreenshot();

        Color nameColor = TestConversations.Style.Name.Color;
        Assert.True(CountDifferentPixels(before, line, 0.75f, 1f) > line.Width * line.Height / 10);
        Assert.NotEqual(0, CountPixels(line, nameColor));

        game.Play("press pause");
        Assert.Equal(0, CountPixels(game.TakeScreenshot(), nameColor));

        game.Play("press menu-select\npress use\npress use\nwait 60 steps");
        Image choices = game.TakeScreenshot();
        Assert.True(CountDifferentPixels(line, choices, 0.5f, 0.66f) > line.Width * line.Height / 20);
    }

    private HeadlessGame<DeepSettGame> StartPlaying(bool canTakeScreenshots = false)
    {
        HeadlessGame<DeepSettGame> game = HeadlessGame.Start(
            start => new DeepSettGame(start), data: folder.Data, playerFiles: player, canTakeScreenshots: canTakeScreenshots);
        game.Play("press menu-select");
        return game;
    }

    /// <summary>Talks to the beekeeper, who is beside the start, until the answers can be chosen.</summary>
    private static void ReachTheChoices(HeadlessGame<DeepSettGame> game)
    {
        Assert.Equal("beekeeper", game.Game.Run.CanTalkTo?.Mark);
        game.Play("press use\npress use\npress use\npress use\nwait 60 steps");
    }

    private SavedGame ReadSlot()
    {
        return new SaveSlots(player, Playthrough.SlotCount, TextWriter.Null).Get(0)!;
    }

    private static bool IsTalking(HeadlessGame<DeepSettGame> game)
    {
        return Report(game).Contains("\"isTalking\": true", StringComparison.Ordinal);
    }

    private static string Report(HeadlessGame<DeepSettGame> game)
    {
        return game.GetState().ToJson();
    }

    /// <summary>Gives the part of the report about the conversation.</summary>
    private static string DescribeTalk(HeadlessGame<DeepSettGame> game)
    {
        string report = Report(game);
        int start = report.IndexOf("\"isTalking\"", StringComparison.Ordinal);
        return report[start..report.IndexOf("\"facts\"", start, StringComparison.Ordinal)];
    }

    private static int CountPixels(Image picture, Color color)
    {
        return CountPixels(picture, (column, row) => picture.GetPixel(column, row) == color);
    }

    /// <param name="one">A picture.</param>
    /// <param name="other">Another one of the same size.</param>
    /// <param name="from">Where to begin, where 0 is the upper edge and 1 the lower one.</param>
    /// <param name="to">Where to stop.</param>
    private static int CountDifferentPixels(Image one, Image other, float from, float to)
    {
        return CountPixels(one, (column, row) =>
            row >= from * one.Height && row < to * one.Height && one.GetPixel(column, row) != other.GetPixel(column, row));
    }

    private static int CountPixels(Image picture, Func<int, int, bool> isCounted)
    {
        return Enumerable.Range(0, picture.Height).Sum(row => Enumerable.Range(0, picture.Width).Count(column => isCounted(column, row)));
    }
}
