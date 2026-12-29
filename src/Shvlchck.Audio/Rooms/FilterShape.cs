// 261229_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>The numbers of a filter while it glides from one to the next. Every filter is a point between "nothing" and itself.</summary>
/// <param name="Low">The deepest tone that stays, in octaves above <see cref="SoundFilter.LowestTone"/>.</param>
/// <param name="High">The highest tone that stays, in octaves below <see cref="SoundFilter.HighestTone"/>.</param>
/// <param name="Grit">How much it scratches.</param>
/// <param name="Volume">How loud the rest is.</param>
internal readonly record struct FilterShape(float Low, float High, float Grit, float Volume)
{
    /// <summary>Closer than this nobody hears a difference, so the glide is over.</summary>
    private const float CloseEnough = 0.0005f;

    /// <summary>Takes nothing away.</summary>
    public static FilterShape Nothing => new(0f, 0f, 0f, 1f);

    public float LowHertz => SoundFilter.LowestTone * MathF.Pow(2f, Low);

    public float HighHertz => SoundFilter.HighestTone * MathF.Pow(2f, -High);

    public static FilterShape Create(SoundFilter? filter)
    {
        return filter is null
            ? Nothing
            : new FilterShape(
                MathF.Log2(filter.Low / SoundFilter.LowestTone), MathF.Log2(SoundFilter.HighestTone / filter.High), filter.Grit, filter.Volume);
    }

    /// <summary>Goes a part of the way to another shape.</summary>
    /// <param name="wanted">Where it goes.</param>
    /// <param name="share">How much of the way, from 0 to 1.</param>
    public FilterShape GoTo(in FilterShape wanted, float share)
    {
        if (this == wanted)
        {
            return this;
        }

        FilterShape next = new(
            float.Lerp(Low, wanted.Low, share),
            float.Lerp(High, wanted.High, share),
            float.Lerp(Grit, wanted.Grit, share),
            float.Lerp(Volume, wanted.Volume, share));
        return next.IsCloseTo(wanted) ? wanted : next;
    }

    private bool IsCloseTo(in FilterShape other)
    {
        return MathF.Abs(Low - other.Low) < CloseEnough
            && MathF.Abs(High - other.High) < CloseEnough
            && MathF.Abs(Grit - other.Grit) < CloseEnough
            && MathF.Abs(Volume - other.Volume) < CloseEnough;
    }
}
