// 270101_code
// 270101_documentation
namespace Shvlchck.Audio.Tests;

/// <summary>Voices, sounds that are stopped early, sounds from samples, echoes, and music that makes room for a voice.</summary>
public sealed class SpokenSoundTests
{
    private const int Rate = SoundMixer.SamplesPerSecond;

    /// <summary>Longer than the mixer needs to change a volume without a click.</summary>
    private const int LongEnoughToSettle = Rate / 50;

    private static readonly EchoSettings Hall = new() { Size = 10f, Strength = 0.5f, Seconds = 0.5f };

    private static readonly MusicDip Dip = new() { Volume = 0.5f, SecondsDown = 0.1f, SecondsHeld = 0.05f, SecondsUp = 0.2f };

    private readonly SoundMixer mixer = new();

    [Fact]
    public void AVoiceWithTheRateOfTheSpeakersIsNotChanged()
    {
        float[] samples = CreateTone(count: 1000, hertz: 440f, Rate);
        mixer.PlayVoice(new CountingSound(samples));

        float[] left = GetLeft(Mix(1005));

        Assert.Equal(samples, left[..1000]);
        Assert.Equal([0f, 0f, 0f, 0f, 0f], left[1000..]);
    }

    [Fact]
    public void AVoiceWithFewerSamplesKeepsItsLengthAndItsPitch()
    {
        const int VoiceRate = 22_050;
        mixer.PlayVoice(new CountingSound(CreateTone(count: VoiceRate, hertz: 440f, VoiceRate), VoiceRate));

        float[] left = GetLeft(Mix(Rate));
        float[] wanted = CreateTone(count: Rate, hertz: 440f, Rate);

        Assert.All(Enumerable.Range(10, Rate - 20), index => Assert.Equal(wanted[index], left[index], tolerance: 0.001f));
        Assert.Equal(new float[100], GetLeft(Mix(100)));
    }

    [Fact]
    public void VoicesHaveTheirOwnVolume()
    {
        mixer.VoicesVolume = 0.5f;
        mixer.EffectsVolume = 0f;
        mixer.MusicVolume = 0f;
        mixer.PlayVoice(new CountingSound([0.8f, 0.8f]), volume: 0.5f, pan: 1f);

        Assert.Equal([0f, 0.2f], Mix(1));
    }

    [Fact]
    public void AVoiceSaysHowFarItIs()
    {
        PlayingSound voice = mixer.PlayVoice(new CountingSound(new float[Rate / 2], Rate / 2));

        Assert.Equal(0f, voice.SecondsPlayed);
        Mix(Rate / 4);
        Assert.Equal(0.25f, voice.SecondsPlayed!.Value, tolerance: 0.0001f);
        Mix(Rate);

        Assert.False(voice.IsPlaying);
        Assert.Null(voice.SecondsPlayed);
    }

