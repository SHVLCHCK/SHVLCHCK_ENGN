// 261227_code
// 261227_documentation
using Shvlchck.Voices.Files;

namespace Shvlchck.Voices.Making;

/// <summary>The small calculations that both ways of speaking use.</summary>
internal static class VoiceMath
{
    /// <summary>The part of a cycle in which the vocal folds open, and the part in which they shut.</summary>
    private const float Opening = 0.4f;

    private const float Closing = 0.16f;

    /// <summary>Gets the height of a wave.</summary>
    /// <param name="waveform">Its shape.</param>
    /// <param name="phase">How far through its cycle, from 0 up to but not including 1.</param>
    public static float GetWave(VoiceWaveform waveform, float phase)
    {
        return waveform switch
        {
            VoiceWaveform.Sine => MathF.Sin(2 * MathF.PI * phase),
            VoiceWaveform.Triangle => 4 * MathF.Abs(phase - 0.5f) - 1,
            VoiceWaveform.Square => phase < 0.5f ? 0.6f : -0.6f,
            _ => 2 * phase - 1,
        };
    }

    /// <summary>
    /// Gets how much air the vocal folds let through, from 0 to 1. They open slowly, shut quickly and stay shut for the rest of the
    /// cycle. That sounds much softer than a plain sawtooth.
    /// </summary>
    public static float GetAirflow(float phase)
    {
        if (phase < Opening)
        {
            return 0.5f * (1 - MathF.Cos(MathF.PI * phase / Opening));
        }

        return phase < Opening + Closing ? MathF.Cos(MathF.PI * 0.5f * (phase - Opening) / Closing) : 0;
    }

    /// <summary>Gets a number from -1 to 1 from 16 random bits.</summary>
    public static float ToUnit(uint bits)
    {
        return bits / 32767.5f - 1;
    }

    /// <summary>Makes bits that look random, and are the same whenever the numbers are.</summary>
    public static uint Hash(int seed, int index, int value)
    {
        uint hash = (uint)seed * 0x9E3779B1u ^ (uint)index * 0x85EBCA6Bu ^ (uint)value * 0xC2B2AE35u;
        hash ^= hash >> 15;
        hash *= 0x2C1B3C6Du;
        hash ^= hash >> 12;
        hash *= 0x297A2D39u;
        hash ^= hash >> 15;
        return hash;
    }

    /// <summary>Gets the next noise, from -1 to 1.</summary>
    /// <param name="state">Where the noise is. It is never 0.</param>
    public static float GetNoise(ref uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return (state >> 8) / 8388608f - 1;
    }

    public static float Mix(float from, float to, float share)
    {
        return from + (to - from) * share;
    }

    /// <summary>Turns a number from -1 to 1 into a sample, as the voice editor rounds it.</summary>
    public static short ToSample(float value)
    {
        return (short)MathF.Round(value * short.MaxValue);
    }
}
