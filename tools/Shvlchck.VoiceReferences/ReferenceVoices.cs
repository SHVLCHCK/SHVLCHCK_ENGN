// 261227_code
// 261227_documentation
using SHVLCHCK.Voice.Core;
using SHVLCHCK.Voice.Synth;

namespace Shvlchck.VoiceReferences;

/// <summary>Voices that use every setting of the editor.</summary>
internal static class ReferenceVoices
{
    /// <summary>The tests apply a feeling with these numbers to "Words", which must sound like "Words, sad".</summary>
    private const float SadPitch = 0.9f;
    private const float SadSpeed = 0.8f;
    private const float SadBreath = 0.2f;

    public static VoiceBank Create()
    {
        VoiceProfile words = VoiceBank.DefaultProfile(VoiceEngine.Formant);
        VoiceProfile murmur = VoiceBank.DefaultProfile(VoiceEngine.Babble);
        VoiceBank bank = new();
        Add(bank, "Words", words);
        Add(bank, "Words, sad", MakeSad(words));
        Add(bank, "Old jar", words with
        {
            BasePitchHertz = 84.5f, Seed = 77, FormantScale = 0.86f, Declination = 0.35f, Accent = 0.2f, Jitter = 0.03f, NoiseFraction = 0.4f,
        });
        Add(bank, "Child", words with
        {
            BasePitchHertz = 290, Seed = -5, FormantScale = 1.4f, PitchVariance = 0.3f, SyllableSeconds = 0.071f, ConsonantHiss = 0.3f,
            Glide = 0.5f,
        });
        Add(bank, "Murmur", murmur);
        Add(bank, "Sine", murmur with { Waveform = VoiceWaveform.Sine, Seed = 9, BasePitchHertz = 180, VowelStrength = 1 });
        Add(bank, "Triangle", murmur with { Waveform = VoiceWaveform.Triangle, Seed = 12345, Glide = 0.9f, VowelStrength = 0 });
        Add(bank, "Sawtooth", murmur with { Waveform = VoiceWaveform.Sawtooth, Seed = 3, NoiseFraction = 0.6f, ConsonantHiss = 0.2f });

        foreach ((string word, string sounds) in PronunciationFixer.CommonWords)
        {
            bank.Pronunciations[word] = sounds;
        }

        return bank;
    }

    private static VoiceProfile MakeSad(VoiceProfile voice)
    {
        return voice with
        {
            BasePitchHertz = voice.BasePitchHertz * SadPitch,
            SyllableSeconds = voice.SyllableSeconds / SadSpeed,
            WordGapSeconds = voice.WordGapSeconds / SadSpeed,
            SentenceGapSeconds = voice.SentenceGapSeconds / SadSpeed,
            NoiseFraction = voice.NoiseFraction + SadBreath,
        };
    }

    private static void Add(VoiceBank bank, string name, VoiceProfile profile)
    {
        bank.Voices.Add(new NamedVoice { Name = name, Profile = profile });
    }
}
