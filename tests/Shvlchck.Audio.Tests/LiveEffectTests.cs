// 261229_code
// 261229_documentation
namespace Shvlchck.Audio.Tests;

/// <summary>Plays effects that are made while they play.</summary>
public sealed class LiveEffectTests
{
    private const int Rate = SoundMixer.SamplesPerSecond;

    /// <summary>Longer than the mixer needs to change a volume without a click.</summary>
    private const int LongEnoughToSettle = Rate / 50;

    private readonly SoundMixer mixer = new();

    [Fact]
    public void OneThatEndsPlaysExactlyAsItIsMade()
    {
        PlayingSound sound = mixer.PlayEffect(new CountingEffect(0.1f, -0.2f, pairs: 3));
        Assert.True(sound.IsPlaying);

        Assert.Equal([0.1f, -0.2f, 0.1f, -0.2f, 0.1f, -0.2f, 0f, 0f], Mix(pairs: 4));
        Assert.False(sound.IsPlaying);
    }

    [Fact]
    public void VolumesAndPanChangeIt()
    {
        mixer.EffectsVolume = 0.5f;
        mixer.PlayEffect(new CountingEffect(0.8f, 0.8f, pairs: 1), volume: 0.5f, pan: -0.5f);

        Assert.Equal([0.2f, 0.1f], Mix(pairs: 1).Select(sample => MathF.Round(sample, 4)));
    }

    [Fact]
    public void OneThatGoesOnComesInAndFadesOutWithoutAClick()
    {
        PlayingSound sound = mixer.PlayEffect(new CountingEffect(0.5f, 0.5f));
        float[] beginning = Mix(LongEnoughToSettle);
        Assert.InRange(beginning[0], 0f, 0.002f);
        Assert.Equal(0.5f, beginning[^1], tolerance: 0.0001f);

        sound.Stop();
        Assert.True(sound.IsPlaying);
        Assert.True(sound.IsStopping);
        float[] end = Mix(LongEnoughToSettle);
        Assert.InRange(FindLargestJump(end), 0f, 0.002f);
        Assert.Equal(0f, end[^1]);
        Assert.False(sound.IsPlaying);
    }

    [Fact]
    public void ALongFadeTakesItsTime()
    {
        PlayingSound sound = mixer.PlayEffect(new CountingEffect(0.5f, 0.5f));
        Mix(LongEnoughToSettle);
        sound.Stop(fadeSeconds: 1f);

        Assert.InRange(Mix(Rate / 2)[^1], 0.1f, 0.4f);
        Assert.Equal(0f, Mix(Rate)[^1]);
    }

    [Fact]
    public void OneTooManyTakesThePlaceOfTheOldestThatEndsByItself()
    {
        PlayingSound rain = mixer.PlayEffect(new CountingEffect(0f, 0f));
        PlayingSound oldest = mixer.PlayEffect(new CountingEffect(0f, 0f, pairs: Rate));

        for (int count = 2; count < SoundMixer.MostLiveEffects; count++)
        {
            mixer.PlayEffect(new CountingEffect(0f, 0f, pairs: Rate));
        }

        PlayingSound newest = mixer.PlayEffect(new CountingEffect(0f, 0f, pairs: Rate));

        Assert.True(rain.IsPlaying);
        Assert.False(oldest.IsPlaying);
        Assert.True(newest.IsPlaying);
    }

    [Fact]
    public void TooManyThatGoOnAreAMistakeThatSaysWhatToDo()
    {
        for (int count = 0; count < SoundMixer.MostLiveEffects; count++)
        {
            mixer.PlayEffect(new CountingEffect(0f, 0f));
        }

        InvalidOperationException mistake =
            Assert.Throws<InvalidOperationException>(() => mixer.PlayEffect(new CountingEffect(0f, 0f, pairs: 1)));
        Assert.Contains("Start each one once, not in every step", mistake.Message);
    }

    [Fact]
    public void TheyDoNotTakePlacesFromSoundsOfFiles()
    {
        Sound file = new("test.wav", [0.25f, 0.25f], channelCount: 1, Rate);
        PlayingSound first = mixer.PlayEffect(file);

        for (int count = 0; count < SoundMixer.MostLiveEffects; count++)
        {
            mixer.PlayEffect(new CountingEffect(0f, 0f, pairs: 1));
        }

        Assert.True(first.IsPlaying);
        Assert.Equal(0.25f, Mix(pairs: 1)[0]);
    }

    [Fact]
    public void ImpossibleNumbersAreRefused()
    {
        CountingEffect effect = new(0f, 0f);

        Assert.Throws<ArgumentNullException>(() => mixer.PlayEffect((LiveEffect)null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => mixer.PlayEffect(effect, volume: 1.1f));
        Assert.Throws<ArgumentOutOfRangeException>(() => mixer.PlayEffect(effect, pan: float.NaN));
    }

    [Fact]
    public void ItIsToldWhenItStarts()
    {
        List<StartedSound> started = [];
        SoundMixer told = new() { SoundStarted = started.Add };

        told.PlayEffect(new CountingEffect(0f, 0f), volume: 0.5f, pan: 0.25f);
        told.PlayEffect(new CountingEffect(0f, 0f, pairs: 1));

        Assert.Equal(
            [
                new StartedSound("tester.json", IsMusic: false, Volume: 0.5f, Pan: 0.25f, Pitch: 1f) { IsLoop = true, Number = 1 },
                new StartedSound("tester.json", IsMusic: false, Volume: 1f, Pan: 0f, Pitch: 1f) { Number = 2 },
            ],
            started);
    }

    private static float FindLargestJump(float[] samples)
    {
        return Enumerable.Range(1, samples.Length - 1).Max(index => MathF.Abs(samples[index] - samples[index - 1]));
    }

    private float[] Mix(int pairs)
    {
        float[] output = new float[pairs * SoundMixer.ChannelCount];
        mixer.Mix(output);
        return output;
    }
}
