// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Particles;

namespace Shvlchck.Effects;

/// <summary>An effect made of parts, ready to be played by an <see cref="EffectPlayer"/>. Load it once, and start it as often as needed.</summary>
/// <remarks>
/// The other families do not play. Read them with <see cref="EffectMood.Read"/>, <see cref="EffectSky.Read"/>,
/// <see cref="EffectBrightLight.Read"/> or <see cref="EffectBlur.Read"/>.
/// </remarks>
public sealed class Effect
{
    internal Effect(EffectFile file, ArtStyle style)
    {
        File = file;
        Style = style;
        Speed = file.Speed ?? 1f;
        Size = file.Size ?? 1f;
        Strength = file.Strength ?? 1f;
        IReadOnlyList<EffectPart> parts = file.Parts ?? throw new ArgumentException("The effect has no parts.", nameof(file));
        Order = [.. EffectTimes.Sort(parts)];
        Parts = [.. parts.Select(part => new ReadyPart(part, parts, file))];
        float[] begins = EffectTimes.FindEarliestBegins(parts);
        float end = parts.Select((part, index) => begins[index] + (part.Start?.To ?? 0f) - (part.Start?.From ?? 0f) + EffectTimes.GetLength(part)).Max();
        Seconds = float.IsFinite(end) ? end / Speed : null;
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name => File.Name;

    /// <summary>Gets the style in which it is drawn.</summary>
    public ArtStyle Style { get; }

    /// <summary>Gets how long it takes at most until nothing of it is left, in seconds, or null when it goes on until the game ends it.</summary>
    public float? Seconds { get; }

    /// <summary>The values after the controls and the style changed them.</summary>
    internal EffectFile File { get; }

    internal float Speed { get; }

    internal float Size { get; }

    internal float Strength { get; }

    internal ReadyPart[] Parts { get; }

    /// <summary>The places of the parts, so that each comes after the one that it waits for.</summary>
    internal int[] Order { get; }

    /// <summary>Reads an effect from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="name">The name of the file, such as <c>effects/heavy-hit.json</c>.</param>
    /// <param name="style">The style in which it is drawn, or null for the usual values of the one that it was made for.</param>
    /// <returns>The effect.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has mistakes, or when it belongs to another family, such as a mood. The message says what to do.
    /// </exception>
    public static Effect Read(GameData data, string name, ArtStyle? style = null)
    {
        EffectFile file = EffectReader.Read(data, name, style?.Name);
        return file.Parts is null
            ? throw EffectFamilies.CreateError(data, name, file)
            : new Effect(file, style ?? ArtStyle.Get(file.Style));
    }
}

/// <summary>Says which class reads a file, when somebody used another one.</summary>
internal static class EffectFamilies
{
    public static ShvlchckException CreateError(GameData data, string name, EffectFile file)
    {
        (string family, string reader) = file switch
        {
            { Mood: not null } => ("a mood", nameof(EffectMood)),
            { Sky: not null } => ("a sky", nameof(EffectSky)),
            { BrightLight: not null } => ("a bright light", nameof(EffectBrightLight)),
            { Blur: not null } => ("a background blur", nameof(EffectBlur)),
            _ => ("an effect made of parts", nameof(Effect)),
        };
        return new ShvlchckException(
            Core.Data.DataErrorCodes.MistakeInFile, $"{data.Describe(name)}: This is {family}. Read it with {reader}.Read.");
    }
}

/// <summary>A part with everything looked up that would take time while it plays.</summary>
internal sealed class ReadyPart
{
    public ReadyPart(EffectPart part, IReadOnlyList<EffectPart> parts, EffectFile file)
    {
        Part = part;
        Start = Prepare(part.Start, 0f, file);
        Awaited = parts.ToList().FindIndex(other => other.Id == (part.StartWith ?? part.StartAfter));
        WaitsForEnd = part.StartAfter is not null;
        Length = EffectTimes.GetLength(part);
        Particles = part is ParticlesPart particles ? new ReadyParticles(particles, file) : null;
        Lamp = part is LampPart lamp ? new ReadyLamp(lamp, file) : null;
        Bend = part is BendPart bend ? new ReadyBend(bend, file) : null;
        Shake = Prepare((part as FeelPart)?.Shake, 0f, file);
        Flash = Prepare((part as FeelPart)?.Flash, 0f, file);
        FlashColor = part is FeelPart { Color: string color } ? file.Colors[color] : Color.White;
        Volume = Prepare((part as SoundPart)?.Volume, 1f, file);
        Pitch = Prepare((part as SoundPart)?.Pitch, 1f, file);
    }

    public EffectPart Part { get; }

    public ReadyAmount Start { get; }

    /// <summary>The place of the part that it waits for, or -1.</summary>
    public int Awaited { get; }

    public bool WaitsForEnd { get; }

    /// <summary>How long it goes on until nothing of it is left. It is infinite when only the game can end it.</summary>
    public float Length { get; }

    public ReadyParticles? Particles { get; }

    public ReadyLamp? Lamp { get; }

    public ReadyBend? Bend { get; }

    public ReadyAmount Shake { get; }

    public ReadyAmount Flash { get; }

    public Color FlashColor { get; }

    public ReadyAmount Volume { get; }

    public ReadyAmount Pitch { get; }

    public static ReadyAmount Prepare(Amount? amount, float usual, EffectFile file)
    {
        Amount value = amount ?? new Amount(usual);
        IReadOnlyList<CurvePoint>? points = value.Curve is null
            ? null
            : file.Curves?.GetValueOrDefault(value.Curve) ?? LibraryValues.UsualCurves[value.Curve];
        return new ReadyAmount(value.From, value.To, points is null ? null : new EffectCurve(points));
    }
}

/// <summary>The values of <see cref="ParticlesPart"/>, ready for use. A value that the file leaves out has its usual number.</summary>
internal sealed class ReadyParticles(ParticlesPart part, EffectFile file)
{
    public ParticlePicture Picture { get; } = part.Picture;

