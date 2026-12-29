// 261229_code
// 261229_documentation
using Shvlchck.Effects;

namespace Shvlchck.SoundMaking;

/// <summary>The values of a sound with nothing missing: what the file says, and the usual values of its kind for the rest.</summary>
internal sealed record SoundSettings
{
    public required SoundKind Kind { get; init; }

    public SoundGround? Ground { get; init; }

    public float Volume { get; init; } = 1f;

    public float Strength { get; init; } = 0.6f;

    public float Size { get; init; } = 1f;

    public float Seconds { get; init; }

    public float Distance { get; init; } = 30f;

    public float Grains { get; init; }

    public float Rush { get; init; } = 0.5f;

    /// <summary>Gets the lowest tones that are left, or null for all.</summary>
    public float? Low { get; init; }

    /// <summary>Gets the highest tones that are left, or null for all.</summary>
    public float? High { get; init; }

    public float Tone { get; init; } = 0.5f;

    public float Pitch { get; init; } = 440f;

    public float Rise { get; init; }

    public float[] Notes { get; init; } = [0f];

    public float Gusts { get; init; } = 0.3f;

    public float Width { get; init; } = 0.7f;

    public float Variety { get; init; } = 0.5f;

    /// <summary>Takes the values of a file that has a sound.</summary>
    /// <remarks>What one sees uses the size, speed and strength of the whole effect itself, so they count only for a sound alone.</remarks>
    public static SoundSettings Create(EffectFile file)
    {
        return file.IsOnlyHeard
            ? Create(file.Sound!, file.Size ?? 1f, file.Speed ?? 1f, file.Strength ?? 1f)
            : Create(file.Sound!);
    }

    /// <summary>Takes the values of a sound.</summary>
    /// <param name="values">What the file says.</param>
    /// <param name="size">How large all of the effect is, which counts for its sound too.</param>
    /// <param name="speed">How fast all of it runs.</param>
    /// <param name="strength">How strong all of it is.</param>
    public static SoundSettings Create(SoundValues values, float size = 1f, float speed = 1f, float strength = 1f)
    {
        SoundSettings usual = GetUsual(values.Kind, values.Ground);
        return usual with
        {
            Ground = values.Ground,
            Volume = values.Volume ?? 1f,
            Strength = Math.Clamp((values.Strength ?? usual.Strength) * strength, 0f, 1f),
            Size = Math.Clamp((values.Size ?? 1f) * size, 0.1f, 10f),
            Seconds = Math.Clamp((values.Seconds ?? usual.Seconds) / speed, 0f, 60f),
            Distance = values.Distance ?? usual.Distance,
            Grains = values.Grains ?? usual.Grains,
            Rush = values.Rush ?? usual.Rush,
            Low = values.Low,
            High = values.High,
            Tone = values.Tone ?? usual.Tone,
            Pitch = values.Pitch ?? usual.Pitch,
            Rise = values.Rise ?? usual.Rise,
            Notes = values.Notes is { Count: > 0 } notes ? [.. notes] : usual.Notes,
            Gusts = values.Gusts ?? usual.Gusts,
            Width = values.Width ?? usual.Width,
            Variety = values.Variety ?? usual.Variety,
        };
    }

    /// <summary>Gives the usual values of a kind. Seconds of 0 stand for as long as the rest makes it.</summary>
    private static SoundSettings GetUsual(SoundKind kind, SoundGround? ground)
    {
        SoundSettings usual = new() { Kind = kind };
        return kind switch
        {
            SoundKind.Rain => usual with { Grains = 400f, Gusts = 0.25f, Width = 0.9f },
            SoundKind.Wind => usual with { Gusts = 0.5f, Tone = 0.15f, Pitch = 420f, Width = 0.8f },
            SoundKind.Stream => usual with { Grains = 110f, Gusts = 0.25f },
            SoundKind.Waves => usual with { Seconds = 8f, Grains = 60f, Gusts = 0.4f, Width = 0.8f },
            SoundKind.Drops => usual with { Grains = 1.6f, Pitch = 900f, Gusts = 0.5f, Width = 0.6f },
            SoundKind.Fire => usual with { Grains = 9f, Gusts = 0.4f, Width = 0.5f },
            SoundKind.Buzz => usual with { Pitch = 230f, Gusts = 0.4f, Rush = 0.3f, Width = 0f },
            SoundKind.Motor => usual with { Pitch = 85f, Gusts = 0.2f, Width = 0.3f },
            SoundKind.Thunder => usual with { Distance = 1000f, Width = 0.8f },
            SoundKind.Blast => usual with { Seconds = 2.5f, Grains = 30f, Width = 0.6f },
            SoundKind.Rocket => usual with { Seconds = 1.6f, Grains = 20f, Pitch = 900f, Rise = 14f },
            SoundKind.Step => usual with { Grains = UsualCrumbs(ground) },
            SoundKind.Hit => usual with { Grains = UsualCrumbs(ground), Pitch = 0f },
            SoundKind.Swing => usual with { Seconds = 0.35f, Tone = 0.25f, Pitch = 750f },
            SoundKind.Magic => usual with { Seconds = 1.8f, Grains = 24f, Pitch = 523f, Notes = [0f, 7f, 12f, 16f, 19f] },
            SoundKind.Reward => usual with { Seconds = 1.2f, Grains = 0f, Pitch = 659f, Notes = [0f, 4f, 7f, 12f], Width = 0.3f },
            _ => usual,
        };
    }

    /// <summary>How many crumbs move in a second under a foot or a hit. Solid grounds have none.</summary>
    private static float UsualCrumbs(SoundGround? ground)
    {
        return ground switch
        {
            SoundGround.Leaves => 130f,
            SoundGround.Grass => 90f,
            SoundGround.Gravel => 170f,
            SoundGround.Sand => 500f,
            SoundGround.Snow => 330f,
            SoundGround.Mud => 45f,
            SoundGround.Water => 60f,
            SoundGround.Glass => 25f,
            _ => 8f,
        };
    }
}
