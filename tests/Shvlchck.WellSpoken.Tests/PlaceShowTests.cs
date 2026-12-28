// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Figures;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Showing;
using Shvlchck.Scenes;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>Tests how places change, what happens to the jars, and what is calmer in the calm setting.</summary>
public sealed class PlaceShowTests
{
    private const int StepsPerSecond = 60;
    private const string Jar = "badger of long ago";
    private static readonly GameFiles Files = TestFiles.Game;

    [Fact]
    public void OnlyAnotherPictureComesOutOfTheDark()
    {
        StageShow show = new(Files, StepsPerSecond);
        show.Jump(At("well"), default);

        show.Step(At("well at night"), default);
        Assert.Equal(1f, show.PlaceBrightness.Value);
        Color changing = show.Scenery.GetLight(blend: 1f).Light;
        Play(show, At("well at night"), seconds: 6f);
        Color night = show.Scenery.GetLight(blend: 1f).Light;
        Assert.True(changing.Red > night.Red + 0.1f);
        Assert.Contains(show.Scenery.Things, thing => thing.Name == "moon" && thing.Presence.Value > 0.99f);

        show.Step(At("room"), default);
        Assert.InRange(show.PlaceBrightness.Value, 0f, 0.2f);
        Assert.DoesNotContain(show.Scenery.Things, thing => thing.Name == "moon");
    }

    [Fact]
    public void TheViewTravelsDownTheWellAndIsThereAtOnceAfterAJump()
    {
        StageShow walked = new(Files, StepsPerSecond);
        walked.Jump(At("well"), default);
        walked.Step(At("shaft"), default);
        float first = walked.Scenery.Up.Value;
        Play(walked, At("shaft"), seconds: 8f);
        StageShow jumped = new(Files, StepsPerSecond);
        jumped.Jump(At("shaft"), default);

        Assert.True(first > jumped.Scenery.Up.Value + 100f);
        Assert.Equal(jumped.Scenery.Up.Value, walked.Scenery.Up.Value, tolerance: 1f);
    }

    [Fact]
    public void WhatHappenedDecidesHowAPlaceLooks()
    {
        PlacesFile places = Files.Places;

        Assert.Equal("den", places.FindShown("den", facts: null));
        Assert.Equal("den with two halves", places.FindShown("den", new HashSet<string> { "badger-heard-its-mother" }));
        Assert.Equal("full well", places.FindShown("well at last", new HashSet<string> { "the-badger-knows", "boasted" }));
        Assert.Equal("well at last", places.FindShown("well at last", new HashSet<string> { "boasted" }));
    }

    [Fact]
    public void EveryPlaceIsUsedByTheStory()
    {
        IEnumerable<string> named = Files.Story.Scenes.Values
            .SelectMany(scene => scene.Conversation.Parts.Keys.SelectMany(scene.GetLines))
            .SelectMany(line => line.Directions)
            .Select(direction => direction.ChangePlace)
            .OfType<string>();
        IEnumerable<string> instead = Files.Places.Places.Values.SelectMany(place => place.Instead ?? []).Select(other => other.Place);

        Assert.Equal(Files.Places.Places.Keys.Order(), named.Concat(instead).Append(Files.Stage.TitlePlace).Distinct().Order());
    }

