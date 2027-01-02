// 270101_code
// 261228_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Voices.Tests;

/// <summary>Speaks through the mixer, and follows the voice.</summary>
public sealed class SpeechPlayerTests
{
    private const string Line = "Who - \"are you\", friend?";

    private readonly SoundMixer mixer = new();
    private readonly VoiceBank bank = ReferenceVoices.Load();
    private readonly SpeechPlayer player;

    public SpeechPlayerTests()
    {
        player = new SpeechPlayer(mixer, bank);
    }

    [Fact]
    public void NobodySpeaksAtFirst()
    {
        Assert.False(player.IsSpeaking);
        Assert.Equal(0f, player.SecondsSpoken);
        Assert.Equal(0f, player.MouthOpenness);
        Assert.Equal(0, player.CharactersBegun);
        player.Stop();
    }

    [Theory]
    [InlineData(ReferenceVoices.Words)]
    [InlineData(ReferenceVoices.Murmur)]
    public void WordsBeginOneAfterAnother(string voice)
    {
        player.Say(voice, Line);

        string[] words = [.. player.Words.ToArray().Select(word => Line[word.Start..word.End])];
        float[] times = [.. player.Words.ToArray().Select(word => word.Seconds)];

        Assert.Equal(["Who", "-", "\"are", "you\",", "friend?"], words);
        Assert.Equal(0f, times[0]);
        Assert.Equal(times.Order(), times);
        Assert.Equal(times.Distinct(), times);
        Assert.InRange(times[^1], 0f, player.LineSeconds);
    }

    [Fact]
    public void AWordBeginsWhereItsSoundDoes()
    {
        // The same words alone take the same time up to there.
        const string Beginning = "you want ";
        player.Say(ReferenceVoices.Words, Beginning + "to");

        float[] whole = ReferenceVoices.Render(bank, ReferenceVoices.Words, Beginning + "to");
        int start = (int)MathF.Round(player.Words[2].Seconds * 22_050);

        // A short pause of nearly silence is before the word, and the voice is after it.
        Assert.InRange(GetLoudness(whole.AsSpan(start - 200, 200)), 0f, 0.01f);
        Assert.InRange(GetLoudness(whole.AsSpan(start + 1500, 1000)), 0.02f, 1f);
    }

    [Fact]
    public void TheTextFollowsTheVoice()
    {
        player.Say(ReferenceVoices.Words, Line);
        List<int> shown = [player.CharactersBegun];

        while (player.IsSpeaking)
        {
            Mix(seconds: 0.01f);

            if (player.CharactersBegun != shown[^1])
            {
                shown.Add(player.CharactersBegun);
            }
        }

        Assert.Equal([3, 5, 10, 16, 24], shown);
        Assert.Equal(5, player.WordsBegun);
        Assert.Equal(player.LineSeconds, player.SecondsSpoken);
    }

    [Fact]
    public void TheMouthOpensForVowelsAndClosesInPauses()
    {
        const string Text = "papa, papa";
        player.Say(ReferenceVoices.Words, Text);
        float secondWord = player.Words[1].Seconds;
        List<float> openness = [];
        float inPause = 1f;

        while (player.IsSpeaking)
        {
            openness.Add(player.MouthOpenness);
            inPause = player.SecondsSpoken < secondWord ? player.MouthOpenness : inPause;
            Mix(seconds: 0.005f);
        }

        Assert.Equal(0f, openness[0]);
        Assert.Equal(0f, inPause);
        Assert.InRange(openness.Max(), 0.5f, 1f);
        Assert.InRange(openness[^1], 0f, 0.1f);
        Assert.Equal(0f, player.MouthOpenness);
        Assert.All(openness.Zip(openness.Skip(1)), pair => Assert.InRange(Math.Abs(pair.First - pair.Second), 0f, 0.25f));
        Assert.Equal(4, CountOpenings(openness));
    }

    [Fact]
    public void StoppingFadesOutAndShowsTheWholeText()
    {
        player.Say(ReferenceVoices.Words, Line);
        Mix(seconds: 0.3f);

        player.Stop(fadeSeconds: 0.1f);

        Assert.False(player.IsSpeaking);
        Assert.Equal(Line.Length, player.CharactersBegun);
        Assert.Equal(0f, player.MouthOpenness);
        Assert.Contains(Mix(seconds: 0.05f), sample => sample != 0f);
        Mix(seconds: 0.1f);
        Assert.DoesNotContain(Mix(seconds: 0.1f), sample => sample != 0f);
    }

