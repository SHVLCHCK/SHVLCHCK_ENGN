// 261229_code
// 261229_documentation
namespace Shvlchck.SoundMaking;

/// <summary>Numbers that look like chance and are the same for the same seed. They are quick enough to make noise from.</summary>
internal struct Chance
{
    private const float FromBits = 1f / 4_294_967_296f;
    private uint state;

    public Chance(uint seed)
    {
        // Seeds that are close to each other must not begin with numbers that are close to each other.
        uint mixed = (seed + 0x9E3779B9u) * 0x85EBCA6Bu;
        mixed = (mixed ^ (mixed >> 13)) * 0xC2B2AE35u;
        state = (mixed ^ (mixed >> 16)) | 1u;
    }

    /// <summary>Gives a number from 0 to almost 1.</summary>
    public float Next()
    {
        return Math.Min(NextBits() * FromBits, 0.9999999f);
    }

    /// <summary>Gives a number from -1 to 1, which is also one sample of white noise.</summary>
    public float Signed()
    {
        return (int)NextBits() * (2f * FromBits);
    }

    public float Between(float lowest, float highest)
    {
        return lowest + ((highest - lowest) * Next());
    }

    /// <summary>Gives a number between two tones, where each octave is as likely as every other one.</summary>
    public float Tone(float lowest, float highest)
    {
        return lowest * MathF.Pow(highest / lowest, Next());
    }

    /// <summary>Gives how loud one of many small sounds is, from 0 to 1. Most are soft, and few are loud.</summary>
    public float Softness()
    {
        float number = Next();
        return 0.08f + (0.92f * number * number * number);
    }

    public bool IsLikely(float share)
    {
        return Next() < share;
    }

    private uint NextBits()
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return state;
    }
}
