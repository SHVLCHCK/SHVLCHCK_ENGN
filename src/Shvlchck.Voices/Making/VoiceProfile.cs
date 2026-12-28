// 261227_code
// 261227_documentation
using Shvlchck.Voices.Files;

namespace Shvlchck.Voices.Making;

/// <summary>The numbers of a voice.</summary>
internal readonly record struct VoiceProfile
{
    private const float LowestPitch = 40;
    private const float HighestPitch = 2000;
    private const float ShortestSound = 0.02f;
    private const float LongestSound = 1;
    private const float LongestPause = 2;

    /// <summary>Whether it says real words. Otherwise it murmurs.</summary>
    public required bool SpeaksWords { get; init; }

    public required int Seed { get; init; }

    public required float PitchHertz { get; init; }

    public required float PitchVariance { get; init; }

    /// <summary>How far the pitch bends in a murmur, or rises in a question.</summary>
    public required float Glide { get; init; }

    /// <summary>The length of a letter when it murmurs, and of a sound of the length 1 when it says words.</summary>
    public required float SoundSeconds { get; init; }

    public required float WordGapSeconds { get; init; }

    public required float SentenceGapSeconds { get; init; }

    public required VoiceWaveform Waveform { get; init; }

    public required float VowelStrength { get; init; }

    public required float Breath { get; init; }

    public required float ThroatScale { get; init; }

    public required float Jitter { get; init; }

    public required float Volume { get; init; }

    public required float ConsonantHiss { get; init; }

    public required float Declination { get; init; }

    public required float Accent { get; init; }

    /// <summary>Changes the pitch, the speed and the breath. The volume is not part of the voice's sound, so the line changes it.</summary>
    public VoiceProfile With(Feeling feeling)
    {
        float speed = feeling.Speed ?? 1;
        return this with
        {
            PitchHertz = Math.Clamp(PitchHertz * (feeling.Pitch ?? 1), LowestPitch, HighestPitch),
            SoundSeconds = Math.Clamp(SoundSeconds / speed, ShortestSound, LongestSound),
            WordGapSeconds = Math.Clamp(WordGapSeconds / speed, 0, LongestPause),
            SentenceGapSeconds = Math.Clamp(SentenceGapSeconds / speed, 0, LongestPause),
            Breath = Math.Clamp(Breath + (feeling.Breath ?? 0), 0, 1),
        };
    }
}
