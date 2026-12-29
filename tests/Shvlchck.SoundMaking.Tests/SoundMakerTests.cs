// 261229_code
// 261229_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SoundMaking.Tests;

/// <summary>Plays sounds as a game does, and looks at what would go to the speakers.</summary>
public sealed class SoundMakerTests
{
    private const int PartLength = 960;

    private readonly SoundMixer mixer = new();
    private readonly SoundMaker maker;

    public SoundMakerTests()
    {
        maker = new SoundMaker(mixer);
    }

    [Fact]
    public void AStepIsHeardOnceAndEnds()
    {
        PlayingSound step = maker.Play(CreateRecipe(SoundKind.Step));
        Assert.True(step.IsPlaying);

        Assert.True(Recording.FindPeak(Mix(seconds: 2f)) > 0.02f);
        Assert.False(step.IsPlaying);
        Assert.Equal(0f, Recording.FindPeak(Mix(seconds: 0.1f)));
    }

    [Fact]
    public void TwoStepsInARowAreNeverAlike()
    {
        SoundRecipe recipe = CreateRecipe(SoundKind.Step);
        float[] last = [];

        for (int count = 0; count < 30; count++)
        {
            maker.Play(recipe);
            float[] step = Mix(seconds: 1f);
            Assert.InRange(Recording.Compare(last, step), 0f, 0.8f);
            last = step;
        }
    }

    [Fact]
    public void AGameSoundsTheSameInEachRun()
    {
        Assert.True(PlaySteps(seed: 5).AsSpan().SequenceEqual(PlaySteps(seed: 5)));
        Assert.False(PlaySteps(seed: 5).AsSpan().SequenceEqual(PlaySteps(seed: 6)));

        static float[] PlaySteps(int seed)
        {
            SoundMixer ownMixer = new();
            SoundMaker ownMaker = new(ownMixer, seed);
            ownMaker.Play(CreateRecipe(SoundKind.Step));
            ownMaker.Play(CreateRecipe(SoundKind.Hit));
            float[] output = new float[PartLength * 20];
            ownMixer.Mix(output);
            return output;
        }
    }

    [Fact]
    public void ASoundThatGoesOnStopsOnlyWhenItIsTold()
    {
        OngoingSound rain = maker.Start(CreateRecipe(SoundKind.Rain));
        Assert.True(Recording.FindPeak(Mix(seconds: 5f)) > 0.02f);
        Assert.True(rain.IsPlaying);

        rain.Stop(fadeSeconds: 0.5f);
        Mix(seconds: 0.3f);
        Assert.True(rain.IsPlaying);
        Mix(seconds: 0.4f);
        Assert.False(rain.IsPlaying);
        Assert.Equal(0f, Recording.FindPeak(Mix(seconds: 0.1f)));
    }

    [Theory]
    [InlineData(SoundKind.Rain)]
    [InlineData(SoundKind.Wind)]
    [InlineData(SoundKind.Stream)]
    [InlineData(SoundKind.Waves)]
    [InlineData(SoundKind.Fire)]
    public void StartingAndStoppingDoNotClick(SoundKind kind)
    {
        OngoingSound sound = maker.Start(CreateRecipe(kind));
        float[] beginning = Mix(seconds: 0.02f);
        float largest = Recording.FindLargestJump(Mix(seconds: 4f));
        sound.Stop();
        float[] end = Mix(seconds: 0.1f);

        Assert.InRange(Recording.FindLargestJump(beginning), 0f, largest * 1.1f);
        Assert.InRange(Recording.FindLargestJump(end), 0f, largest * 1.1f);
        Assert.InRange(MathF.Abs(beginning[0]), 0f, 0.01f);
        Assert.Equal(0f, end[^1]);
    }

    [Fact]
    public void WithoutAShareItIsSilentButGoesOn()
    {
        OngoingSound rain = maker.Start(CreateRecipe(SoundKind.Rain), share: 0f);
        Mix(seconds: 0.5f);
        Assert.Equal(0f, Recording.FindPeak(Mix(seconds: 1f)));
        Assert.True(rain.IsPlaying);

        rain.Share = 0.3f;
        Mix(seconds: 1f);
        float little = Recording.FindDecibels(Mix(seconds: 2f));
        rain.Share = 1.5f;
        Mix(seconds: 1f);

        Assert.Equal(1.5f, rain.Share);
        Assert.True(Recording.FindDecibels(Mix(seconds: 2f)) > little + 3f);
    }

    [Fact]
    public void ChangesAfterTheEndTouchNoOtherSound()
    {
        SoundRecipe recipe = CreateRecipe(SoundKind.Rain);
        OngoingSound old = maker.Start(recipe);
        old.Stop();
        Mix(seconds: 0.2f);
        maker.Start(recipe);
        Mix(seconds: 0.2f);

        old.Share = 0f;
        old.Stop();
        Mix(seconds: 1f);

        Assert.True(Recording.FindPeak(Mix(seconds: 1f)) > 0.02f);
    }

