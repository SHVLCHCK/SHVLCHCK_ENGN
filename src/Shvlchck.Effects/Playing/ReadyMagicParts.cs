// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>The values that only a <see cref="ShapePart"/> with painted patterns has, ready for use.</summary>
internal sealed class ReadyPainted(ShapePart part, EffectFile file)
{
    private const float UsualRepeat = 3f;
    private const float UsualRingWidth = 0.3f;

    private readonly ReadyAmount grown = ReadyPart.Prepare(part.Grown, 1f, file);
    private readonly MixedPattern pattern = new((PatternForm)(part.Pattern ?? EffectPattern.Clouds))
    {
        Second = (PatternForm)(part.SecondPattern ?? 0),
        Mix = (PatternMix)(part.Mix ?? EffectPatternMix.Both),
        Mask = (PatternMask)(part.Mask ?? EffectPatternMask.Disk),
        Repeat = part.Repeat ?? UsualRepeat,
        SecondRepeat = part.SecondRepeat ?? UsualRepeat,
        Flow = new Vector2(part.FlowRight ?? 0f, part.FlowUp ?? 0f),
        Stretch = part.Stretch ?? 0f,
        Wobble = part.Wobble ?? 0f,
        Fill = part.Fill ?? 0f,
        Growth = (PatternGrowth)(part.Grows ?? EffectPatternGrowth.Spots),
        RingWidth = part.RingWidth ?? UsualRingWidth,
    };

    /// <summary>How long it takes until all of it is there, or null for at once.</summary>
    public float? GrowSeconds { get; } = part.GrowSeconds;

    public bool IsOnBall { get; } = part.OnBall ?? false;

    public bool IsOnWall { get; } = part.OnWall ?? false;

    public float GroundGlow { get; } = part.GroundGlow ?? 0f;

    public float? GroundBelow { get; } = part.GroundBelow;

    /// <summary>Gives the pattern as it is at a moment.</summary>
    /// <param name="spin">How fast it turns, in radians each second.</param>
    /// <param name="share">How much of the time of the part is over.</param>
    /// <param name="age">How long it is there already, in seconds.</param>
    /// <param name="rest">How much of it is left while the effect ends.</param>
    public MixedPattern Create(float spin, float share, float age, float rest)
    {
        float whole = Math.Clamp(grown.To * grown.GetFactor(share), 0f, 1f);
        return pattern with { Spin = spin, Grown = whole * PatternTimes.FindGrown(GrowSeconds, age, rest) };
    }
}

/// <summary>The values of a <see cref="LookPart"/> that covers a figure with a pattern, ready for use.</summary>
internal sealed class ReadyTint(LookPart part, EffectFile file)
{
    private const float UsualRepeat = 2f;
    private const float UsualFill = 0.4f;

    private readonly Color color = file.Colors[part.Color];
    private readonly Color hotColor = file.Colors[part.HotColor ?? part.Color];
    private readonly float heat = part.Glows ?? 0f;
    private readonly float? growSeconds = part.GrowSeconds;
    private readonly MixedPattern pattern = new((PatternForm)(part.Pattern ?? EffectPattern.Clouds))
    {
        Second = (PatternForm)(part.SecondPattern ?? 0),
        Mix = (PatternMix)(part.Mix ?? EffectPatternMix.Both),
        Repeat = part.Repeat ?? UsualRepeat,
        SecondRepeat = part.SecondRepeat ?? UsualRepeat,
        Flow = new Vector2(0f, part.FlowUp ?? 0f),
        Fill = part.Fill ?? UsualFill,
        Growth = (PatternGrowth)(part.Grows ?? EffectPatternGrowth.Spots),
    };