    [Theory]
    [InlineData(0f, Rate / 100)]
    [InlineData(0.1f, Rate / 10)]
    public void AVoiceThatIsStoppedFadesOutWithoutAClick(float fadeSeconds, int longestFade)
    {
        PlayingSound voice = mixer.PlayVoice(new CountingSound(CreateSteady(0.5f, Rate)));
        Mix(100);

        voice.Stop(fadeSeconds);
        float[] fading = GetLeft(Mix(longestFade + 10));

        Assert.InRange(GetLargestJump(fading), 0f, 0.0025f);
        Assert.Equal(0f, fading[^1]);
        Assert.False(voice.IsPlaying);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StoppingAgainDoesNotChangeTheFade(bool isVoice)
    {
        List<long> stopped = [];
        SoundMixer told = new() { SoundStopped = stopped.Add };
        PlayingSound sound = isVoice
            ? told.PlayVoice(new CountingSound(CreateSteady(0.5f, Rate)))
            : told.PlayEffect(Sound.FromSamples("a", CreateSteady(0.5f, Rate), Rate));
        told.Mix(new float[200]);
        sound.Stop(fadeSeconds: 0.1f);
        told.Mix(new float[Rate / 10]);

        sound.Stop(fadeSeconds: 10f);
        told.Mix(new float[(Rate / 10) + 200]);

        Assert.False(sound.IsPlaying);
        Assert.Single(stopped);
    }

    [Fact]
    public void AnEffectCanBeStoppedEarlyAndOnlyThatOne()
    {
        PlayingSound first = mixer.PlayEffect(Sound.FromSamples("a", CreateSteady(0.5f, Rate), Rate));
        PlayingSound second = mixer.PlayEffect(Sound.FromSamples("b", CreateSteady(0.25f, Rate), Rate));
        Mix(100);

        first.Stop();
        float[] left = GetLeft(Mix(LongEnoughToSettle));

        Assert.Equal(0.25f, left[^1]);
        Assert.False(first.IsPlaying);
        Assert.True(second.IsPlaying);
    }

    [Fact]
    public void StoppingAnOldSoundLeavesTheOneThatTookItsPlace()
    {
        PlayingSound old = mixer.PlayEffect(Sound.FromSamples("a", [0.5f], Rate));
        Mix(10);
        PlayingSound current = mixer.PlayEffect(Sound.FromSamples("b", CreateSteady(0.25f, Rate), Rate));

        old.Stop();
        default(PlayingSound).Stop();

        Assert.Equal(0.25f, GetLeft(Mix(LongEnoughToSettle))[^1]);
        Assert.True(current.IsPlaying);
        Assert.False(default(PlayingSound).IsPlaying);
    }

    [Fact]
    public void OnlyASoundThatIsStoppedBeforeItsEndIsReported()
    {
        List<long> stopped = [];
        List<StartedSound> started = [];
        SoundMixer reporting = new() { SoundStarted = started.Add, SoundStopped = stopped.Add };
        PlayingSound over = reporting.PlayEffect(Sound.FromSamples("a", [0.5f], Rate));
        PlayingSound voice = reporting.PlayVoice(new CountingSound(new float[Rate]));
        reporting.Mix(new float[100]);

        over.Stop();
        voice.Stop();

        Assert.Equal([started[1].Number], stopped);
        Assert.Equal([false, true], started.Select(sound => sound.IsVoice));
    }

    [Fact]
    public void OneVoiceTooManyTakesThePlaceOfTheFirst()
    {
        PlayingSound[] voices =
            [.. Enumerable.Range(0, SoundMixer.MostVoices + 1).Select(_ => mixer.PlayVoice(new CountingSound(new float[Rate])))];

        Assert.False(voices[0].IsPlaying);
        Assert.All(voices[1..], voice => Assert.True(voice.IsPlaying));
    }

    [Fact]
    public void ASoundFromSamplesPlaysThem()
    {
        mixer.PlayEffect(Sound.FromSamples("both sides", [0.1f, 0.2f, 0.3f, 0.4f], Rate, channelCount: 2));

        Assert.Equal([0.1f, 0.2f, 0.3f, 0.4f], Mix(2));
    }

    [Fact]
    public void ASoundFromWrongSamplesIsRefused()
    {
        Assert.Throws<ArgumentException>(() => Sound.FromSamples("a", [], Rate));
        Assert.Throws<ArgumentException>(() => Sound.FromSamples("a", [0f], Rate, channelCount: 2));
        ArgumentException notFinite = Assert.Throws<ArgumentException>(() => Sound.FromSamples("a", [float.NaN], Rate));
        Assert.Contains("not a finite number", notFinite.Message);
        Assert.Throws<ArgumentException>(() => Sound.FromSamples(" ", [0f], Rate));
        Assert.Throws<ArgumentOutOfRangeException>(() => Sound.FromSamples("a", [0f, 0f, 0f], Rate, channelCount: 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => Sound.FromSamples("a", [0f], samplesPerSecond: 10));
    }

    [Fact]
    public void AnEchoGoesOnAfterTheSoundAndThenEnds()
    {
        mixer.PlayEffect(Sound.FromSamples("knock", CreateTone(480, 440f, Rate), Rate), echo: new SoundEcho(Hall));

        float[] knock = Mix(480);
        double early = GetLoudness(Mix(Rate / 10));
        double later = GetLoudness(Mix(Rate / 10));
        Mix(Rate * 2);

        Assert.True(GetLoudness(knock) > early);
        Assert.True(early > later && later > 0d, $"The echo went from {early} to {later}.");
        Assert.All(Mix(1000), sample => Assert.Equal(0f, sample));
    }

    [Fact]
    public void OnlyTheSoundWithTheEchoEchoes()
    {
        SoundEcho echo = new(Hall);
        mixer.PlayEffect(Sound.FromSamples("quiet", CreateSteady(0f, 10), Rate), echo: echo);
        mixer.PlayEffect(Sound.FromSamples("dry", CreateTone(480, 440f, Rate), Rate));

        Mix(480);

        Assert.All(Mix(Rate / 10), sample => Assert.Equal(0f, sample));
    }

    /// <summary>Whatever the place is like, the echo must fade away and stay about as loud as asked for.</summary>
    [Theory]
    [InlineData(0.2f, 0.05f, 1.1d)]
    [InlineData(0.2f, 10f, 1d)]
    [InlineData(5f, 1f, 1.1d)]
    [InlineData(50f, 0.05f, 0.99d)]
    [InlineData(50f, 10f, 1d)]
    public void AnEchoIsNeverMuchLouderThanItsSound(float size, float seconds, double leastLoudness)
    {
        Random random = new(1);
        float[] noise = [.. Enumerable.Range(0, Rate).Select(_ => ((float)random.NextDouble() - 0.5f) * 0.4f)];
        SoundEcho echo = new(new EchoSettings { Size = size, Strength = 1f, Seconds = seconds });
        mixer.PlayEffect(Sound.FromSamples("noise", noise, Rate), volume: 1f, echo: echo);

        double withEcho = GetLoudness(Mix(Rate));
        double alone = GetLoudness(noise);

        Assert.InRange(withEcho, alone * leastLoudness, alone * 1.6d);
    }

    [Fact]
    public void APlaceCanChangeWhileItEchoesWithoutAClick()
    {
        SoundEcho echo = new(Hall);
        mixer.PlayVoice(new CountingSound(CreateTone(Rate * 2, 100f, Rate)), volume: 0.3f, echo: echo);
        float largestJump = GetLargestJump(GetLeft(Mix(Rate / 2)));

        echo.Settings = Hall with { Size = 3f };
        float[] changing = GetLeft(Mix(Rate / 2));

        Assert.InRange(GetLargestJump(changing), 0f, largestJump * 1.5f);
        Assert.Throws<ArgumentOutOfRangeException>(() => echo.Settings = Hall with { Size = 0f });
        Assert.Throws<ArgumentOutOfRangeException>(() => new SoundEcho(Hall with { Seconds = float.NaN }));
    }

    /// <summary>Whoever tries out an echo changes its numbers many times in a row, while the last sound is still heard.</summary>
    [Fact]
    public void AnEchoCanChangeMoreOftenThanThereAreEchoes()
    {
        Sound sound = Sound.FromSamples("a", CreateSteady(0.1f, Rate), Rate);
        SoundEcho echo = new(Hall);

        for (int change = 0; change < 2 * SoundMixer.MostEchoes; change++)
        {
            echo.Settings = Hall with { Size = 10f + change };
            mixer.PlayEffect(sound, echo: echo).Stop(fadeSeconds: 0.1f);
            Assert.True(GetLoudness(Mix(Rate / 20)) > 0d);
        }
    }

    [Fact]
    public void TooManyEchoesAreRefused()
    {
        Sound sound = Sound.FromSamples("a", CreateSteady(0.1f, Rate), Rate);

        for (int count = 0; count < SoundMixer.MostEchoes; count++)
        {
            mixer.PlayEffect(sound, echo: new SoundEcho(Hall));
        }

        Assert.Throws<InvalidOperationException>(() => mixer.PlayEffect(sound, echo: new SoundEcho(Hall)));
    }

    [Fact]
    public void TheMusicGetsQuieterForAVoiceAndComesBackExactly()
    {
        mixer.PlayMusic(new CountingMusic(CreateSteady(0.5f, 200)));
        Mix(100);

        mixer.PlayVoice(new CountingSound(new float[Rate / 2]), musicDip: Dip);
        float[] speaking = GetLeft(Mix(Rate / 2));
        float[] held = GetLeft(Mix(Rate / 25));
        float[] rising = GetLeft(Mix(Rate / 2));

        Assert.InRange(GetLargestJump([.. speaking, .. held, .. rising]), 0f, 0.0025f);
        Assert.Equal(0.25f, speaking[^1]);
        Assert.Equal(0.25f, held[^1]);
        Assert.InRange(rising[Rate / 10], 0.3f, 0.45f);
        Assert.Equal(0.5f, rising[^1]);
    }

    [Fact]
    public void AVoiceThatNobodyHearsLeavesTheMusic()
    {
        mixer.PlayMusic(new CountingMusic(CreateSteady(0.5f, 200)));
        mixer.PlayVoice(new CountingSound(new float[Rate]), volume: 0f, musicDip: Dip);
        mixer.PlayVoice(new CountingSound(new float[Rate]));
        Assert.Equal(0.5f, GetLeft(Mix(Rate / 2))[^1]);

        mixer.VoicesVolume = 0f;
        mixer.PlayVoice(new CountingSound(new float[Rate]), musicDip: Dip);

        Assert.Equal(0.5f, GetLeft(Mix(Rate / 2))[^1]);
    }

    [Fact]
    public void PlayingAndStoppingMakesNoGarbage()
    {
        SoundEcho echo = new(Hall);
        Sound sound = Sound.FromSamples("a", CreateSteady(0.1f, 1000), Rate);
        float[] output = new float[2000];
        PlayAndStop(sound, echo, output);

        long before = GC.GetAllocatedBytesForCurrentThread();

        for (int count = 0; count < 100; count++)
        {
            PlayAndStop(sound, echo, output);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private void PlayAndStop(Sound sound, SoundEcho echo, float[] output)
    {
        PlayingSound playing = mixer.PlayEffect(sound, echo: echo);
        mixer.Mix(output);
        playing.Stop();
        mixer.Mix(output);
    }

    private static float[] CreateSteady(float sample, int count)
    {
        return [.. Enumerable.Repeat(sample, count)];
    }

    private static float[] CreateTone(int count, float hertz, int rate)
    {
        return [.. Enumerable.Range(0, count).Select(index => 0.5f * MathF.Sin(2f * MathF.PI * hertz * index / rate))];
    }

    private float[] Mix(int frames)
    {
        float[] output = new float[frames * SoundMixer.ChannelCount];
        mixer.Mix(output);
        return output;
    }

    private static float[] GetLeft(float[] output)
    {
        return [.. output.Where((_, index) => index % 2 == 0)];
    }

    private static float GetLargestJump(float[] samples)
    {
        return samples.Zip(samples.Skip(1), (first, second) => MathF.Abs(second - first)).Max();
    }

    private static double GetLoudness(float[] samples)
    {
        return Math.Sqrt(samples.Average(sample => (double)sample * sample));
    }
}