    [Fact]
    public void AJarShinesWithItsVoiceAndIsDarkForeverAfterItBroke()
    {
        Stage closed = At("room at night").After(new StageDirection { Enter = Jar }, Files.Cast.ForScenes);
        Stage open = closed.After(new WellSpokenDirection { Open = Jar }, Files.Cast.ForScenes);
        StageShow show = new(Files, StepsPerSecond);
        show.Jump(closed, default);
        ShownJar jar = show.FindJar(Jar)!;
        Assert.Equal(0f, jar.Glow.Value);
        Assert.Equal(0f, jar.WaxAway.Value);
        float usual = show.Scenery.GetLight(blend: 1f).Light.Red;

        show.Step(open, default);
        Assert.True(show.Scenery.Pieces.Count > 0);
        Play(show, open, seconds: 3f);
        float silent = jar.Glow.Value;
        Play(show, open, seconds: 1f, new FigureSpeech(Jar, null, 1f));
        Assert.Equal(1f, jar.WaxAway.Value, tolerance: 0.01f);
        Assert.InRange(silent, 0.1f, 0.5f);
        Assert.True(jar.Glow.Value > 0.95f);
        Assert.True(show.Scenery.GetLight(blend: 1f).Light.Red < usual * 0.7f);

        Stage left = open.After(new StageDirection { Leave = Jar }, Files.Cast.ForScenes);
        Assert.False(WellSpokenDirection.IsOpen(left, Jar));
        show.Step(left, default);
        Assert.True(jar.IsBroken);
        Play(show, left, seconds: 1f);
        Assert.Equal(0f, jar.Glow.Value, tolerance: 0.01f);
        Assert.NotNull(show.Find(Jar));
        Play(show, left, seconds: 6f);
        Assert.Null(show.Find(Jar));
        Assert.Equal(usual, show.Scenery.GetLight(blend: 1f).Light.Red, tolerance: 0.01f);
    }

    [Fact]
    public void AJarThatIsClosedAgainGoesAwayWhole()
    {
        const string herJar = "heroine in a jar";
        Stage open = At("shaft for her jar")
            .After(new StageDirection { Enter = herJar }, Files.Cast.ForScenes)
            .After(new WellSpokenDirection { Open = herJar }, Files.Cast.ForScenes);
        StageShow show = new(Files, StepsPerSecond);
        show.Jump(open, default);
        ShownJar jar = show.FindJar(herJar)!;
        Assert.Equal(1f, jar.WaxAway.Value);

        Stage closed = open.After(new WellSpokenDirection { Seal = herJar }, Files.Cast.ForScenes);
        Play(show, closed, seconds: 2f);
        Assert.Equal(0f, jar.WaxAway.Value, tolerance: 0.01f);
        Play(show, closed.After(new StageDirection { Leave = herJar }, Files.Cast.ForScenes), seconds: 0.2f);

        Assert.False(jar.IsBroken);
    }

    [Fact]
    public void ACalmPlaceNeitherShakesNorSwaysAndHasLessInItsAir()
    {
        StageShow usual = new(Files, StepsPerSecond);
        StageShow calm = new(Files, StepsPerSecond) { IsCalm = true };
        Stage before = At("bottom").After(new StageDirection { Enter = "smith" }, Files.Cast.ForScenes);
        Stage after = before.After(new StageDirection { ChangePlace = "bottom after the stone" }, Files.Cast.ForScenes);
        float mostShake = 0f;

        foreach (StageShow show in new[] { usual, calm })
        {
            show.Jump(before, default);
            Play(show, before, seconds: 5f, new FigureSpeech("smith"));
        }

        Assert.True(usual.Scenery.Sway.Value > 1f);
        Assert.Equal(0f, calm.Scenery.Sway.Value);

        for (int step = 0; step < StepsPerSecond / 2; step++)
        {
            usual.Step(after, default);
            calm.Step(after, default);
            mostShake = Math.Max(mostShake, usual.Scenery.GetShake(blend: 1f).Length());
            Assert.Equal(0f, calm.Scenery.GetShake(blend: 1f).Length());
        }

        Assert.True(mostShake > 0.5f);
        Assert.Equal(1f, calm.Scenery.GetFlicker(0.5f, number: 1));
        Assert.True(calm.Scenery.Air.Sum(air => air.Cloud.Count) < usual.Scenery.Air.Sum(air => air.Cloud.Count) / 2);
    }

    private static Stage At(string place)
    {
        return Stage.Empty.After(new StageDirection { ChangePlace = place }, Files.Cast.ForScenes);
    }

    private static void Play(StageShow show, Stage stage, float seconds, FigureSpeech speech = default)
    {
        for (int step = 0; step < seconds * StepsPerSecond; step++)
        {
            show.Step(stage, speech);
        }
    }
}