    /// <summary>Gives what it does to a figure at a moment.</summary>
    /// <param name="age">How long it is there already, in seconds.</param>
    /// <param name="rest">How much of it is left while the effect ends.</param>
    /// <param name="opacity">How solid it is.</param>
    /// <param name="chance">A number from 0 to 1 that makes it look different from others.</param>
    /// <param name="style">The style of the effect.</param>
    public FigureTint Create(float age, float rest, float opacity, float chance, ArtStyle style)
    {
        // What grew goes back the same way. Everything else fades.
        float solid = Math.Clamp(opacity * (growSeconds is null ? rest : 1f), 0f, 1f);
        MixedPattern shown = pattern with { Grown = PatternTimes.FindGrown(growSeconds, age, rest) };
        return new FigureTint(
            color with { Alpha = color.Alpha * StyleSteps.Up(solid, style.ColorSteps) },
            new SilhouettePattern(shown)
            {
                HotColor = hotColor,
                Heat = heat,
                Seconds = age,
                Chance = chance,
                Look = EffectDrawer.GetPaintingLook(style),
            });
    }
}

/// <summary>What one effect paints on a figure in a step.</summary>
/// <param name="Color">The color, and how much of it is seen.</param>
/// <param name="Pattern">The pattern.</param>
internal readonly record struct FigureTint(Color Color, SilhouettePattern Pattern);

/// <summary>Works out how much of a pattern is there.</summary>
internal static class PatternTimes
{
    /// <param name="growSeconds">How long it takes until all of it is there, or null for at once.</param>
    /// <param name="age">How long it is there already.</param>
    /// <param name="rest">How much of it is left while the effect ends.</param>
    public static float FindGrown(float? growSeconds, float age, float rest)
    {
        return growSeconds is float length ? Math.Clamp(age / length, 0f, 1f) * rest : 1f;
    }
}

/// <summary>The values of <see cref="BeamPart"/>, ready for use.</summary>
internal sealed class ReadyBeam(BeamPart part, EffectFile file)
{
    private const float UsualCore = 0.35f;
    private const float UsualBend = 0.2f;
    private const float UsualJaggedness = 0.5f;
    private const float UsualChangesPerSecond = 3f;

    private readonly float repeat = part.Repeat ?? 1f;
    private readonly float flow = part.Flow ?? 0f;
    private readonly PatternForm form = (PatternForm)(part.Pattern ?? 0);
    private readonly float core = part.Core ?? UsualCore;

    public BeamForm Form { get; } = part.Form;

    public Color Color { get; } = file.Colors[part.Color];

    public Color HotColor { get; } = file.Colors[part.HotColor ?? part.Color];

    public ReadyAmount Width { get; } = ReadyPart.Prepare(part.Width, 1f, file);

    public ReadyAmount Opacity { get; } = ReadyPart.Prepare(part.Opacity, 1f, file);

    public float? Seconds { get; } = part.Seconds;

    public float? GrowSeconds { get; } = part.GrowSeconds;

    /// <summary>How far its middle is up, as a part of its length. It is 0 for all that is not bent.</summary>
    public float Bend { get; } = part.Form == BeamForm.Bent ? part.Bend ?? UsualBend : 0f;

    public float Wobble { get; } = part.Wobble ?? 0f;

    public float StartWidth { get; } = part.StartWidth ?? 1f;

    public float EndWidth { get; } = part.EndWidth ?? 1f;

    public float StartGlow { get; } = part.StartGlow ?? 0f;

    public float EndGlow { get; } = part.EndGlow ?? 0f;

    public float Jagged { get; } = part.Jagged ?? UsualJaggedness;

    public int Forks { get; } = part.Forks ?? 0;

    public float WaysPerSecond { get; } = part.WaysPerSecond ?? 0f;

    public float JumpSeconds { get; } = part.JumpSeconds ?? 0f;

    public LampFlicker Flicker { get; } = new(part.Flicker ?? 0f, part.ChangesPerSecond ?? UsualChangesPerSecond);

    public float Shine { get; } = part.Shine ?? 1f;

    public float Halo { get; } = part.Halo ?? 0f;

    /// <summary>Gives the pattern of a band, which counts in halves of its width and not in units of the world.</summary>
    /// <param name="width">How wide the band is.</param>
    public MixedPattern CreatePattern(float width)
    {
        const float Smallest = 0.001f;
        float half = MathF.Max(width / 2f, Smallest);
        return new MixedPattern(form)
        {
            Repeat = repeat * half,
            Flow = new Vector2(flow / half, 0f),
            RingWidth = core,

            // Between the pattern, the soft edge is still seen, so that the beam has no holes.
            Fill = form == PatternForm.None ? 1f : 0.35f,
        };
    }
}
