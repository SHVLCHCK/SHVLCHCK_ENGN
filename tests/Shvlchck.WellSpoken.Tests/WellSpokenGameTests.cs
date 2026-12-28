// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.WellSpoken;
using Shvlchck.Games.WellSpoken.Saving;
using Shvlchck.Graphics;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>Tests the menus and what stays between two starts, with the real game and its real data.</summary>
public sealed class WellSpokenGameTests
{
    [Fact]
    public void TheTitleScreenOffersToGoOnOnlyWithASavedStory()
    {
        PlayerFiles files = PlayerFiles.InMemory();

        using (HeadlessGame<WellSpokenGame> game = GameSteps.Start(files))
        {
            Assert.DoesNotContain(game.Game.Flow.Menu!.Screen.Items, item => item.Text == "Go on reading");
            game.Play("press menu-select\nwait 1 step");
            Assert.Equal(GameScreen.Reading, game.Game.Flow.Screen);
        }

        using HeadlessGame<WellSpokenGame> restarted = GameSteps.Start(files);
        Assert.Equal("Go on reading", restarted.Game.Flow.Menu!.Screen.Items[0].Text);
    }

    [Theory]
    [InlineData("press pause")]
    [InlineData("lose focus\nwait 1 step")]
    public void APauseStopsTheStoryUntilThePlayerGoesOn(string pausingScript)
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();
        game.Play("press read-by-self\nwait 100 steps");
        game.Play(pausingScript);
        string place = game.GetPlace();

        game.Play("wait 600 steps");

        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);
        Assert.Equal(place, game.GetPlace());

        game.Play("press menu-select\nwait 600 steps");

        Assert.Equal(GameScreen.Reading, game.Game.Flow.Screen);
        Assert.NotEqual(place, game.GetPlace());
    }

    [Fact]
    public void TheStoryEndsOnItsOwnScreenThatLeadsBackToTheLastChoice()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();
        game.ReadToTheEnd();
        Assert.Equal(GameScreen.Ended, game.Game.Flow.Screen);

        game.Play("press menu-select\nwait 1 step");

        Assert.Equal(GameScreen.Reading, game.Game.Flow.Screen);
        Assert.Equal("second-is-in", game.GetReader().Progress.Conversation.Place?.Part);
        Assert.NotEmpty(game.GetReader().Box.Choices);
    }

    [Fact]
    public void AfterTheEndTheSavedStoryGoesOnAtItsLastLine()
    {
        PlayerFiles files = PlayerFiles.InMemory();

        using (HeadlessGame<WellSpokenGame> game = GameSteps.StartReading(files))
        {
            game.ReadToTheEnd();
        }

        using HeadlessGame<WellSpokenGame> restarted = GameSteps.StartReading(files);

        Assert.Contains("deep in the wall of the well", restarted.GetReader().Progress.Line?.Says);
    }

    [Theory]
    [InlineData(0, "Honey for water")]
    [InlineData(1, "Deep water")]
    public void EachEndingHasItsOwnScreen(int answer, string heading)
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();

        game.ReadToTheEnd(answer);

        Assert.Equal(heading, game.Game.Flow.Menu!.Screen.Heading);
    }

    [Fact]
    public void ANewStoryAfterAnEndingBeginsWithHerJarAndALaterEndingDoesNotChangeIt()
    {
        PlayerFiles files = PlayerFiles.InMemory();

        using (HeadlessGame<WellSpokenGame> first = GameSteps.StartReading(files))
        {
            first.ReadToTheEnd();
            first.Play("wait 1 step\npress menu-down\npress menu-select\nwait 1 step");
            Assert.Equal("later", first.GetReader().Progress.Conversation.Place?.Part);
        }

        // Another ending in the meantime leaves the story that is going on as it is.
        new LastJar(new SafePlayerFiles(files)).Keep(["my-jar-sit", "my-jar-stone", "my-jar-worth"]);
        using HeadlessGame<WellSpokenGame> restarted = GameSteps.StartReading(files);
        Assert.Contains("found-jar-boots", restarted.GetReader().Progress.Facts);
        Assert.DoesNotContain("found-jar-sit", restarted.GetReader().Progress.Facts);

        restarted.ReadUntil(reader => reader.Progress.Line?.Who == "heroine in a jar");
        Assert.StartsWith("Whoever digs here next", restarted.GetReader().Progress.Line!.Says);
    }

    [Fact]
    public void ThePauseMenuLeadsToTheTitleScreenAndFromThereTheStoryGoesOn()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();
        game.ReadLine();
        game.ReadLine();
        string place = game.GetPlace();

        game.Play("press pause\npress menu-up\npress menu-select");
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
        Assert.Null(game.Game.Reader);
        game.Play("press menu-select");

        Assert.Equal(place, game.GetPlace());
    }

    [Fact]
    public void TheTitleScreenCanQuitAndShowTheLicenses()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.Start();

        game.Play("press menu-up\npress menu-up\nhold menu-select for 1 step");
        Assert.True(game.Game.Flow.AreLicensesRequested);
        game.Play("wait 1 step\npress menu-down\npress menu-select");

        Assert.True(game.IsClosed);
    }

    [Theory]
    [InlineData("settings.json")]
    [InlineData("read-lines.json")]
    [InlineData("last-jar.json")]
    [InlineData("saves/slot-1.json")]
    public void ADamagedFileOfThePlayerNeverStopsTheGame(string fileName)
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-well-spoken-player-");

        try
        {
            string path = Path.Combine(folder.FullName, fileName);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "this is not JSON");
            using HeadlessGame<WellSpokenGame> game = GameSteps.Start(PlayerFiles.InFolder(folder.FullName));
            Assert.Contains("\"playerFileProblem\": \"unreadable\"", game.GetState().ToJson());

            game.Play("press menu-select\nwait 1 step");

            Assert.Equal(GameScreen.Reading, game.Game.Flow.Screen);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public void EveryScreenCanBeDrawn()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");

        try
        {
            using HeadlessGame<WellSpokenGame> game = GameSteps.Start(canTakeScreenshots: true);
            Image title = game.TakeScreenshot();
            game.Play("press menu-select");
            game.ReadUntil(reader => reader.Stage.Has("well digger"));
            game.Play("wait 60 steps");
            Image reading = game.TakeScreenshot();
            game.Play("press show-said");
            Image said = game.TakeScreenshot();
            game.Play("press menu-back\npress pause");
            Image paused = game.TakeScreenshot();

            Assert.All([title, reading, said, paused], AssertShowsSomething);
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
        }
    }

    private static void AssertShowsSomething(Image picture)
    {
        Color corner = picture.GetPixel(0, 0);

        IEnumerable<Color> everyFourthPixel =
            from y in Enumerable.Range(0, picture.Height / 4)
            from x in Enumerable.Range(0, picture.Width / 4)
            select picture.GetPixel(x * 4, y * 4);
        Assert.Contains(everyFourthPixel, color => color != corner);
    }
}
