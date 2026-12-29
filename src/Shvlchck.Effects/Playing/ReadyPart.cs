// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>A part with everything looked up that would take time while it plays.</summary>
internal sealed class ReadyPart
{
    public ReadyPart(EffectPart part, IReadOnlyList<EffectPart> parts, EffectFile file)
    {
        Part = part;
        IsOff = EffectTimes.IsOff(part);
        Importance = part.Importance ?? part.UsualImportance;
        Start = Prepare(part.Start, 0f, file);
        Awaited = FindIndex(parts, part.StartWith ?? part.StartAfter);
        WaitsForEnd = part.StartAfter is not null;
        Length = EffectTimes.GetLength(part);
        BeginsByItself = !EffectTimes.IsBurstTarget(parts, part.Id) && part is not RibbonPart { Behind: not null };
        FlashMoments = [.. EffectTimes.FindFlashes(part, name => FindCurve(name, file))];
        Flying = part is FlyingPart flying ? new ReadyFlying(flying, parts, file) : null;
        Lamp = part is LampPart lamp ? new ReadyLamp(lamp, file) : null;
        Bend = part is BendPart bend ? new ReadyBend(bend, file) : null;
        Shape = part is ShapePart shape ? new ReadyShape(shape, file) : null;
        Ribbon = part is RibbonPart { Behind: null } ribbon ? new ReadyRibbon(ribbon, file) : null;
        Word = part is WordPart word ? new ReadyWord(word, file) : null;
        Mark = part is MarkPart mark ? new ReadyMark(mark, file) : null;
        Look = part is LookPart look ? new ReadyLook(look, file) : null;
        Beam = part is BeamPart beam ? new ReadyBeam(beam, file) : null;
        IsAtEnd = part.AtEnd ?? false;
        BeginsWithHit = EffectTimes.BeginsWithHit(part);
        Freeze = Prepare((part as FeelPart)?.Freeze, 0f, file);
        Zoom = Prepare((part as FeelPart)?.Zoom, 0f, file);
        VibrateSlow = Prepare((part as FeelPart)?.VibrateSlow, 0f, file);
        VibrateQuick = Prepare((part as FeelPart)?.VibrateQuick, 0f, file);
        BlackAndWhite = Prepare((part as FeelPart)?.BlackAndWhite, 0f, file);
        Shake = Prepare((part as FeelPart)?.Shake, 0f, file);
        Flash = Prepare((part as FeelPart)?.Flash, 0f, file);
        FlashColor = part is FeelPart { Color: string color } ? file.Colors[color] : Color.White;
        Volume = Prepare((part as SoundPart)?.Volume, 1f, file);
        Pitch = Prepare((part as SoundPart)?.Pitch, 1f, file);
        RepeatAfter = part is SoundPart { RepeatAfter: Amount repeat } ? Prepare(repeat, 1f, file) : null;
    }

    public EffectPart Part { get; }

    /// <summary>Whether nothing of it is seen, heard or felt. Its time goes on, because others can wait for it.</summary>
    public bool IsOff { get; }

    public PartImportance Importance { get; }

    /// <summary>The same, and low for what nobody sees.</summary>
    public PartImportance ImportanceToTheEye => IsOff || Part is FeelPart or SoundPart ? PartImportance.Low : Importance;

    public ReadyAmount Start { get; }

    /// <summary>The place of the part that it waits for, or -1.</summary>
    public int Awaited { get; }

    public bool WaitsForEnd { get; }

    /// <summary>How long it goes on until nothing of it is left. It is infinite when only the game can end it.</summary>
    public float Length { get; }

    /// <summary>Whether it does not wait for the burst of another part, and is no band behind one.</summary>
    public bool BeginsByItself { get; }

    /// <summary>When it flashes, in seconds after its beginning. It is empty for most parts.</summary>
    public float[] FlashMoments { get; }

    public ReadyFlying? Flying { get; }

    public ReadyLamp? Lamp { get; }

    public ReadyBend? Bend { get; }

    public ReadyShape? Shape { get; }

    /// <summary>The band behind the effect itself.</summary>
    public ReadyRibbon? Ribbon { get; }

    public ReadyWord? Word { get; }

    public ReadyMark? Mark { get; }

    public ReadyLook? Look { get; }