    [Fact]
    public void StoppingAgainDoesNotMakeTheEndLonger()
    {
        player.Say(ReferenceVoices.Words, Line);
        Mix(seconds: 0.3f);
        player.Stop(fadeSeconds: 0.1f);
        Mix(seconds: 0.05f);

        player.Stop(fadeSeconds: 10f);

        Mix(seconds: 0.07f);
        Assert.DoesNotContain(Mix(seconds: 0.1f), sample => sample != 0f);
    }

    /// <summary>Otherwise somebody would speak over the end of their own last line.</summary>
    [Fact]
    public void ANewLineHurriesTheSlowEndOfTheOneBefore()
    {
        player.Say(ReferenceVoices.Words, Line);
        Mix(seconds: 0.3f);
        player.Stop(fadeSeconds: 10f);

        player.Say(ReferenceVoices.Words, "");

        Mix(seconds: 0.02f);
        Assert.DoesNotContain(Mix(seconds: 0.1f), sample => sample != 0f);
    }

    [Fact]
    public void ANewLineReplacesTheOneBefore()
    {
        // More lines at once than the player has, so that one of them has to end early.
        for (int count = 0; count < 10; count++)
        {
            player.Say(ReferenceVoices.Words, Line);
            Mix(seconds: 0.002f);
        }

        player.Say(ReferenceVoices.Murmur, "Hm.");

        Assert.Equal(1, player.Words.Length);
        Mix(seconds: 0.01f);
        Mix(player.LineSeconds);
        Assert.False(player.IsSpeaking);
        Assert.DoesNotContain(Mix(seconds: 0.1f), sample => sample != 0f);
    }

    [Fact]
    public void SilenceTakesAsLongAsTheVoice()
    {
        float seconds = bank.MeasureSeconds(ReferenceVoices.Words, Line);
        player.Mode = VoiceMode.Silent;
        player.Say(ReferenceVoices.Words, Line);

        Assert.DoesNotContain(Mix(seconds - 0.01f), sample => sample != 0f);
        Assert.True(player.IsSpeaking);
        Mix(seconds: 0.02f);
        Assert.False(player.IsSpeaking);
    }

    [Fact]
    public void AnEmptyLineIsOverAtOnce()
    {
        player.Say(ReferenceVoices.Words, "");
        Mix(seconds: 0.001f);

        Assert.False(player.IsSpeaking);
        Assert.Equal(0f, player.LineSeconds);
    }

    [Fact]
    public void ALineOfAnyLengthCanBeSpoken()
    {
        string text = string.Concat(Enumerable.Repeat("well ", 400));
        player.Say(ReferenceVoices.Words, text);

        Assert.Equal(400, player.Words.Length);
        Mix(seconds: 0.1f);
        Assert.Equal(4, player.CharactersBegun);
    }

    [Theory]
    [InlineData(ReferenceVoices.Words)]
    [InlineData(ReferenceVoices.Murmur)]
    public void SpeakingMakesNoGarbage(string voice)
    {
        float[] output = new float[960];
        Feeling feeling = new() { Pitch = 1.1f };
        float sum = 0;

        GarbageCheck.AssertMakesNone(() =>
        {
            player.Say(voice, Line, feeling);

            for (int step = 0; step < 20; step++)
            {
                mixer.Mix(output);
                sum += player.MouthOpenness + player.CharactersBegun;
            }
        });

        Assert.NotEqual(0f, sum);
    }

    private float[] Mix(float seconds)
    {
        float[] output = new float[(int)(seconds * SoundMixer.SamplesPerSecond) * 2];
        mixer.Mix(output);
        return output;
    }

    private static float GetLoudness(ReadOnlySpan<float> samples)
    {
        float sum = 0;

        foreach (float sample in samples)
        {
            sum += sample * sample;
        }

        return MathF.Sqrt(sum / samples.Length);
    }

    private static int CountOpenings(List<float> openness)
    {
        const float HalfOpen = 0.3f;
        return openness.Zip(openness.Skip(1)).Count(pair => pair.First < HalfOpen && pair.Second >= HalfOpen);
    }
}
