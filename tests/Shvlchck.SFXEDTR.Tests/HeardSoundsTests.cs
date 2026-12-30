// 261230_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>Looks at what the editor lets one hear, in the list of played sounds.</summary>
public sealed class HeardSoundsTests : IDisposable
{
    private readonly HeadlessGame<EffectsEditor> editor =
        HeadlessGame.Start(start => new EffectsEditor(start), screenSize: new ScreenSize(1280, 720));

    private readonly EditorHand hand;

    public HeardSoundsTests()
    {
        hand = new EditorHand(editor);
    }

    private EffectStage Stage => editor.Game.EffectPage.Stage;

    private HeardSounds Sounds => editor.Game.EffectPage.Sounds;

    private IEnumerable<PlayedSound> GoingOn => editor.PlayedSounds.Where(sound => sound.IsLoop && sound.StoppedStep is null);

    public void Dispose()
    {
        editor.Dispose();
    }

    [Fact]
    public void RainIsHeardOnceWhileItIsSeen()
    {
        Open("effects/weather-and-sky/downpour.json");
        editor.Play("wait 200 steps");

        Assert.Equal("Downpour", Assert.Single(GoingOn).File);
        Assert.True(Sounds.Ongoing!.IsPlaying);
        Assert.False(Stage.ShowsTones);
    }

    [Fact]
    public void PauseTheSwitchAndAnotherPageMakeItSilent()
    {
        Open("effects/sounds/steady-rain.json");
        editor.Play("wait 10 steps");

        foreach (string button in (string[])["Pause", "Sound"])
        {
            hand.Click(button);
            editor.Play("wait 20 steps");
            Assert.Null(Sounds.Ongoing);
            Assert.Empty(GoingOn);
            hand.Click(button);
            editor.Play("wait 20 steps");
            Assert.Single(GoingOn);
        }

        Assert.True(editor.Game.Screen.GiveKeyboardTo("pages"));
        editor.Play("move mouse to 640 14\npress key left\nwait 20 steps");
        Assert.Equal(EditorPage.Sounds, editor.Game.Page);
        Assert.Empty(GoingOn);
    }

    [Fact]
    public void AnotherEffectTakesThePlaceOfTheSound()
    {
        Open("effects/sounds/steady-rain.json");
        editor.Play("wait 30 steps");
        Open("effects/sounds/howling-wind.json");
        editor.Play("wait 30 steps");

        Assert.Equal("Howling wind", Assert.Single(GoingOn).File);
    }

    [Fact]
    public void ManyFastChangesNeverBeginTooManySounds()
    {
        Open("effects/sounds/steady-rain.json");

        for (int count = 0; count < 60; count++)
        {
            string changed = EffectEdits.SetMultiplier(hand.Document.History.Current, "strength", 0.5f + (count * 0.01f));
            hand.Document.History.Change("Strength", changed);
            editor.Play("wait 1 step");
        }

        editor.Play("wait 30 steps");
        Assert.Single(GoingOn);
        Assert.InRange(editor.PlayedSounds.Count, 3, 8);
    }

    [Fact]
    public void AStepIsHeardAgainAndAgainWithItsPicture()
    {
        Open("effects/sounds/step-on-gravel.json");
        editor.Play("wait 400 steps");

        Assert.True(Stage.ShowsTones);
        Assert.Equal(BackdropKind.Tones, Stage.Backdrop);
        Assert.True(editor.PlayedSounds.Count(sound => sound.File == "Step on gravel") >= 3);
        Assert.Empty(GoingOn);
    }

    [Fact]
    public void EveryFootprintHasItsStep()
    {
        Open("effects/nature-and-ground/footprints-in-snow.json");
        int before = editor.PlayedSounds.Count;
        editor.Play("wait 400 steps");

        Assert.InRange(editor.PlayedSounds.Count - before, 5, 40);
        Assert.All(editor.PlayedSounds, sound => Assert.Equal("Footprints in snow", sound.File));
    }

    [Fact]
    public void ThunderOfAStormIsHeardWithItsRain()
    {
        Open("effects/weather-and-sky/thunderstorm.json");
        editor.Play("wait 1500 steps");

        Assert.Contains(editor.PlayedSounds, sound => sound.File == "effects/sounds/thunder-over-the-hills.json");
        Assert.Equal("Thunderstorm", Assert.Single(GoingOn).File);
    }

    [Fact]
    public void GustsThatAreSeenAreHeard()
    {
        Open("effects/weather-and-sky/gusts.json");
        List<float> shares = [];

        for (int count = 0; count < 60; count++)
        {
            editor.Play("wait 10 steps");
            shares.Add(Sounds.Ongoing!.Share);
        }

        Assert.True(shares.Max() > shares.Min() + 0.2f);
    }

    [Fact]
    public void OnlySoundsThatPlayOnceCanBeNamed()
    {
        IReadOnlyList<string> names = hand.SoundNames;

        Assert.Contains("effects/sounds/near-thunder.json", names);
        Assert.DoesNotContain("effects/sounds/steady-rain.json", names);
        Assert.Contains(names, name => name.EndsWith(".wav", StringComparison.Ordinal));
    }

    [Fact]
    public void TheGroundOfASoundCanBeChosen()
    {
        Open("effects/sounds/steady-rain.json");
        hand.GoTo(EditingWay.Parts);
        hand.Choose("On", 1);
        Assert.Equal(SoundRules.Get(SoundKind.Rain).Grounds[0], hand.File.Sound!.Ground);

        hand.Choose("On", 0);
        Assert.Null(hand.File.Sound!.Ground);
    }

    [Fact]
    public void APictureThatPlaysMakesNoGarbage()
    {
        Open("effects/sounds/steady-rain.json");
        editor.Play("wait 60 steps");

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 60; step++)
            {
                Stage.Step(speed: 1f);
                Sounds.Step(Stage);
            }
        });
    }

    private void Open(string name)
    {
        editor.Game.Open(editor.Game.Library.Find(name)!);
        editor.Play("wait 1 step");
    }
}