    public ReadyBeam? Beam { get; }

    /// <summary>Whether it is where the beam of the effect ends.</summary>
    public bool IsAtEnd { get; }

    public bool BeginsWithHit { get; }

    public ReadyAmount Freeze { get; }

    public ReadyAmount Zoom { get; }

    public ReadyAmount VibrateSlow { get; }

    public ReadyAmount VibrateQuick { get; }

    public ReadyAmount BlackAndWhite { get; }

    public ReadyAmount Shake { get; }

    public ReadyAmount Flash { get; }

    public Color FlashColor { get; }

    public ReadyAmount Volume { get; }

    public ReadyAmount Pitch { get; }

    /// <summary>After how many seconds a sound plays again, or null.</summary>
    public ReadyAmount? RepeatAfter { get; }

    public static ReadyAmount Prepare(Amount? amount, float usual, EffectFile file, string? usualCurve = null)
    {
        Amount value = amount ?? new Amount(usual, usual, usualCurve);
        return new ReadyAmount(value.From, value.To, value.Curve is null ? null : FindCurve(value.Curve, file));
    }

    public static int FindIndex(IReadOnlyList<EffectPart> parts, string? id)
    {
        for (int index = 0; index < parts.Count; index++)
        {
            if (parts[index].Id == id)
            {
                return index;
            }
        }

        return -1;
    }

    private static EffectCurve FindCurve(string name, EffectFile file)
    {
        return new EffectCurve(file.Curves?.GetValueOrDefault(name) ?? LibraryValues.UsualCurves[name]);
    }
}

/// <summary>The values of a <see cref="FlyingPart"/>, ready for use. A value that the file leaves out has its usual number.</summary>
internal sealed class ReadyFlying(FlyingPart part, IReadOnlyList<EffectPart> parts, EffectFile file)
{
    /// <summary>The picture of particles, or null for the other kinds.</summary>
    public ParticlePicture? Picture { get; } = (part as ParticlesPart)?.Picture;

    public PieceForm? Piece { get; } = (part as PiecesPart)?.Form;

    /// <summary>What the figure is made of that this part breaks into its own pieces, or null when it breaks nothing.</summary>
    public Graphics.BreakMaterial? Breaks { get; } =
        part is PiecesPart { Form: PieceForm.Own } own ? (Graphics.BreakMaterial)(own.Material ?? EffectMaterial.Clay) : null;

    /// <summary>Whether each piece stands on the ground and grows, as crystals do.</summary>
    public bool GrowsFromGround { get; } = (part as PiecesPart)?.FromGround ?? false;

    /// <summary>Whether it is where the beam of the effect ends.</summary>
    public bool IsAtEnd { get; } = part.AtEnd ?? false;

    public ReadyPuff? Puff { get; } = part is PuffsPart puffs ? new ReadyPuff(puffs, file) : null;

    public Color Color { get; } = file.Colors[part.Color];

    public Color? OtherColor { get; } = part.OtherColor is null ? null : file.Colors[part.OtherColor];

    public Color? EndColor { get; } = part.EndColor is null ? null : file.Colors[part.EndColor];

    public PartImportance Importance { get; } = part.Importance ?? part.UsualImportance;

    public bool IsStream { get; } = part.PerSecond is not null;

    public ReadyAmount Number { get; } = ReadyPart.Prepare(part.PerSecond ?? part.Count, 0f, file);

    public float? Seconds { get; } = part.Seconds;

    public ReadyAmount Life { get; } = ReadyPart.Prepare(part.Life, 1f, file);

    public ReadyAmount Size { get; } = ReadyPart.Prepare(part.Size, 1f, file);

    public ReadyAmount Opacity { get; } = ReadyPart.Prepare(part.Opacity, 1f, file);

    public ReadyAmount Spread { get; } = ReadyPart.Prepare(part.Spread, 0f, file);

    public float Hollow { get; } = part.Hollow ?? 0f;

    public ReadyAmount SpreadUp { get; } = ReadyPart.Prepare(part.SpreadUp, 0f, file);

    public ReadyAmount SidewaysSpeed { get; } = ReadyPart.Prepare(part.SidewaysSpeed, 0f, file);

    public ReadyAmount UpwardSpeed { get; } = ReadyPart.Prepare(part.UpwardSpeed, 0f, file);

