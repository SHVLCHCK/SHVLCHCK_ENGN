// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>The scenes in which several effects play together, and the tour through them.</summary>
[Collection(GraphicsCardTests.CollectionName)]
public sealed class ScenesTests : IDisposable
{
    private const int StepsPerSecond = 60;

    private readonly HeadlessGame<EffectsEditor> editor =
        HeadlessGame.Start(start => new EffectsEditor(start), canTakeScreenshots: true, screenSize: new ScreenSize(1600, 900));

    private readonly EditorHand hand;

    public ScenesTests()
    {
        hand = new EditorHand(editor);
        editor.Play("wait 2 steps");
    }

    private ScenesPage Page => editor.Game.ScenesPage;

    public void Dispose()
    {
        editor.Dispose();
    }

    [Fact]
    public void TheFourScenesAreThereAndNothingIsWrongWithThem()
    {
        Assert.Equal(
            ["Storm at the lake", "Winter evening", "Night of fireworks", "Cave with a torch"],
            Page.Scenes.Select(scene => scene.Scene.Name));

        Assert.All(Page.Scenes, scene => Assert.Empty(SceneLibrary.FindProblems(scene.Scene, editor.Game.Library)));
    }

    [Fact]
    public void AWrongSceneSaysWhatIsWrong()
    {
        EffectSceneFile scene = Page.Scenes[0].Scene with
        {
            Effects =
            [
                new SceneEntry { Effect = "effects/hits/nothing.json" },
                new SceneEntry { Effect = "effects/weather-and-sky/thunderstorm.json" },
            ],
        };

        IReadOnlyList<string> problems = SceneLibrary.FindProblems(scene, editor.Game.Library);

        Assert.Contains(problems, problem => problem.Contains("There is no effect"));
        Assert.Contains(problems, problem => problem.Contains("has to be the first effect"));
    }

    [Theory]
    [InlineData(nameof(BackdropKind.Dark), true, false, "Solid things need a place with depth.")]
    [InlineData(nameof(BackdropKind.Lake), true, false, null)]
    [InlineData(nameof(BackdropKind.Lake), false, true, "Only a dark or a bright wall can have a crowd in front of it.")]
    [InlineData(nameof(BackdropKind.Dark), false, true, null)]
    public void OnlySomePlacesHaveSolidThingsAndACrowd(string backdrop, bool hasThings, bool hasCrowd, string? expected)
    {
        EffectSceneFile scene = Page.Scenes[0].Scene with
        {
            Backdrop = Enum.Parse<BackdropKind>(backdrop),
            Things = hasThings ? Page.Scenes.First(found => found.Scene.Things is not null).Scene.Things : null,
            Crowd = hasCrowd ? Page.Scenes.First(found => found.Scene.Crowd is not null).Scene.Crowd : null,
        };

        IEnumerable<string> problems = SceneLibrary.FindProblems(scene, editor.Game.Library)
            .Where(problem => problem.Contains("Solid things") || problem.Contains("crowd"));

        Assert.Equal(expected is null ? [] : [expected], problems);
    }

    [Fact]
    public void EveryLampAndTorchOfASceneStandsOnSomething()
    {
        // The torch at the lake and both street lamps have a post. The lanterns are held up by the crowd.
        Assert.Equal(["Storm at the lake", "Winter evening"], Page.Scenes.Where(scene => scene.Scene.Things is { Count: > 0 }).Select(scene => scene.Scene.Name));
        Assert.Equal(["Night of fireworks"], Page.Scenes.Where(scene => scene.Scene.Crowd is not null).Select(scene => scene.Scene.Name));
    }

    [Fact]
    public void EverySceneStartsAndIsSeen()
    {
        OpenScenes();

        for (int scene = 0; scene < Page.Scenes.Count; scene++)
        {
            Page.Choose(scene);
            editor.Play("wait 90 steps");
            EffectStage stage = Page.Stage!;

            Assert.True(stage.ThingCount > 0 || stage.HasWeather, Page.Scenes[scene].Name);
            Assert.True(editor.TakeScreenshot().Width > 0);
        }
    }

    [Fact]
    public void WhatOneHearsBelongsToIt()
    {
        OpenScenes();

        Page.Choose(0);
        editor.Play("wait 30 steps");
        Assert.Equal(2, Page.Sounds.SceneSoundCount);

        Page.Choose(3);
        editor.Play("wait 30 steps");
        Assert.NotNull(Page.Stage!.Echo);
        Assert.Equal(1, Page.Sounds.SceneSoundCount);

        hand.Click("Sound##scene");
        editor.Play("wait 30 steps");
        Assert.Equal(0, Page.Sounds.SceneSoundCount);
    }