    [Fact]
    public void ManyStepsAtOnceLetTheOldestOnesGo()
    {
        SoundRecipe recipe = CreateRecipe(SoundKind.Step);
        List<PlayingSound> steps = [];

        for (int count = 0; count < 60; count++)
        {
            steps.Add(maker.Play(recipe));
            mixer.Mix(new float[64]);
        }

        Assert.True(steps[^1].IsPlaying);
        Assert.False(steps[0].IsPlaying);
        Assert.InRange(steps.Count(step => step.IsPlaying), 1, SoundMaker.MostPlayingOfOneKind + 3);
    }

    [Fact]
    public void ASoundThatIsStartedInEveryStepIsAMistakeThatSaysWhatToDo()
    {
        SoundRecipe recipe = CreateRecipe(SoundKind.Fire);

        for (int count = 0; count < SoundMaker.MostOngoingOfOneKind; count++)
        {
            maker.Start(recipe);
        }

        InvalidOperationException mistake = Assert.Throws<InvalidOperationException>(() => maker.Start(recipe));
        Assert.Contains("Start each one once, not in every step", mistake.Message);
    }

    [Fact]
    public void PlayAndStartAreForDifferentSounds()
    {
        ArgumentException goesOn = Assert.Throws<ArgumentException>(() => maker.Play(CreateRecipe(SoundKind.Rain)));
        ArgumentException playsOnce = Assert.Throws<ArgumentException>(() => maker.Start(CreateRecipe(SoundKind.Step)));

        Assert.Contains("Play it with Start", goesOn.Message);
        Assert.Contains("Play it with Play", playsOnce.Message);
    }

    [Fact]
    public void ImpossibleNumbersAreRefused()
    {
        SoundRecipe step = CreateRecipe(SoundKind.Step);
        SoundRecipe rain = CreateRecipe(SoundKind.Rain);

        Assert.Throws<ArgumentOutOfRangeException>(() => maker.Play(step, volume: 1.5f));
        Assert.Throws<ArgumentOutOfRangeException>(() => maker.Play(step, pan: -2f));
        Assert.Throws<ArgumentOutOfRangeException>(() => maker.Play(step, share: 2.5f));
        Assert.Throws<ArgumentOutOfRangeException>(() => maker.Play(step, distance: float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => maker.Start(rain, share: -1f));
        OngoingSound sound = maker.Start(rain);
        Assert.Throws<ArgumentOutOfRangeException>(() => sound.Share = 3f);
    }

    [Fact]
    public void ADistanceChangesOnlyWhatIsFarAway()
    {
        maker.Play(CreateRecipe(SoundKind.Thunder), distance: 300f);
        float near = Recording.FindBrightness(Mix(seconds: 3f));
        Mix(seconds: 30f);
        maker.Play(CreateRecipe(SoundKind.Thunder), distance: 8000f);

        Assert.True(Recording.FindBrightness(Mix(seconds: 3f)) < near / 2f);
    }

    [Fact]
    public void OtherSoundsOfAGameStayExactlyTheSame()
    {
        Sound beep = new("beep.wav", [0.1f, -0.2f, 0.3f, 0.7f], channelCount: 1, SoundMixer.SamplesPerSecond);
        SoundMixer without = new();
        without.PlayEffect(beep, volume: 0.7f, pan: 0.3f);
        mixer.PlayEffect(beep, volume: 0.7f, pan: 0.3f);
        maker.Start(CreateRecipe(SoundKind.Rain), volume: 0f);
        float[] expected = new float[64];
        float[] output = new float[64];
        without.Mix(expected);
        mixer.Mix(output);

        Assert.Equal(expected, output);
    }

    [Fact]
    public void PlayingAndMixingMakeNoGarbage()
    {
        SoundRecipe[] once = [.. Enum.GetValues<SoundKind>().Where(kind => !SoundRules.GoesOn(kind)).Select(CreateRecipe)];
        OngoingSound[] ongoing = [.. Enum.GetValues<SoundKind>().Where(SoundRules.GoesOn).Select(kind => maker.Start(CreateRecipe(kind)))];
        float[] output = new float[PartLength];

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int count = 0; count < 40; count++)
            {
                foreach (SoundRecipe recipe in once)
                {
                    maker.Play(recipe);
                }

                foreach (OngoingSound sound in ongoing)
                {
                    sound.Share = count / 40f;
                }

                mixer.Mix(output);
            }
        });
    }

    internal static SoundRecipe CreateRecipe(SoundKind kind)
    {
        return new SoundRecipe($"{kind}.json", CreateFile(kind));
    }

    internal static EffectFile CreateFile(SoundKind kind)
    {
        return new EffectFile
        {
            Name = kind.ToString(),
            About = "For tests.",
            Theme = EffectTheme.Sounds,
            Group = "Tests",
            Tags = [],
            Views = [],
            Style = ArtStyleName.Realistic,
            Colors = new Dictionary<string, Color>(),
            Sound = Recording.CreateValues(kind),
        };
    }

    private float[] Mix(float seconds)
    {
        float[] output = new float[(int)(seconds * SoundMixer.SamplesPerSecond) * SoundMixer.ChannelCount];
        mixer.Mix(output);
        return output;
    }
}
