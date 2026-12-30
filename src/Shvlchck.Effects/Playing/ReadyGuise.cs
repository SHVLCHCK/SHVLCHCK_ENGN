// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>The values of a <see cref="LookPart"/> that shows a figure in another way, such as a hologram, ready for use.</summary>
internal sealed class ReadyGuise
{
    private const float UsualRepeat = 2f;

    private readonly Guise guise;
    private readonly ReadyAmount grown;
    private readonly float? growSeconds;

    public ReadyGuise(LookPart part, EffectFile file)
    {
        Guise usual = new(FindForm(part.Form));
        EffectBeginning from = part.From ?? (part.Form == LookForm.Scan ? EffectBeginning.Top : EffectBeginning.Spots);
        StartsAtHit = from == EffectBeginning.Hit;
        growSeconds = part.GrowSeconds;
        grown = ReadyPart.Prepare(part.Grown, 1f, file, part.Form == LookForm.Scan ? "grow" : "fade");
        guise = usual with
        {
            Way = from switch
            {
                EffectBeginning.Spots => GuiseWay.ByPattern,
                EffectBeginning.Hit => GuiseWay.FromPoint,
                _ => GuiseWay.FromSide,
            },
            Side = FindSide(from),
            Pattern = new MixedPattern((PatternForm)(part.Pattern ?? EffectPattern.Clouds))
            {
                Second = (PatternForm)(part.SecondPattern ?? 0),
                Mix = (PatternMix)(part.Mix ?? EffectPatternMix.Both),
                Repeat = part.Repeat ?? UsualRepeat,
                SecondRepeat = part.SecondRepeat ?? UsualRepeat,
            },
            Roughness = part.Ragged ?? usual.Roughness,
            EdgeWidth = part.EdgeWidth ?? usual.EdgeWidth,
            Color = file.Colors[part.Color],
            HotColor = file.Colors[part.HotColor ?? part.Color],
            Heat = part.Glows ?? usual.Heat,
            Halo = part.Halo ?? 0f,
            Char = part.Blackens ?? 0f,
        };
    }

    public GuiseForm Form => guise.Form;

    /// <summary>Whether it begins at the place of a hit, which is known only while it plays.</summary>
    public bool StartsAtHit { get; }

    /// <summary>Gives how much of a thing is there after the time is over. When that is nothing, the thing stays away.</summary>
    public float FindLastShare()
    {
        return FindShare(1f);
    }

    /// <summary>Gives the guise as it is at a moment.</summary>
    /// <param name="share">How much of the time of the part is over.</param>
    /// <param name="age">How long it is there already, in seconds.</param>
    /// <param name="rest">How much of it is left while the effect ends.</param>
    /// <param name="opacity">How much of it is wanted.</param>
    /// <param name="chance">A number from 0 to 1 that makes it look different from others.</param>
    /// <param name="style">The style of the effect.</param>
    public Guise Create(float share, float age, float rest, float opacity, float chance, ArtStyle style)
    {
        float begun = growSeconds is float length ? Math.Clamp(age / length, 0f, 1f) : 1f;
        return guise with
        {
            Strength = Math.Clamp(opacity * begun * rest, 0f, 1f),
            Share = FindShare(share),
            Seconds = age,
            Chance = chance,
            Look = EffectDrawer.GetPaintingLook(style) with { Outline = 0f },
        };
    }

    private float FindShare(float share)
    {
        return Math.Clamp(grown.To * grown.GetFactor(share), 0f, 1f);
    }

    private static GuiseForm FindForm(LookForm form)
    {
        return form switch
        {
            LookForm.Hologram => GuiseForm.Hologram,
            LookForm.Signal => GuiseForm.BrokenSignal,
            LookForm.Light => GuiseForm.InLight,
            LookForm.Scan => GuiseForm.Scanned,
            LookForm.Shimmer => GuiseForm.Shimmer,
            _ => GuiseForm.Dissolved,
        };
    }

    private static Vector3 FindSide(EffectBeginning from)
    {
        return from switch
        {
            EffectBeginning.Bottom => -Vector3.UnitY,
            EffectBeginning.Left => -Vector3.UnitX,
            EffectBeginning.Right => Vector3.UnitX,
            _ => Vector3.UnitY,
        };
    }
}