    public Color Color { get; } = file.Colors[part.Color];

    public Color? OtherColor { get; } = part.OtherColor is null ? null : file.Colors[part.OtherColor];

    public Color? EndColor { get; } = part.EndColor is null ? null : file.Colors[part.EndColor];

    public bool IsStream { get; } = part.PerSecond is not null;

    public ReadyAmount Number { get; } = ReadyPart.Prepare(part.PerSecond ?? part.Count, 0f, file);

    public float? Seconds { get; } = part.Seconds;

    public ReadyAmount Life { get; } = ReadyPart.Prepare(part.Life, 1f, file);

    public ReadyAmount Size { get; } = ReadyPart.Prepare(part.Size, 1f, file);

    public ReadyAmount Opacity { get; } = ReadyPart.Prepare(part.Opacity, 1f, file);

    public ReadyAmount Spread { get; } = ReadyPart.Prepare(part.Spread, 0f, file);

    public ReadyAmount SpreadUp { get; } = ReadyPart.Prepare(part.SpreadUp, 0f, file);

    public ReadyAmount SidewaysSpeed { get; } = ReadyPart.Prepare(part.SidewaysSpeed, 0f, file);

    public ReadyAmount UpwardSpeed { get; } = ReadyPart.Prepare(part.UpwardSpeed, 0f, file);

    public ReadyAmount ForwardSpeed { get; } = ReadyPart.Prepare(part.ForwardSpeed, 0f, file);

    public ReadyAmount Gravity { get; } = ReadyPart.Prepare(part.Gravity, 0f, file);

    public ReadyAmount Rising { get; } = ReadyPart.Prepare(part.Rising, 0f, file);

    public ReadyAmount Wind { get; } = ReadyPart.Prepare(part.Wind, 0f, file);

    public ReadyAmount Slowing { get; } = ReadyPart.Prepare(part.Slowing, 0f, file);

    public ReadyAmount BendDegrees { get; } = ReadyPart.Prepare(part.BendDegrees, 0f, file);

    public ReadyAmount TurnDegrees { get; } = ReadyPart.Prepare(part.TurnDegrees, 0f, file);

    public bool Turns { get; } = part.TurnDegrees is not null;

    public float? GroundBelow { get; } = part.GroundBelow;

    public bool MovesAlong { get; } = part.MovesAlong ?? false;

    public float Shine { get; } = part.Shine ?? 0f;

    public float Halo { get; } = part.Halo ?? 0f;

    public bool IsLit { get; } = part.IsLit ?? false;
}

/// <summary>The values of <see cref="LampPart"/>, ready for use.</summary>
internal sealed class ReadyLamp(LampPart part, EffectFile file)
{
    private const float UsualChangesPerSecond = 3f;

    /// <summary>What counts for values that the file leaves out.</summary>
    private static readonly Graphics.Lamp Usual = new(1f);

    private readonly float raised = float.DegreesToRadians(part.RaisedDegrees ?? 0f);
    private readonly float? aim = part.AimDegrees is float degrees ? float.DegreesToRadians(degrees) : null;

    public Color Color { get; } = file.Colors[part.Color];

    public ReadyAmount Strength { get; } = ReadyPart.Prepare(part.Strength, 1f, file);

    public ReadyAmount Reach { get; } = ReadyPart.Prepare(part.Reach, 1f, file);

    public float? Seconds { get; } = part.Seconds;

    public float HeightForWidth { get; } = part.HeightForWidth ?? 1f;

    public float Spot { get; } = part.Spot ?? 0f;

    public float Halo { get; } = part.Halo ?? 0f;

    public Graphics.LampFlicker Flicker { get; } = new(part.Flicker ?? 0f, part.ChangesPerSecond ?? UsualChangesPerSecond);

    /// <summary>How wide the cone is in 3D, or null when it shines to all sides.</summary>
    public float? ConeDegrees { get; } = part.ConeDegrees;

    public float ConeSoftness { get; } = part.ConeSoftness ?? Usual.ConeSoftness;

    /// <summary>Gives the way that the cone shines.</summary>
    /// <param name="effectDirection">The direction of the effect, which counts when the file gives none.</param>
    public Vector3 FindDirection(Vector3 effectDirection)
    {
        Vector3 aside = aim is float angle
            ? new Vector3(MathF.Cos(angle), 0f, -MathF.Sin(angle))
            : effectDirection;
        return (aside * MathF.Sin(raised)) - (Vector3.UnitY * MathF.Cos(raised));
    }
}

/// <summary>The values of <see cref="BendPart"/>, ready for use.</summary>
internal sealed class ReadyBend(BendPart part, EffectFile file)
{
    /// <summary>What counts for values that the file leaves out.</summary>
    private static readonly Graphics.Bend Usual = new(Graphics.BendShape.Heat, System.Numerics.Vector2.One);

    public Graphics.BendShape Shape { get; } = part.Form == BendForm.Ring ? Graphics.BendShape.Ring : Graphics.BendShape.Heat;

    public ReadyAmount Strength { get; } = ReadyPart.Prepare(part.Strength, 0f, file);

    public ReadyAmount Size { get; } = ReadyPart.Prepare(part.Size, 1f, file);

    public float HeightForWidth { get; } = part.HeightForWidth ?? 1f;

    public float? Seconds { get; } = part.Seconds;

    public float RingWidth { get; } = part.RingWidth ?? Usual.RingWidth;

    public float WaveLength { get; } = part.WaveLength ?? Usual.WaveLength;
}
