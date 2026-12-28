// 261228_code
// 261228_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Figures;
using Shvlchck.Games.WellSpoken;
using Shvlchck.Games.WellSpoken.Development;
using Shvlchck.Games.WellSpoken.Drawing;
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
            mouths.Add(page.Show.Find(page.Person)!.Movement!.GetPicture(FigureValue.MouthOpen));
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
        using HeadlessGame<WellSpokenGame> game = GameSteps.Start(isExported: true);

        game.Play("press show-people\npress read-data-again\nwait 1 step");

        Assert.Null(game.Game.People);
    }

    [Fact]
    public void ReadingTheDataAgainShowsAChangeAndGoesOnAtTheSameLine()
    {
        using TemporaryGameFolder folder = new();
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<WellSpokenGame> game = GameSteps.Start(data: data);
        game.Play("press menu-select");
        game.ReadLine();
        string place = game.GetPlace();
        float before = game.Game.Show.Find("heroine")!.Spot.Value;

        folder.Replace("stage.json", "\"left\": 330", "\"left\": 400");
        game.Play("press read-data-again\nwait 1 step");

        Assert.Equal(place, game.GetPlace());
        Assert.InRange(game.Game.Show.Find("heroine")!.Spot.Value - before, 30f, 100f);
    }

    /// <summary>The echo of the last line is still heard while the next one begins, however often the data is read.</summary>
    [Fact]
    public void ReadingTheDataAgainAndAgainWhileAnEchoIsHeardGoesOn()
    {
        using TemporaryGameFolder folder = new();
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<WellSpokenGame> game = GameSteps.Start(data: data);
        folder.Replace("cast.json", "\"heroine\": {", "\"heroine\": { \"echo\": \"den\",");
        game.Play("press menu-select\npress read-data-again");
        game.ReadUntil(reader => reader.Speaker == "heroine");

        for (int time = 0; time < 2 * SoundMixer.MostEchoes; time++)
        {
            int voices = game.PlayedSounds.Count(sound => sound.IsVoice);
            game.Play("press read-data-again\nwait 5 steps");
            Assert.Null(game.Game.DataMistake);
            Assert.True(game.PlayedSounds.Count(sound => sound.IsVoice) > voices);
        }
    }

    [Fact]
    public void WhatDrewTheWordsIsFreedWhenAnotherOneTakesItsPlace()
    {
        using TemporaryGameFolder folder = new();
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<WellSpokenGame> game = GameSteps.Start(data: data);
        ReadingPainter first = game.Game.ReadingPainter!;
        game.Choose("Settings");

        game.Choose("Size of the words");
        ReadingPainter second = game.Game.ReadingPainter!;
        Assert.True(first.IsDisposed);
        Assert.False(second.IsDisposed);

        game.Play("press read-data-again");
        ReadingPainter third = game.Game.ReadingPainter!;
        Assert.True(second.IsDisposed);
        Assert.False(third.IsDisposed);

        // A mistake changes nothing, so the painter is still needed.
        folder.Replace("movement.json", "\"blinking\"", "\"blinkin\"");
        game.Play("press read-data-again");
        Assert.Same(third, game.Game.ReadingPainter);
        Assert.False(third.IsDisposed);
    }

    /// <summary>The song itself is not read again, so only the names of its states can be wrong.</summary>
    [Fact]
    public void AStateThatTheSongDoesNotHaveIsReportedAndNothingChanges()
    {
        using TemporaryGameFolder folder = new();
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<WellSpokenGame> game = GameSteps.Start(data: data);
        game.Play("press menu-select");
        game.ReadUntil(_ => game.Game.Music!.Ambient is not null);
        string place = game.GetPlace();
        string? ambient = game.Game.Music!.Ambient;
        int stoppedLoops = CountStoppedLoops();
        ReadingPainter painter = game.Game.ReadingPainter!;
        folder.Replace("sounds.json", "\"jar\": \"jar\"", "\"jar\": \"jug\"");

        game.Play("press read-data-again\nwait 10 steps");

        Assert.Contains("'jug'", string.Join(' ', game.Game.DataMistake!));
        Assert.Equal(place, game.GetPlace());
        Assert.Equal(ambient, game.Game.Music.Ambient);
        Assert.Same(painter, game.Game.ReadingPainter);
        Assert.Equal(stoppedLoops, CountStoppedLoops());

        folder.Replace("sounds.json", "\"jar\": \"jug\"", "\"jar\": \"jar\"");
        game.Play("press read-data-again\nwait 10 steps");
        Assert.Null(game.Game.DataMistake);

        int CountStoppedLoops()
        {
            return game.PlayedSounds.Count(sound => sound.IsLoop && sound.StoppedStep is not null);
        }
    }

    /// <summary>Whoever is still writing a file makes mistakes, and the game must not end because of them.</summary>
    [Fact]
    public void AMistakeInTheDataKeepsWhatWasThereBefore()
    {
        using TemporaryGameFolder folder = new();
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<WellSpokenGame> game = GameSteps.Start(data: data);
        game.Play("press menu-select");
        string place = game.GetPlace();
        folder.Replace("movement.json", "\"blinking\"", "\"blinkin\"");

        game.Play("press read-data-again\nwait 10 steps");

        Assert.Equal(place, game.GetPlace());
    }
}
