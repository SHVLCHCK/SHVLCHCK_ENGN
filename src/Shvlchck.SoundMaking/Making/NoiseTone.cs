// 261229_code
// 261229_documentation
using Shvlchck.Audio;

namespace Shvlchck.SoundMaking;

/// <summary>Rushing that is so narrow around one tone that one hears the tone, as when wind howls or a blade whistles.</summary>
internal struct NoiseTone
{
    private const float WhiteLoudness = 0.577f;
    private const float WhiteWidth = SoundGenerator.SamplesPerSecond / 2f;

    private ToneFilter filter;
    private float evening;
    private float loudnessLeft;
    private float loudnessRight;

    public void Clear()
    {
        this = default;
    }

    /// <param name="hertz">The tone.</param>
    /// <param name="sharpness">How clearly one hears it. 1 is hardly at all, and 30 almost a flute.</param>
    public void SetTone(float hertz, float sharpness)
    {
        filter.Set(hertz, sharpness);
        float width = Math.Clamp(hertz / sharpness * (MathF.PI / 2f), 1f, WhiteWidth);
        evening = MathF.Sqrt(WhiteWidth / width) / WhiteLoudness;
    }

    /// <summary>Adds the next block. Loudness and side glide there from the ones of the last block.</summary>
    public void AddTo(Span<float> left, Span<float> right, ref Chance chance, float newLoudness, float pan)
    {
        float wantedLeft = newLoudness * evening * MathF.Min(1f, 1f - pan);
        float wantedRight = newLoudness * evening * MathF.Min(1f, 1f + pan);
        float changeLeft = (wantedLeft - loudnessLeft) / left.Length;
        float changeRight = (wantedRight - loudnessRight) / left.Length;

        for (int index = 0; index < left.Length; index++)
        {
            loudnessLeft += changeLeft;
            loudnessRight += changeRight;
            float sample = filter.TakeBand(chance.Signed());
            left[index] += sample * loudnessLeft;
            right[index] += sample * loudnessRight;
        }

        loudnessLeft = wantedLeft;
        loudnessRight = wantedRight;
    }
}
