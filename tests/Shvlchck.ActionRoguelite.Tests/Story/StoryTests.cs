// 261231_code
// 261231_documentation
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.ActionRoguelite.Tests.Halls;
using Shvlchck.ActionRoguelite.Tests.Nights;
using Shvlchck.ActionRoguelite.Tests.Village;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Story;
using Shvlchck.Games.ActionRoguelite.Village;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests.Story;

/// <summary>The pages of the story, what the villagers say, and what the Landlord says in his hall.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class StoryTests
{
    private const string LargerText = "press menu-down\npress menu-down\npress menu-down\npress menu-select";

    private static StoryFile Story()
    {
        using GameData data = TestRoom.OpenGame();
        return data.Read(StoryFile.FileName, StoryFile.Format);
    }

    private static (VillageStay Stay, NightSave Save) Village(int bricks)
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        _ = TestVillage.Create(playerFiles, bricks);
        NightSave save = TestVillage.Save(playerFiles);
        return (new VillageStay(TestVillage.LoadFight(), save), save);
    }

    [Fact]
    public void TheBeginningComesOnceForANewGame()
    {
        VillageStay stay = TestVillage.Create(PlayerFiles.InMemory());
        NightSave save = TestVillage.Save(PlayerFiles.InMemory());
        Storyteller teller = new(Story(), stay.Rules, save);

        StoryReading? first = teller.FindDue(save.ReadVillage());

        Assert.Equal(Story().Beginning[0].Text, first?.Page.Text);
        Assert.Null(teller.FindDue(save.ReadVillage()));
    }

    [Fact]
    public void AGameSavedBeforeTheStoryCameHasNoBeginning()
    {
        (VillageStay stay, NightSave save) = Village(30);

        StoryReading? due = new Storyteller(Story(), stay.Rules, save).FindDue(stay.State);

        Assert.Null(due);
    }

    [Fact]
    public void EveryNightAndEveryRisenBuildingBringsOneLetter()
    {
        (VillageStay stay, NightSave save) = Village(100_000);
        Storyteller teller = new(Story(), stay.Rules, save);
        Assert.Null(teller.FindDue(stay.State));

        save.CountNight(NightOutcome.ClimbedUp, foundLost: false);
        Assert.Equal(Story().LettersAfterNights[0].Text, teller.FindDue(stay.State)?.Page.Text);
        Assert.Null(teller.FindDue(stay.State));

        save.CountNight(NightOutcome.Beaten, foundLost: false);
        Assert.Equal(Story().LettersAfterNights[1].Text, teller.FindDue(stay.State)?.Page.Text);

        Assert.NotNull(stay.Build("oven"));
        Assert.Equal(Story().LettersWhileBuilding[0].Text, teller.FindDue(stay.State)?.Page.Text);
        Assert.Null(teller.FindDue(stay.State));
    }

    [Fact]
    public void TheEndComesOnceWhenTheBellHangsAndTheGameGoesOn()
    {
        (VillageStay stay, NightSave save) = Village(100_000);
        Storyteller teller = new(Story(), stay.Rules, save);
        TestVillage.BuildAll(stay);
        Assert.True(stay.State.IsTheEnd(stay.Rules));

        StoryReading? end = teller.FindDue(stay.State);
        Assert.Equal(Story().Ending[0].Text, end?.Page.Text);

        save.CountNight(NightOutcome.Won, foundLost: false);
        StoryReading? later = teller.FindDue(stay.State);
        Assert.NotNull(later);
        Assert.DoesNotContain(later.Page.Text, Story().Ending.Select(page => page.Text));
    }

    [Fact]
    public void APageWaitsForAMomentAndAllPagesCanBeSkipped()
    {
        StoryReading reading = new(Story().Beginning);

        reading.Step(isTurning: true, isLeaving: false);
        Assert.Equal(0, reading.Number);

        for (int step = 0; step < 30; step++)
        {
            reading.Step(isTurning: false, isLeaving: false);
        }

        reading.Step(isTurning: true, isLeaving: false);
        Assert.Equal((1, false), (reading.Number, reading.IsOver));

        reading.Step(isTurning: false, isLeaving: true);
        Assert.True(reading.IsOver);
    }

    /// <summary>Every state a building can be in, after every way a night can end.</summary>
    [Fact]
    public void EveryVillagerHasSomethingNewInEveryStateOfTheVillage()
    {
        VillageFile village = TestVillage.LoadFight().Village.File;

        for (int levels = 0; levels <= 3; levels++)
        {
            (VillageStay stay, NightSave save) = Village(100_000);

            foreach (VillageBuilding building in stay.Rules.Buildings)
            {
                for (int level = 0; level < Math.Min(levels, building.Levels.Count); level++)
                {
                    Assert.NotNull(stay.Build(building.Name));
                }
            }

            foreach (NightOutcome outcome in new[] { NightOutcome.ClimbedUp, NightOutcome.Beaten, NightOutcome.Won })
            {
                save.CountNight(outcome, foundLost: false);

                foreach (Villager villager in village.Villagers)
                {
                    string first = Talk(stay, save, villager);
                    string second = Talk(stay, save, villager);

                    Assert.NotEmpty(first);
                    Assert.NotEqual(first, second);
                }
            }
        }
    }

    [Fact]
    public void EverybodyWhoSpeaksHasAVoice()
    {
        StoryFile story = Story();

        IEnumerable<string> speakers = TestVillage.LoadFight().Village.Conversations.Values
            .SelectMany(conversation => conversation.Parts.Values)
            .SelectMany(part => part.Lines)
            .Select(line => line.Who)
            .OfType<string>()
            .Append(story.Hall.Name)
            .Distinct();

        Assert.All(speakers, speaker => Assert.True(story.Voices.ContainsKey(speaker), $"{speaker} has no voice."));
    }

    [Fact]
    public void TheLandlordSpeaksWhenTheFightBeginsAtEveryStageAndWhenHeIsBeaten()
    {
        StoryHall words = Story().Hall;
        LandlordSpeech speech = new(words);
        List<string> said = [];

        using HeadlessGame<ActionRogueliteGame> game = HeadlessGame.Start(start => new ActionRogueliteGame(start));
        game.Play("press menu-select\npress pause\npress menu-select\npress menu-select");
        NightRun run = game.Game.Flow.Run;
        run.TryRoom(TestHall.RoomName);
        run.PlayUntil(new NightPlayer(1), () =>
        {
            run.Visit.Heroine.Heal(run.MostHealth);
            speech.Step(run.Visit.Hall, 1f / TestRoom.StepsPerSecond);

            if (speech.Words is string line && (said.Count == 0 || said[^1] != line))
            {
                said.Add(line);
            }

            return run.Visit.IsWon;
        });
        speech.Step(run.Visit.Hall, 1f / TestRoom.StepsPerSecond);

        if (speech.Words is string last && said[^1] != last)
        {
            said.Add(last);
        }

        Assert.Equal([words.Begins, .. words.Stages, words.Beaten], said);
    }

    [Fact]
    public void WhatTheLandlordSaysGoesAwayAndMakesNoGarbage()
    {
        LandlordSpeech speech = new(Story().Hall);
        speech.Step(null, 1f);

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 100; step++)
            {
                speech.Step(null, 1f / 60f);
            }
        });
        Assert.Null(speech.Words);
    }

    [Theory]
    [InlineData("StoryBeginning.png", 640, 360, false, 0)]
    [InlineData("StoryBeginningNarrow.png", 400, 640, true, 0)]
    [InlineData("StoryLandlord.png", 640, 360, false, 1)]
    public void TheBeginningLooksLikeItsPicture(string fileName, int width, int height, bool isTextLarge, int turnedPages)
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPicture(new ScreenSize(width, height), PlayerFiles.InMemory());

        if (isTextLarge)
        {
            game.Play(LargerText);
            game.Game.Flow.SettingsPage!.Select("textSize");
            game.Play("press menu-right\npress menu-right\npress menu-back\npress menu-up\npress menu-up\npress menu-up");
        }

        game.Play("press menu-select\nwait 60 steps");

        for (int page = 0; page < turnedPages; page++)
        {
            game.Play("press menu-select\nwait 90 steps");
        }

        Assert.Equal(turnedPages, game.Game.Flow.Reading?.Number);
        SavedPicture.AssertLooksLike(fileName, game.TakeScreenshot());
    }

    [Fact]
    public void TheReminderLooksLikeItsPicture()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        _ = TestVillage.Create(playerFiles, bricks: 30);
        TestVillage.Save(playerFiles).CountNight(NightOutcome.ClimbedUp, foundLost: false);

        using HeadlessGame<ActionRogueliteGame> game = StartPicture(new ScreenSize(640, 360), playerFiles);
        game.Play("press menu-select\nwait 60 steps");

        Assert.Equal(Story().LettersAfterNights[0].Text, game.Game.Flow.Reading?.Page.Text);
        SavedPicture.AssertLooksLike("StoryReminder.png", game.TakeScreenshot());
    }

    [Fact]
    public void TheEndLooksLikeItsPictureAndTheGameGoesOn()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        VillageStay stay = TestVillage.Create(playerFiles, bricks: 100_000);
        TestVillage.BuildAll(stay);

        using HeadlessGame<ActionRogueliteGame> game = StartPicture(new ScreenSize(640, 360), playerFiles);
        game.Play("press menu-select\nwait 60 steps");

        Assert.Equal(Story().Ending[0].Text, game.Game.Flow.Reading?.Page.Text);
        SavedPicture.AssertLooksLike("StoryEnding.png", game.TakeScreenshot());

        game.Play("press pause\nwait 1 step");
        Assert.Null(game.Game.Flow.Reading);
        Assert.Equal(GameScreen.Village, game.Game.Flow.Screen);
    }

    [Theory]
    [InlineData("NightBeaten.png", 640, 360)]
    [InlineData("NightBeatenNarrow.png", 400, 640)]
    public void ThePageAfterABeatenNightLooksLikeItsPicture(string fileName, int width, int height)
    {
        using HeadlessGame<ActionRogueliteGame> game = StartPicture(new ScreenSize(width, height), PlayerFiles.InMemory());
        game.Play("press menu-select\npress pause\npress menu-select\npress menu-select");

        // Always the same night, so that its number in the picture stays.
        game.Game.Flow.Run.TryRoom("first");

        for (int second = 0; second < 90 && game.Game.Flow.Screen == GameScreen.Playing; second++)
        {
            game.Play("wait 60 steps");
        }

        Assert.Equal(GameScreen.NightBeaten, game.Game.Flow.Screen);
        game.Play("wait 30 steps");
        SavedPicture.AssertLooksLike(fileName, game.TakeScreenshot());
    }

    private static HeadlessGame<ActionRogueliteGame> StartPicture(ScreenSize size, PlayerFiles playerFiles)
    {
        return HeadlessGame.Start(
            start => new ActionRogueliteGame(start), canTakeScreenshots: true, screenSize: size, playerFiles: playerFiles);
    }

    /// <summary>Talks to one villager to the end of the conversation, and gives all that was said.</summary>
    private static string Talk(VillageStay stay, NightSave save, Villager villager)
    {
        StoryFacts facts = new(save, stay.State);
        Conversation conversation = new(stay.Rules.Conversations[villager.Conversation], facts.Has, facts.Add);
        List<string> lines = [];

        for (int step = 0; step < 50 && !conversation.IsOver; step++)
        {
            lines.Add(conversation.Line!.Says);

            if (conversation.Choices.Count > 0)
            {
                conversation.Choose(0);
            }
            else
            {
                conversation.GoOn();
            }
        }

        Assert.True(conversation.IsOver, $"The conversation of {villager.Word} does not end.");
        return string.Join(" ", lines);
    }
}
