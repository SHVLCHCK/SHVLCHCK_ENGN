// 261227_code
// 261227_documentation
namespace Shvlchck.Voices.Making;

/// <summary>The buzz of a voice before it goes through the throat. No two of its cycles are the same, as with a person.</summary>
internal struct VocalFolds
{
    /// <summary>How long the pitch takes to get most of the way to a new one, in seconds.</summary>
    private const float PitchGlideSeconds = 0.03f;

    /// <summary>Makes the buzz about as loud at each pitch, and its peaks about 1.</summary>
    private const float PulseSize = 10;

    /// <summary>How much of each new sample is let in. The rest is softened away.</summary>
    private const float Warmth = 0.6f;

    /// <summary>How much more uneven the loudness is than the time.</summary>
    private const float UnevenLoudness = 3;

    private readonly float pitchShare;
    private uint noise;
    private float pitch;
    private float phase;
    private float cycleSpeed = 1;
    private float cycleGain = 1;

    public VocalFolds(in VoiceProfile voice, int samplesPerSecond)
    {
        noise = VoiceMath.Hash(voice.Seed, 0, 0) | 1;
        pitch = PitchTarget = voice.PitchHertz;
        pitchShare = 1 - MathF.Exp(-1 / (PitchGlideSeconds * samplesPerSecond));
    }

    /// <summary>The pitch that the voice glides to, in hertz.</summary>
    public float PitchTarget { get; set; }

    /// <summary>How much air comes through now, from 0 to 1.</summary>
    public float Airflow { get; private set; }

    /// <summary>The buzz now.</summary>
    public float Buzz { get; private set; }

    /// <summary>Goes on by one sample.</summary>
    /// <param name="jitter">How uneven the voice is.</param>
    /// <param name="samplesPerSecond">The sample rate.</param>
    public void Advance(float jitter, int samplesPerSecond)
    {
        pitch += (PitchTarget - pitch) * pitchShare;
        float step = pitch * cycleSpeed / samplesPerSecond;
        phase += step;

        if (phase >= 1)
        {
            phase -= MathF.Floor(phase);
            cycleSpeed = 1 + jitter * GetNoise();
            cycleGain = 1 + UnevenLoudness * jitter * GetNoise();
        }

        float airflow = VoiceMath.GetAirflow(phase);
        float pulse = (airflow - Airflow) / (step * PulseSize) * cycleGain;
        Airflow = airflow;
        Buzz += (pulse - Buzz) * Warmth;
    }

    /// <summary>Gets the next noise. Breath and hiss use the same as the unevenness.</summary>
    public float GetNoise()
    {
        return VoiceMath.GetNoise(ref noise);
    }
}
