// 261227_code
// 261227_documentation
using static Shvlchck.Voices.Speaking.SpeechSound;
using Shvlchck.Voices.Speaking;

namespace Shvlchck.Voices.Making;

/// <summary>What the mouth and the throat do for a sound. The voice glides from one to the next.</summary>
/// <param name="First">The lowest pitch that rings in the throat, in hertz. The first three tell vowels apart.</param>
/// <param name="Second">The second one.</param>
/// <param name="Third">The third one.</param>
/// <param name="Voicing">How much of the vocal folds is heard, from 0 to 1.</param>
/// <param name="Hiss">How much noise is heard, from 0 to 1.</param>
/// <param name="HissHertz">The pitch of the noise.</param>
/// <param name="Loudness">How loud the vocal folds are, from 0 to 1.</param>
/// <param name="Length">How long the sound is, compared with the voice's own length of a sound.</param>
/// <param name="GlideSeconds">How long the voice takes to get there. Sudden sounds are quicker.</param>
/// <param name="SilentShare">For a sound such as p, the part of it that is silent, at its beginning.</param>
internal readonly record struct SoundTarget(
    float First,
    float Second,
    float Third,
    float Voicing,
    float Hiss,
    float HissHertz,
    float Loudness,
    float Length,
    float GlideSeconds,
    float SilentShare)
{
    /// <summary>In the order of <see cref="SpeechSound"/>.</summary>
    private static readonly SoundTarget[] Targets = [.. Enum.GetValues<SpeechSound>().Select(Create)];

    public static ref readonly SoundTarget Get(SpeechSound sound)
    {
        return ref Targets[(int)sound];
    }

    private static SoundTarget Create(SpeechSound sound)
    {
        return sound switch
        {
            AA => Vowel(730, 1090, 2440),
            AE => Vowel(660, 1720, 2410),
            AH => Vowel(640, 1190, 2390, 1.2f),
            EH => Vowel(530, 1840, 2480),
            IH => Vowel(390, 1990, 2550, 1.2f),
            IY => Vowel(270, 2290, 3010),
            OW => Vowel(570, 840, 2410),
            UH => Vowel(440, 1020, 2240, 1.2f),
            UW => Vowel(300, 870, 2240),
            ER => Vowel(490, 1350, 1690),
            M => Hum(250, 1100, 2200, 0.5f),
            N => Hum(250, 1700, 2600, 0.5f),
            NG => Hum(250, 2000, 2700, 0.5f),
            L => Hum(360, 1300, 2700, 0.8f, 0.9f),
            R => Hum(310, 1060, 1380, 0.8f, 0.9f),
            W => Hum(290, 610, 2150, 0.7f, 0.8f),
            Y => Hum(260, 2070, 3020, 0.7f, 0.7f),
            V => Rush(0.6f, 0.25f, 2500),
            Z => Rush(0.6f, 0.4f, 5500),
            ZH => Rush(0.6f, 0.35f, 3000),
            DH => Rush(0.5f, 0.2f, 3500, 0.8f),
            F => Rush(0, 0.35f, 4000),
            S => Rush(0, 0.45f, 6000),
            SH => Rush(0, 0.6f, 3000),
            TH => Rush(0, 0.2f, 4500),
            H => Rush(0, 0.3f, 1500, 0.8f),
            P => Burst(900, 0, 1500),
            B => Burst(900, 0.5f, 1500),
            T => Burst(1700, 0, 5000),
            D => Burst(1700, 0.5f, 5000),
            K => Burst(1800, 0, 2000),
            _ => Burst(1800, 0.5f, 2000),
        };
    }

    private static SoundTarget Vowel(float first, float second, float third, float length = 1.6f)
    {
        return new SoundTarget(first, second, third, 1, 0, 3000, 1, length, 0.03f, 0);
    }

    private static SoundTarget Hum(float first, float second, float third, float loudness, float length = 1)
    {
        return new SoundTarget(first, second, third, 1, 0, 3000, loudness, length, 0.03f, 0);
    }

    private static SoundTarget Rush(float voicing, float hiss, float hertz, float length = 1.1f)
    {
        return new SoundTarget(300, 1500, 2500, voicing, hiss, hertz, voicing > 0 ? 0.6f : 0.1f, length, 0.02f, 0);
    }

    private static SoundTarget Burst(float second, float voicing, float hertz)
    {
        return new SoundTarget(250, second, 2500, voicing, 0.35f, hertz, voicing > 0 ? 0.5f : 0.1f, 0.8f, 0.012f, 0.6f);
    }
}
