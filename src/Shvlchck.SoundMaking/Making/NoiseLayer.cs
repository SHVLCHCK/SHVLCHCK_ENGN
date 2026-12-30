// 261229_code
// 261229_documentation
using Shvlchck.Audio;

namespace Shvlchck.SoundMaking;

/// <summary>Even rushing between two tones, in stereo. It is as loud as it is told, whatever its tones are.</summary>
internal struct NoiseLayer
{
    /// <summary>How loud white noise is, and how many tones it has.</summary>
    private const float WhiteLoudness = 0.577f;
    private const float WhiteWidth = SoundGenerator.SamplesPerSecond / 2f;

    /// <summary>So much wider than up to its edge is what a filter lets through.</summary>
    private const float SteepWidth = 1.11f;
    private const float GentleWidth = 1.57f;

    private ToneFilter lowEdgeLeft;
    private ToneFilter lowEdgeRight;
    private ToneFilter highEdgeLeft;
    private ToneFilter highEdgeRight;
    private float gentleLeft;
    private float gentleRight;
    private float gentleShare;
    private bool isGentle;
    private float evening;
    private float loudness;

    /// <summary>Starts from silence.</summary>
    public void Clear()
    {
        this = default;
    }

    /// <param name="low">Below this tone, it gets softer.</param>
    /// <param name="high">Above this tone, it gets softer.</param>
    /// <param name="fallsGently">Whether it loses only half as much with each octave above that, as breaking waves and wind do.</param>
    public void SetBand(float low, float high, bool fallsGently = false)
    {
        high = Math.Clamp(high, 30f, 19_000f);
        low = Math.Clamp(low, 10f, high * 0.8f);
        isGentle = fallsGently;
        lowEdgeLeft.Set(low, ToneFilter.Even);
        lowEdgeRight.Set(low, ToneFilter.Even);

        if (fallsGently)
        {
            gentleShare = 1f - MathF.Exp(-2f * MathF.PI * high / SoundGenerator.SamplesPerSecond);
        }
        else
        {
            highEdgeLeft.Set(high, ToneFilter.Even);
            highEdgeRight.Set(high, ToneFilter.Even);
        }

        float width = fallsGently ? (high * GentleWidth) - (low * SteepWidth) : (high - low) * SteepWidth;
        width = Math.Clamp(width, high * 0.15f, WhiteWidth);
        evening = MathF.Sqrt(WhiteWidth / width) / WhiteLoudness;
    }

    /// <summary>Adds the next block. The loudness glides there from the one of the last block.</summary>
    /// <param name="left">The left side.</param>
    /// <param name="right">The right side.</param>
    /// <param name="chance">Makes the noise.</param>
    /// <param name="newLoudness">How loud it is at the end of the block.</param>
    /// <param name="width">0 for the same on both sides, and 1 for two sides that have nothing in common.</param>
    public void AddTo(Span<float> left, Span<float> right, ref Chance chance, float newLoudness, float width)
    {
        float wanted = newLoudness * evening;

        if (wanted == 0f && loudness == 0f)
        {
            return;
        }

        float change = (wanted - loudness) / left.Length;
        float shared = MathF.Sqrt(1f - (width * width));

        for (int index = 0; index < left.Length; index++)
        {
            loudness += change;
            float middle = chance.Signed() * shared;
            float leftSample = lowEdgeLeft.TakeHigh(middle + (chance.Signed() * width));
            float rightSample = lowEdgeRight.TakeHigh(middle + (chance.Signed() * width));

            if (isGentle)
            {
                gentleLeft += (leftSample - gentleLeft) * gentleShare;
                gentleRight += (rightSample - gentleRight) * gentleShare;
                leftSample = gentleLeft;
                rightSample = gentleRight;
            }
            else
            {
                leftSample = highEdgeLeft.TakeLow(leftSample);
                rightSample = highEdgeRight.TakeLow(rightSample);
            }

            left[index] += leftSample * loudness;
            right[index] += rightSample * loudness;
        }

        loudness = wanted;
    }
}
