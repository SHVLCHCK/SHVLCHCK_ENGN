// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Saving;

namespace Shvlchck.DeepSett.Tests;

/// <summary>The screen at the end of the story. The baker of this test tells the end.</summary>
public sealed class EndingTests : IDisposable
{
    private const string TellTheEnd = "hold move-right for 60 steps\nwait 10 steps\npress use\npress use\npress use";

    private readonly TemporaryDataFolder folder = new();
    private readonly PlayerFiles player = PlayerFiles.InMemory();

    public EndingTests()
    {
        folder.DrawTwoAreas(["##########", "#1S..2...#", "#.A.....E#", "##########"], ["F.........", "E..A.....S"]);
        folder.Change("conversations/short.json", "\"sets\": [\"met-somebody\"]", "\"sets\": [\"met-somebody\", \"heard-the-end\"]");
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheEndOfTheStoryShowsAScreenAndIsSaved()
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();

        game.Play(TellTheEnd);

        Assert.Equal(GameScreen.Ending, game.Game.Flow.Screen);
        Assert.Contains("heard-the-end", ReadSlot().Facts);
    }

    [Fact]
    public void APressThatComesTooEarlyDoesNotSkipTheScreen()
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play(TellTheEnd);

        game.Play("press menu-select\npress menu-back");

        Assert.Equal(GameScreen.Ending, game.Game.Flow.Screen);
    }

    [Theory]
    [InlineData("press menu-select", "Playing")]
    [InlineData("press menu-down\npress menu-select", "Title")]
    public void AfterTheEndThePlayerGoesOnOrLeaves(string choice, string expected)
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play(TellTheEnd);

        game.Play($"wait 120 steps\n{choice}");

        Assert.Equal(expected, game.Game.Flow.Screen.ToString());
    }

    [Fact]
    public void TheEndingShowsOnlyOnce()
    {
        using HeadlessGame<DeepSettGame> game = StartPlaying();
        game.Play($"{TellTheEnd}\nwait 120 steps\npress menu-select\nwait 5 steps");

        game.Play("press use\npress use\npress use\nwait 10 steps");

        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
    }

    private SavedGame ReadSlot()
    {
        return new SaveSlots(player, Playthrough.SlotCount, TextWriter.Null).Get(0)!;
    }

    private HeadlessGame<DeepSettGame> StartPlaying()
    {
        HeadlessGame<DeepSettGame> game = HeadlessGame.Start(
            start => new DeepSettGame(start), data: folder.Data, playerFiles: player);
        game.Play("press menu-select");
        return game;
    }
}
