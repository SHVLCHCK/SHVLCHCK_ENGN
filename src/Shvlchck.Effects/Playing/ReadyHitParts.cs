// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>The values of <see cref="WordPart"/>, ready for use.</summary>
internal sealed class ReadyWord(WordPart part, EffectFile file)
{
    /// <summary>How bright the usual edge is, as a part of the color.</summary>
    private const float ShadeOfEdge = 0.13f;

    public string? Text { get; } = part.Text;

    public Color Color { get; } = file.Colors[part.Color];

    public Color EdgeColor { get; } = part.EdgeColor is string edge
        ? file.Colors[edge]
        : Color.Blend(Color.Black, file.Colors[part.Color], ShadeOfEdge) with { Alpha = 1f };

    public ReadyAmount Size { get; } = ReadyPart.Prepare(part.Size, 1f, file);

    public ReadyAmount Opacity { get; } = ReadyPart.Prepare(part.Opacity, 1f, file, usualCurve: "hold");

    public float Seconds { get; } = part.Seconds;

    public ReadyAmount UpwardSpeed { get; } = ReadyPart.Prepare(part.UpwardSpeed, 0f, file);

    public ReadyAmount SidewaysSpeed { get; } = ReadyPart.Prepare(part.SidewaysSpeed, 0f, file);

    public ReadyAmount Gravity { get; } = ReadyPart.Prepare(part.Gravity, 0f, file);
}

/// <summary>The values of <see cref="MarkPart"/>, ready for use.</summary>
internal sealed class ReadyMark(MarkPart part, EffectFile file)
{
    private const float UsualRaggedness = 0.6f;
    private const int UsualRays = 6;

    public PaintingPattern Pattern { get; } = part.Form switch
    {
        MarkForm.Crack => PaintingPattern.Crack,
        MarkForm.Hole => PaintingPattern.Hole,
        _ => PaintingPattern.Scorch,
    };

    public Color Color { get; } = file.Colors[part.Color];

    public Color HotColor { get; } = file.Colors[part.HotColor ?? part.Color];

    public Color GlowColor { get; } = file.Colors[part.GlowColor ?? part.Color];

    public float Heat { get; } = part.Heat ?? 0f;

    public ReadyAmount Size { get; } = ReadyPart.Prepare(part.Size, 1f, file);

    public ReadyAmount Opacity { get; } = ReadyPart.Prepare(part.Opacity, 1f, file);

    public float Seconds { get; } = part.Seconds;

    public bool IsOnWall { get; } = part.OnWall ?? false;

    /// <summary>How far the ground can be from its place, or null for a part of its size.</summary>
    public float? Depth { get; } = part.Depth;

    /// <summary>The one number that each pattern has for itself.</summary>
    public float Detail { get; } = part.Form == MarkForm.Crack ? part.Rays ?? UsualRays : part.Ragged ?? UsualRaggedness;
}

/// <summary>The values of <see cref="LookPart"/>, ready for use.</summary>
internal sealed class ReadyLook(LookPart part, EffectFile file)
{
    private const float UsualLineWidth = 0.06f;
    private const int UsualCopies = 5;
    private const float UsualGap = 0.03f;

    public LookForm Form { get; } = part.Form;

    public Color Color { get; } = file.Colors[part.Color];

    /// <summary>How long it is there, or null until the effect ends.</summary>
    public float? Seconds { get; } = part.Seconds;

    public ReadyAmount Opacity { get; } = ReadyPart.Prepare(part.Opacity, 1f, file);

    /// <summary>The pattern of a tint, or null for the other forms.</summary>
    public ReadyTint? Tint { get; } = part.Form == LookForm.Tint ? new ReadyTint(part, file) : null;

    /// <summary>How the figure is seen instead, or null for the forms that only add something.</summary>
    public ReadyGuise? Guise { get; } = part.Form >= LookForm.Dissolve ? new ReadyGuise(part, file) : null;

    public float LineWidth { get; } = part.LineWidth ?? UsualLineWidth;

    public bool ShowsThroughWalls { get; } = part.ThroughWalls ?? false;

    public int Copies { get; } = part.Copies ?? UsualCopies;

    public float Gap { get; } = part.Gap ?? UsualGap;
}