    public ReadyAmount OutwardSpeed { get; } = ReadyPart.Prepare(part.OutwardSpeed, 0f, file);

    public ReadyAmount ForwardSpeed { get; } = ReadyPart.Prepare(part.ForwardSpeed, 0f, file);

    public ReadyAmount Gravity { get; } = ReadyPart.Prepare(part.Gravity, 0f, file);

    public ReadyAmount Rising { get; } = ReadyPart.Prepare(part.Rising, 0f, file);

    public ReadyAmount Wind { get; } = ReadyPart.Prepare(part.Wind, 0f, file);

    public ReadyAmount FollowsWind { get; } = ReadyPart.Prepare(part.FollowsWind, 0f, file);

    public ReadyAmount Slowing { get; } = ReadyPart.Prepare(part.Slowing, 0f, file);

    public ReadyAmount BendDegrees { get; } = ReadyPart.Prepare(part.BendDegrees, 0f, file);

    public ReadyAmount CircleDegrees { get; } = ReadyPart.Prepare(part.CircleDegrees, 0f, file);

    /// <summary>How fast the circle gets wider, or null for always the same.</summary>
    public ReadyAmount? CircleWidening { get; } = part.CircleWidening is null ? null : ReadyPart.Prepare(part.CircleWidening, 0f, file);

    public ReadyAmount Pull { get; } = ReadyPart.Prepare(part.Pull, 0f, file);

    public ReadyAmount TurnDegrees { get; } = ReadyPart.Prepare(part.TurnDegrees, 0f, file);

    public bool Turns { get; } = part.TurnDegrees is not null;

    public float? GroundBelow { get; } = part.GroundBelow;

    /// <summary>After which part of its life each thing sets out to where the effect ends, or null.</summary>
    public float? FliesToEnd { get; } = part.FliesToEnd;

    public ReadyAmount Bounce { get; } = ReadyPart.Prepare(part.Bounce, 0f, file);

    /// <summary>The places of the parts into which each thing bursts, or null.</summary>
    public int[]? BurstInto { get; } = part.BurstInto is null ? null : [.. part.BurstInto.Select(id => ReadyPart.FindIndex(parts, id))];

    /// <summary>After how many seconds each thing bursts, or null for at its end.</summary>
    public ReadyAmount? BurstAfter { get; } = part.BurstAfter is null ? null : ReadyPart.Prepare(part.BurstAfter, 0f, file);

    /// <summary>The band behind each thing, or null.</summary>
    public ReadyRibbon? Ribbon { get; } =
        parts.OfType<RibbonPart>().FirstOrDefault(ribbon => ribbon.Behind == part.Id && !EffectTimes.IsOff(ribbon)) is RibbonPart ribbon ? new ReadyRibbon(ribbon, file) : null;

    public bool MovesAlong { get; } = part.MovesAlong ?? false;

    public float Shine { get; } = part.Shine ?? 0f;

    public float Halo { get; } = part.Halo ?? 0f;

    public bool IsLit { get; } = part.IsLit ?? part is not ParticlesPart;
}

/// <summary>The values that only <see cref="PuffsPart"/> has, ready for use.</summary>
internal sealed class ReadyPuff(PuffsPart part, EffectFile file)
{
    private const float UsualRaggedness = 0.5f;

    public Color GlowColor { get; } = file.Colors[part.GlowColor ?? part.Color];

    public Color HotColor { get; } = file.Colors[part.HotColor ?? part.GlowColor ?? part.Color];

    public ReadyAmount Heat { get; } = ReadyPart.Prepare(part.Heat, 0f, file);

    public ReadyAmount Wear { get; } = ReadyPart.Prepare(part.Wear, 1f, file, usualCurve: "lateGrow");

    public float Ragged { get; } = part.Ragged ?? UsualRaggedness;

    public float HeightForWidth { get; } = part.HeightForWidth ?? 1f;

    public float? Softness { get; } = part.Softness;
}

/// <summary>The values of <see cref="ShapePart"/>, ready for use.</summary>
internal sealed class ReadyShape(ShapePart part, EffectFile file)
{
    private const float UsualRingWidth = 0.25f;
    private const int UsualRays = 4;
    private const int UsualLines = 60;
    private const float UsualOpening = 90f;

