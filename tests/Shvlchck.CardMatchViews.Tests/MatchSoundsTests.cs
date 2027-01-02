// 270102_code
// 270102_documentation
using Shvlchck.Audio;
using Shvlchck.CardMatches;
using Shvlchck.CardMatches.Tests;
using Shvlchck.Core;
using Shvlchck.Graphics.Tests;

namespace Shvlchck.CardMatchViews.Tests;

/// <summary>When the sounds of a match are heard, which ones, and how many at once.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class MatchSoundsTests : IDisposable
{
    private const string Knock = """{ "plays": [{ "sound": "knock" }] }""";

    private readonly GraphicsCard graphicsCard;
    private readonly TestEffects files = new();
    private readonly TestMatch game = new();
    private readonly List<StartedSound> started = [];
    private readonly List<long> stopped = [];
    private readonly SoundMixer mixer;

    public MatchSoundsTests(GraphicsCard graphicsCard)
    {
        this.graphicsCard = graphicsCard;
        mixer = new SoundMixer { SoundStarted = started.Add, SoundStopped = stopped.Add };
    }

    public void Dispose()
    {
        files.Dispose();
    }

    [Fact]
    public void ASoundIsHeardInTheStepInWhichItsEffectBegins()
    {
        using TestShow shown = Begin(files.LoadWithSounds(
            """{ "shows": [{ "effect": "ring", "at": "card", "wait": 0.5 }], "plays": [{ "sound": "knock", "at": "card", "wait": 0.5 }] }"""));
        game.PutOnTable(0, "wolf");

        shown.StepUntil(() => shown.Show.EffectCount > 0 || started.Count > 0);

        Assert.Equal(1, shown.Show.EffectCount);
        Assert.Single(started);
    }

    [Fact]
    public void AGroupHasSoundsOfItsOwnAndTheOthersShareTheUsualOnes()
    {
        using TestShow shown = Begin(files.LoadWithSounds(Knock));
        PutOnTableAndWait(shown, "giant");
        PutOnTableAndWait(shown, "wolf");
        PutOnTableAndWait(shown, "bear");

        Assert.Equal("crackle.wav", started[0].File);
        Assert.Equal(["knock.wav", "tap.wav"], started.Skip(1).Select(sound => sound.File).Order());
        Assert.All(started, sound => Assert.Equal(0.5f, sound.Volume));
        Assert.All(started, sound => Assert.InRange(sound.Pitch, 0.9f, 1.1f));
        Assert.Equal(3, started.Select(sound => sound.Pitch).Distinct().Count());
    }

    [Theory]
    [InlineData("", 0f, 0.5f)]
    [InlineData("\"at\": \"player\", ", -0.8f, 0.5f)]
    [InlineData("\"volume\": 0.5, ", 0f, 0.25f)]
    public void ASoundIsHeardWhereItIsAndAsLoudAsTheFileSays(string more, float pan, float volume)
    {
        using TestShow shown = Begin(files.LoadWithSounds($$"""{ "plays": [{ {{more}} "sound": "knock" }] }"""));
        PutOnTableAndWait(shown, "wolf");

        StartedSound sound = Assert.Single(started);
        Assert.Equal(pan, sound.Pan, 0.001f);
        Assert.Equal(volume, sound.Volume, 0.001f);
    }

    [Theory]
    [InlineData("\"side\": \"own\"", 1)]
    [InlineData("\"side\": \"other\"", 0)]
    [InlineData("\"kinds\": [\"creature\"]", 1)]
    [InlineData("\"kinds\": [\"trick\"]", 0)]
    [InlineData("\"grades\": [\"rare\"]", 0)]
    [InlineData("\"tokens\": true", 0)]
    public void ASoundIsHeardOnlyWhenItsConditionsFit(string condition, int expected)
    {
        using TestShow shown = Begin(files.LoadWithSounds($$"""{ "plays": [{ "sound": "knock", {{condition}} }] }"""));
        PutOnTableAndWait(shown, "wolf");

        Assert.Equal(expected, started.Count);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void DamageInAFightCanSoundDifferent(bool inFight, int expected)
    {
        int bear = game.PutOnTable(0, "bear");
        string beat = $$"""{ "plays": [{ "sound": "horn", "inFight": {{(inFight ? "true" : "false")}} }] }""";
        using TestShow shown = Begin(files.LoadWithSounds(beat, happened: "playerDamaged"));

        game.Fight(bear);
        shown.StepUntilQuiet();

        Assert.Equal(expected, started.Count);
    }

    [Fact]
    public void TheSameSoundIsNotHeardTwiceInTheSameMoment()
    {
        using TestShow shown = Begin(files.LoadWithSounds(Knock));
        game.PutOnTable(0, "wolf");
        game.PutOnTable(0, "bear");
        game.PutOnTable(0, "giant");
        shown.StepUntilQuiet();

        // The two of the same group are one sound.
        Assert.Equal(2, started.Count);
        PutOnTableAndWait(shown, "mouse");
        Assert.Equal(3, started.Count);
    }

    [Fact]
    public void WhenAllPlacesAreTakenOnlyAMoreImportantSoundIsHeard()
    {
        MatchSounds sounds = files.LoadSounds(files.LoadWithSounds(Knock, "\"most\": 3", "\"most\": 1"), mixer);

        Assert.True(sounds.Play("knock"));
        Assert.False(sounds.Play("knock", "ash"));
        Assert.Empty(stopped);
        Assert.True(sounds.Play("horn"));
        Assert.Equal(started[0].Number, Assert.Single(stopped));
        Assert.Equal(1, sounds.PlayingCount);

        sounds.Step(0.4f);
        Assert.False(sounds.Play("knock"));
        sounds.Step(0.2f);
        Assert.Equal(0, sounds.PlayingCount);
        Assert.True(sounds.Play("knock"));
    }

    [Theory]
    [InlineData("", false, 0)]
    [InlineData(", \"evenWhenSkipped\": true", false, 1)]
    [InlineData(", \"evenWhenSkipped\": true, \"wait\": 1", true, 1)]
    [InlineData(", \"wait\": 1", true, 0)]
    public void WhatIsSkippedIsSilentUnlessTheFileSaysOtherwise(string more, bool hasBegun, int expected)
    {
        using TestShow shown = Begin(files.LoadWithSounds($$"""{ "plays": [{ "sound": "horn"{{more}} }] }"""));
        game.PutOnTable(0, "wolf");

        if (hasBegun)
        {
            shown.Show.Step();
        }

        shown.Show.Finish();
        Assert.Equal(expected, started.Count);
        shown.StepUntilQuiet();
        Assert.Equal(expected, started.Count);
    }

    /// <summary>A game leaves a match in the middle, such as for its title.</summary>
    [Fact]
    public void ClearingAShowIsSilent()
    {
        using TestShow shown = Begin(files.LoadWithSounds("""{ "plays": [{ "sound": "horn", "evenWhenSkipped": true }] }"""));
        game.PutOnTable(0, "wolf");

        shown.Show.Clear();

        Assert.Empty(started);
    }

    [Fact]
    public void AGameWithoutSoundsIsSilent()
    {
        MatchEffects effects = files.Load();
        MatchSounds sounds = files.LoadSounds(effects, mixer);
        using TestShow shown = Begin(effects);
        PutOnTableAndWait(shown, "wolf");

        Assert.False(sounds.Play("knock"));
        Assert.Empty(started);
    }

    [Fact]
    public void AnUnknownSoundIsNamed()
    {
        MatchSounds sounds = files.LoadSounds(files.LoadWithSounds(Knock), mixer);
        ArgumentException exception = Assert.Throws<ArgumentException>(() => sounds.Play("bell"));
        Assert.Contains("no sound 'bell'. It has these: knock, horn.", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AWholeMatchStaysWithinItsLimit()
    {
        MatchEffects effects = files.LoadWithSounds(Knock, "\"most\": 3", "\"most\": 2");
        MatchSounds sounds = files.LoadSounds(effects, mixer);
        CardMatch match = RandomMatches.Begin(2);
        using TestShow shown = new(match, effects, graphicsCard.Device, sounds);
        RandomNumbers random = new(2);

        while (!match.IsOver && match.Turn < 30)
        {
            match.Do(RandomMatches.Choose(match, random));
            shown.StepUntil(() =>
            {
                Assert.InRange(sounds.PlayingCount, 0, 2);
                return !shown.Show.IsShowing;
            });
        }

        Assert.NotEmpty(started);
    }

    private TestShow Begin(MatchEffects effects)
    {
        return new TestShow(game.Match, effects, graphicsCard.Device, files.LoadSounds(effects, mixer));
    }

    private void PutOnTableAndWait(TestShow shown, string card)
    {
        game.PutOnTable(0, card);
        shown.StepUntilQuiet();
    }
}
