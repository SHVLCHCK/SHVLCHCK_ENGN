// 261229_code
// 261229_documentation
using Shvlchck.Audio;
using Shvlchck.Effects;

namespace Shvlchck.SoundMaking;

/// <summary>Makes a filter from what a file says about it.</summary>
internal static class FilterMaker
{
    public static SoundFilter Create(FilterValues values)
    {
        SoundFilter usual = values.Kind switch
        {
            FilterKind.Wall => SoundFilter.BehindWall,
            FilterKind.Water => SoundFilter.UnderWater,
            FilterKind.Radio => SoundFilter.OldRadio,
            _ => SoundFilter.Telephone,
        };
        SoundFilter wanted = usual with
        {
            Low = values.Low ?? usual.Low,
            High = values.High ?? usual.High,
            Grit = values.Grit ?? usual.Grit,
            Volume = values.Volume ?? usual.Volume,
        };
        return wanted.AtStrength(values.Strength ?? 1f);
    }
}
