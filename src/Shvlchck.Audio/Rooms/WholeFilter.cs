// 261229_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>A filter for everything that is heard together. While there is none, no sample is touched.</summary>
internal struct WholeFilter
{
    private const float GlideSeconds = 0.06f;

    /// <summary>How fast the filter takes over from the untouched samples, for each sample.</summary>
    private const float MixChange = 100f / SoundMixer.SamplesPerSecond;

    private FilterShape shape = FilterShape.Nothing;
    private FilterSide left;
    private FilterSide right;
    private float mix;

    public WholeFilter()
    {
    }

    /// <summary>Changes the samples.</summary>
    /// <param name="samples">Left and right samples in turns.</param>
    /// <param name="filter">What the game wants now, or null for nothing.</param>
    public void Change(Span<float> samples, SoundFilter? filter)
    {
        if (filter is null && mix == 0f)
        {
            return;
        }

        FilterShape wanted = FilterShape.Create(filter);

        while (!samples.IsEmpty)
        {
            Span<float> block = samples[..Math.Min(samples.Length, SoundWay.BlockLength * SoundMixer.ChannelCount)];
            float seconds = (float)block.Length / SoundMixer.ChannelCount / SoundMixer.SamplesPerSecond;
            float volumeBefore = shape.Volume;
            shape = shape.GoTo(wanted, 1f - MathF.Exp(-seconds / GlideSeconds));
            left.Set(shape, shape.HighHertz);
            right.SetLike(left);

            // The filter leaves only when it takes nothing away any more.
            float wantedMix = filter is null && shape == FilterShape.Nothing ? 0f : 1f;
            ChangeBlock(block, wantedMix, volumeBefore);
            samples = samples[block.Length..];
        }
    }

    private void ChangeBlock(Span<float> block, float wantedMix, float volumeBefore)
    {
        for (int index = 0; index < block.Length; index += SoundMixer.ChannelCount)
        {
            float volume = float.Lerp(volumeBefore, shape.Volume, (float)index / block.Length);
            mix += Math.Clamp(wantedMix - mix, -MixChange, MixChange);
            block[index] = float.Lerp(block[index], left.Take(block[index]) * volume, mix);
            block[index + 1] = float.Lerp(block[index + 1], right.Take(block[index + 1]) * volume, mix);
        }

        left.Settle();
        right.Settle();
    }
}