    public Graphics.PaintingPattern Pattern { get; } = part.Form switch
    {
        ShapeForm.Ring => Graphics.PaintingPattern.Ring,
        ShapeForm.Star => Graphics.PaintingPattern.Star,
        ShapeForm.Circle => Graphics.PaintingPattern.Circle,
        ShapeForm.Slice => Graphics.PaintingPattern.Slice,
        ShapeForm.Strip => Graphics.PaintingPattern.Strip,
        ShapeForm.Lines => Graphics.PaintingPattern.Lines,
        _ => Graphics.PaintingPattern.Glow,
    };

    public Color Color { get; } = file.Colors[part.Color];

    public Color HotColor { get; } = file.Colors[part.HotColor ?? part.Color];

    public ReadyAmount Size { get; } = ReadyPart.Prepare(part.Size, 1f, file);

    public ReadyAmount Opacity { get; } = ReadyPart.Prepare(part.Opacity, 1f, file);

    public ReadyAmount Wear { get; } = ReadyPart.Prepare(part.Wear, 0f, file);

    public float? Seconds { get; } = part.Seconds;

    public bool LiesOnGround { get; } = part.LiesOnGround ?? false;

    public float? HeightForWidth { get; } = part.HeightForWidth;

    /// <summary>The one number that each pattern has for itself. For an area that warns, <see cref="Full"/> counts instead.</summary>
    public float Detail { get; } = part.Form switch
    {
        ShapeForm.Star => part.Rays ?? UsualRays,
        ShapeForm.Lines => part.Rays ?? UsualLines,
        _ => part.RingWidth ?? UsualRingWidth,
    };

    /// <summary>Whether it is an area that warns of a hit, which fills up.</summary>
    public bool IsArea { get; } = part.Form is ShapeForm.Circle or ShapeForm.Slice or ShapeForm.Strip;

    /// <summary>Whether it points in the direction of the effect.</summary>
    public bool HasDirection { get; } = part.Form is ShapeForm.Slice or ShapeForm.Strip;

    /// <summary>Whether it covers what is behind it, so that it can be seen over everything. Light does not.</summary>
    public bool IsSolid { get; } = part.Form is not (ShapeForm.Glow or ShapeForm.Ring or ShapeForm.Star or ShapeForm.Painted);

    /// <summary>The painted pattern, or null for the other forms.</summary>
    public ReadyPainted? Painted { get; } = part.Form == ShapeForm.Painted ? new ReadyPainted(part, file) : null;

    public ReadyAmount Full { get; } = ReadyPart.Prepare(part.Full, 1f, file, usualCurve: "grow");

    /// <summary>How wide a slice is open, in radians.</summary>
    public float Opening { get; } = float.DegreesToRadians(part.OpenDegrees ?? UsualOpening);

    public ReadyAmount TurnedDegrees { get; } = ReadyPart.Prepare(part.TurnedDegrees, 0f, file);

    public ReadyAmount TurnDegrees { get; } = ReadyPart.Prepare(part.TurnDegrees, 0f, file);

    public float Shine { get; } = part.Shine ?? 1f;

    public float Halo { get; } = part.Halo ?? 0f;
}

/// <summary>The values of <see cref="RibbonPart"/>, ready for use.</summary>
internal sealed class ReadyRibbon(RibbonPart part, EffectFile file)
{
    public Color Color { get; } = file.Colors[part.Color];

    public Color EndColor { get; } = file.Colors[part.EndColor ?? part.Color];

    /// <summary>The color of the middle. Without one, nothing of it is seen.</summary>
    public Color HotColor { get; } = part.HotColor is null ? Color.White with { Alpha = 0f } : file.Colors[part.HotColor];

    /// <summary>Whether it lies between the handle and the tip of something that swings.</summary>
    public bool IsSwing { get; } = part.IsSwing ?? false;

    public ReadyAmount Width { get; } = ReadyPart.Prepare(part.Width, 1f, file);

    public ReadyAmount Opacity { get; } = ReadyPart.Prepare(part.Opacity, 1f, file, usualCurve: "fade");

    public float Life { get; } = part.Life;

    public float Shine { get; } = part.Shine ?? 0f;

    public float Halo { get; } = part.Halo ?? 0f;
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
