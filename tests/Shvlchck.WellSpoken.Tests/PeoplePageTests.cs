// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.WellSpoken;
using Shvlchck.Games.WellSpoken.Development;
using Shvlchck.Games.WellSpoken.Files;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>Tests what helps whoever develops the game: the page with all people, and reading the data again.</summary>
public sealed class PeoplePageTests
{
    [Fact]
    public void ThePageShowsEveryPersonWithEveryFeeling()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.Start();
        game.Play("press show-people");
        PeoplePage page = game.Game.People!;
        HashSet<(string Person, string? Feeling)> seen = [];

        for (int person = 0; person < TestFiles.Game.Figures.Count; person++)
        {
            for (int feeling = 0; feeling <= TestFiles.Game.Faces.Feelings.Count; feeling++)
            {
                seen.Add((page.Person, page.Feeling));
                Assert.Equal(page.Feeling, page.Show.Find(page.Person)!.Feeling ?? page.Feeling);
                game.Play("press menu-down\nwait 3 steps");
            }

            game.Play("press menu-right\nwait 3 steps");
        }

        Assert.Equal(TestFiles.Game.Figures.Count * (TestFiles.Game.Faces.Feelings.Count + 1), seen.Count);
    }

    [Fact]
    public void ThePageShowsEveryPlace()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.Start();
        game.Play("press show-people");
        PeoplePage page = game.Game.People!;
        HashSet<string?> seen = [];

        for (int place = 0; place < TestFiles.Game.Places.Places.Count; place++)
        {
            game.Play("press show-said\nwait 3 steps");
            seen.Add(page.Show.Scenery.Name);
        }

        Assert.Equal(TestFiles.Game.Places.Places.Count, seen.Count);
    }

    [Fact]
    public void ThePersonOnThePageSpeaksWalksAndCanBeCalm()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.Start();
        game.Play("press show-people\npress go-on");
        PeoplePage page = game.Game.People!;
        HashSet<int> mouths = [];

        for (int step = 0; step < 200; step++)
        {
            game.Play("wait 1 step");
            mouths.Add(page.Show.Find(page.Person)!.Person!.Pictures.GetStep(FigureValue.MouthOpen));
        }

        Assert.InRange(mouths.Count, 4, 100);
        game.Play("press skip");
        Assert.True(page.Show.IsCalm);
        game.Play("press read-by-self\nwait 300 steps");
        Assert.Null(page.Show.Find(page.Person));
        game.Play("press read-by-self\nwait 1 step");
        Assert.NotNull(page.Show.Find(page.Person));
    }

    /// <summary>The page opens in the middle of the story and leaves it as it was.</summary>
    [Fact]
    public void TheStoryKnowsNothingOfThePage()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();
        game.ReadLine();
        string place = game.GetPlace();

        game.Play("press show-people\npress menu-down\npress go-on\nwait 100 steps\npress show-people\nwait 1 step");

        Assert.Null(game.Game.People);
        Assert.Equal(place, game.GetPlace());
    }

    [Fact]
    public void AnExportedGameHasNeitherThePageNorReadsItsDataAgain()
    {
        using HeadlessGame<WellSpokenGame> game = HeadlessGame.Start(start => new WellSpokenGame(start), isExported: true);

        game.Play("press show-people\npress read-data-again\nwait 1 step");

        Assert.Null(game.Game.People);
    }

    [Fact]
    public void ReadingTheDataAgainShowsAChangeAndGoesOnAtTheSameLine()
    {
        using TemporaryGameFolder folder = new();
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<WellSpokenGame> game = HeadlessGame.Start(start => new WellSpokenGame(start), data: data);
        game.Play("press menu-select");
        game.ReadLine();
        string place = game.GetPlace();
        float before = game.Game.Show.Find("heroine")!.Spot.Value;

        folder.Replace("stage.json", "\"left\": 330", "\"left\": 400");
        game.Play("press read-data-again\nwait 1 step");

        Assert.Equal(place, game.GetPlace());
        Assert.InRange(game.Game.Show.Find("heroine")!.Spot.Value - before, 30f, 100f);
    }

    /// <summary>Whoever is still writing a file makes mistakes, and the game must not end because of them.</summary>
    [Fact]
    public void AMistakeInTheDataKeepsWhatWasThereBefore()
    {
        using TemporaryGameFolder folder = new();
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<WellSpokenGame> game = HeadlessGame.Start(start => new WellSpokenGame(start), data: data);
        game.Play("press menu-select");
        string place = game.GetPlace();
        folder.Replace("movement.json", "\"blinking\"", "\"blinkin\"");

        game.Play("press read-data-again\nwait 10 steps");

        Assert.Equal(place, game.GetPlace());
    }
}