    [Fact]
    public void TheThunderComesAfterItsLight()
    {
        OpenScenes();
        Page.Choose(0);
        editor.Play("wait 1 step");
        EffectStage stage = Page.Stage!;
        int? light = null;
        int? thunder = null;

        for (int step = 0; step < 40 * StepsPerSecond && thunder is null; step++)
        {
            stage.Step(speed: 1f);
            light ??= stage.Weather!.FlashStrength > 0f ? step : null;
            thunder ??= stage.WeatherWishes.Length > 0 ? step : null;
        }

        Assert.NotNull(light);
        Assert.NotNull(thunder);
        Assert.True(thunder > light, $"The light came at step {light} and the thunder at step {thunder}.");
    }

    [Fact]
    public void NoSceneFlashesMoreThanThreeTimesInOneSecond()
    {
        OpenScenes();

        for (int scene = 0; scene < Page.Scenes.Count; scene++)
        {
            Page.Choose(scene);
            editor.Play("wait 1 step");
            EffectStage stage = Page.Stage!;
            List<int> flashes = [];
            bool wasFlashing = false;

            for (int step = 0; step < 60 * StepsPerSecond; step++)
            {
                stage.Step(speed: 1f);
                bool isFlashing = stage.Weather is { FlashStrength: > 0.05f };
                bool wishes = false;

                foreach (EffectWish wish in stage.Wishes)
                {
                    wishes |= wish.Kind == EffectWishKind.Flash;
                }

                if (wishes || (isFlashing && !wasFlashing))
                {
                    flashes.Add(step);
                }

                wasFlashing = isFlashing;
            }

            for (int index = 3; index < flashes.Count; index++)
            {
                Assert.True(flashes[index] - flashes[index - 3] >= StepsPerSecond, Page.Scenes[scene].Name);
            }
        }
    }

    [Fact]
    public void AClickOnAnEffectOfASceneOpensIt()
    {
        OpenScenes();
        hand.Click("Howling wind##in scene effects/sounds/howling-wind.json");
        editor.Play("wait 2 steps");

        Assert.Equal(EditorPage.Effect, editor.Game.Page);
        Assert.Equal("Howling wind", hand.File.Name);
    }

    [Fact]
    public void TheTourShowsEverySceneAndOneEffectOfEachThemeAndThenEnds()
    {
        OpenScenes();
        hand.Click("Play the tour");
        Tour tour = editor.Game.Tour;
        TourFile file = editor.Game.Library.ReadTour();
        List<string> titles = [];

        Assert.True(tour.IsRunning);
        Assert.Equal(Page.Scenes.Count + file.Effects.Count, tour.StopCount);
        Assert.Equal(
            Enum.GetValues<EffectTheme>().Order(),
            file.Effects.Select(name => editor.Game.Library.Find(name)!.File.Theme).Order());

        float seconds = (Page.Scenes.Count * file.SceneSeconds) + (file.Effects.Count * file.EffectSeconds);

        for (int step = 0; step < (seconds + 5) * StepsPerSecond && tour.IsRunning; step++)
        {
            editor.Play("wait 1 step");

            if (tour.IsRunning && (titles.Count == 0 || titles[^1] != tour.Title))
            {
                titles.Add(tour.Title);
            }
        }

        Assert.False(tour.IsRunning);
        Assert.Equal(Page.Scenes.Count + file.Effects.Count, titles.Count);
    }

    [Theory]
    [InlineData("press control keySpace")]
    [InlineData("press control keyA")]
    [InlineData("press control mouseLeft")]
    public void AnyKeyOrClickEndsTheTour(string stop)
    {
        OpenScenes();
        hand.Click("Play the tour");
        editor.Play("wait 60 steps");
        Assert.True(editor.Game.Tour.IsRunning);

        editor.Play(stop + "\nwait 2 steps");

        Assert.False(editor.Game.Tour.IsRunning);
        Assert.Equal(EditorPage.Scenes, editor.Game.Page);
    }

    [Fact]
    public void TheTourObeysTheSwitchForCalmEffects()
    {
        OpenScenes();
        hand.Click("Calm##scene");
        hand.Click("Play the tour");
        editor.Play("wait 30 steps");

        Assert.True(editor.Game.Tour.Stage!.IsCalm);
    }

    private void OpenScenes()
    {
        hand.Click("pages");
        editor.Play("press key left\npress key left\npress key left\npress key left\npress key right\npress key right\npress key right\nwait 2 steps");
        Assert.Equal(EditorPage.Scenes, editor.Game.Page);
    }
}
