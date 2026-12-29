// 261228_code
// 261228_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>Soft clouds that roll: smoke, steam, dust and fire. Fire glows from within, and turns into smoke when it cools down.</summary>
public sealed record PuffsPart : FlyingPart
{
    /// <summary>Gets how much of each one is fire, or null for smoke.</summary>
    [DataValue("How much of each one is fire. 1 glows everywhere, 0.4 only between dark lumps, and 0 is smoke, which also counts without this value. The curve 'burn' lets it cool down.", Minimum = 0, Maximum = 1, CanUseCurve = true)]
    public Amount? Heat { get; init; }

    /// <summary>Gets the name of the color of the fire, or null for smoke.</summary>
    [DataValue("The name of the color of the fire where it is not hottest. It needs 'heat'.")]
    public string? GlowColor { get; init; }

    /// <summary>Gets the name of the color of the hottest fire, or null for <see cref="GlowColor"/>.</summary>
    [DataValue("The name of the color of the fire where it is hottest. Without it, that is the same as 'glowColor'.")]
    public string? HotColor { get; init; }

    /// <summary>Gets how much of each one is worn off, or null for more and more until its end.</summary>
    [DataValue("How much of each one is worn off. It gets holes and becomes smaller until nothing is left at 1. Without it, that happens in the second half of its time.", Minimum = 0, Maximum = 1, CanUseCurve = true)]
    public Amount? Wear { get; init; }

    /// <summary>Gets how ragged their edges are, or null for 0.5.</summary>
    [DataValue("How ragged their edges are, from 0 for a round ball to 1. Without it, this is 0.5.", Minimum = 0, Maximum = 1)]
    public float? Ragged { get; init; }

    /// <summary>Gets how high each one is for its width, or null for as high as wide.</summary>
    [DataValue("How high each one is for its width, such as 1.7 for flames. 1 is as high as wide, which also counts without this value.", Minimum = 0.1, Maximum = 10)]
    public float? HeightForWidth { get; init; }

    /// <summary>Gets how softly they meet the ground in 3D, or null for half their size.</summary>
    [DataValue("How softly they fade in 3D where they meet something solid, in units of the world. Without it, this is half of their size. 0 cuts them off. Only the realistic style fades.", Minimum = 0, Maximum = 100)]
    public float? Softness { get; init; }

    internal override PartImportance UsualImportance => PartImportance.Low;

    internal override IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [.. base.GetColorNames(), ("glowColor", GlowColor), ("hotColor", HotColor)];
    }

    internal override IEnumerable<(string ValueName, Amount? Amount)> GetCurvedAmounts()
    {
        return [.. base.GetCurvedAmounts(), ("heat", Heat), ("wear", Wear)];
    }
}

/// <summary>Small solid things that fly and turn: in 3D with depth, and in 2D and in pixel art as painted pictures.</summary>
public sealed record PiecesPart : FlyingPart
{
    /// <summary>Gets what each one is.</summary>
    [DataValue("What each one is: a 'stone' with corners, a thin 'shard' as of glass, a long 'plank' or a 'ball'.")]
    public required PieceForm Form { get; init; }
}

/// <summary>A band behind something that moves: behind the whole effect, or behind each thing of another part.</summary>
public sealed record RibbonPart : EffectPart
{
    /// <summary>Gets the part behind whose things it is, or null for behind the effect.</summary>
    [DataValue("The id of a part with things that fly, which each get a band of their own. Without it, the band is behind the place of the effect, when the game moves it.")]
    public string? Behind { get; init; }

    /// <summary>Gets the name of the color at the front.</summary>
    [DataValue("The name of the color at the front.")]
    public required string Color { get; init; }

    /// <summary>Gets the name of the color at the back, or null for the same.</summary>
    [DataValue("The name of the color at the back. Without it, that is the same as at the front.")]
    public string? EndColor { get; init; }

    /// <summary>Gets the name of the color of the middle, or null for none.</summary>
    [DataValue("The name of the color of a bright line in the middle.")]
    public string? HotColor { get; init; }

    /// <summary>Gets how wide it is.</summary>
    [DataValue("How wide it is. A curve goes on from the front to the back, such as 'fade' for a point at the back.", Minimum = 0, Maximum = 1000, CanUseCurve = true)]
    public required Amount Width { get; init; }

    /// <summary>Gets whether it lies between the handle and the tip of a weapon, or null for a line behind one place.</summary>
    [DataValue("Whether it lies between the handle and the tip of a weapon, which the game gives in each step. A swing then leaves a crescent. 'width' says how much of the weapon it covers, from its tip on, and 1 is all of it.")]
    public bool? IsSwing { get; init; }

    /// <summary>Gets how solid it is, or null for less and less toward the back.</summary>
    [DataValue("How solid it is. A curve goes on from the front to the back. Without it, it fades toward the back.", Minimum = 0, Maximum = 1, CanUseCurve = true)]
    public Amount? Opacity { get; init; }

    /// <summary>Gets for how long each piece of it is there, in seconds.</summary>
    [DataValue("For how long each piece of it stays, in seconds. Together with the speed, this is how long the band gets.", Minimum = 0.02, Maximum = 10)]
    public required float Life { get; init; }

    /// <summary>Gets how bright it is by itself, or null for not at all.</summary>
    [DataValue("How bright it is by itself. 1 is as bright as by day, and without it, it is as dark as the world. More than 1 is brighter than white, which only a game with bright light can show.", Minimum = 0, Maximum = 100)]
    public float? Shine { get; init; }

    /// <summary>Gets how strong the soft light around it is, or null for none.</summary>
    [DataValue("How strong the soft light around it is, in a game with effects of light.", Minimum = 0, Maximum = 1)]
    public float? Halo { get; init; }

    internal override IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [("color", Color), ("endColor", EndColor), ("hotColor", HotColor)];
    }

    internal override IEnumerable<(string ValueName, Amount? Amount)> GetCurvedAmounts()
    {
        return [("width", Width), ("opacity", Opacity)];
    }
}

/// <summary>One painted pattern that shines, such as the flash or the ring of a blast, or an area that warns of a hit.</summary>
public sealed record ShapePart : EffectPart
{
    /// <summary>Gets the pattern.</summary>
    [DataValue("The pattern: a soft 'glow', a 'ring' that is sharp outside, or a 'star'. A 'circle', a 'slice' and a 'strip' warn of a hit and fill up until it comes. 'lines' run toward the middle from all sides, as in a comic.")]
    public required ShapeForm Form { get; init; }

    /// <summary>Gets the name of the color.</summary>
    [DataValue("The name of the color.")]
    public required string Color { get; init; }

    /// <summary>Gets the name of the color where it is brightest, or null for the same.</summary>
    [DataValue("The name of the color where it is brightest. Without it, it has one color.")]
    public string? HotColor { get; init; }

    /// <summary>Gets how wide it is.</summary>
    [DataValue("How wide it is. A curve goes on for 'seconds', such as 'swell' for a ring that runs outward.", Minimum = 0, Maximum = 1000, CanUseCurve = true)]
    public required Amount Size { get; init; }

    /// <summary>Gets how solid it is, or null for fully.</summary>
    [DataValue("How solid it is. A curve goes on for 'seconds'.", Minimum = 0, Maximum = 1, CanUseCurve = true)]
    public Amount? Opacity { get; init; }

    /// <summary>Gets for how long it is there, in seconds, or null.</summary>
    [DataValue("For how long it is there, in seconds. Without it, it is there until the game ends the effect.", Minimum = 0.02, Maximum = 600)]
    public float? Seconds { get; init; }

    /// <summary>Gets whether it lies on the ground, or null for no.</summary>
    [DataValue("Whether it lies on the ground. Without it, it faces the viewer.")]
    public bool? LiesOnGround { get; init; }

    /// <summary>Gets how high it is for its width, or null for as high as wide.</summary>
    [DataValue("How high it is for its width. Without it, this is 1, or in 2D 0.4 when it lies on the ground.", Minimum = 0.05, Maximum = 20)]
    public float? HeightForWidth { get; init; }

    /// <summary>Gets how much of it is worn off, or null for nothing.</summary>
    [DataValue("How much of it is worn off. A ring breaks into pieces, and a star gets smaller. A curve goes on for 'seconds'.", Minimum = 0, Maximum = 1, CanUseCurve = true)]
    public Amount? Wear { get; init; }

    /// <summary>Gets how wide the ring is, or null for 0.25.</summary>
    [DataValue("How wide the ring is, as a part of the way from its middle to its edge. Without it, this is 0.25.", Minimum = 0.01, Maximum = 1)]
    public float? RingWidth { get; init; }

    /// <summary>Gets how many rays a star has, or how many lines there are, or null for the usual number.</summary>
    [DataValue("How many rays the star has. Without it, there are 4. For 'lines', it is their number, which is 60 without it.", Minimum = 2, Maximum = 200)]
    public int? Rays { get; init; }

    /// <summary>Gets how full an area is that warns of a hit, or null for more and more until its end.</summary>
    [DataValue("How full a circle, a slice or a strip is. A curve goes on for 'seconds'. Without it, it fills until its end, when the hit should come.", Minimum = 0, Maximum = 1, CanUseCurve = true)]
    public Amount? Full { get; init; }

    /// <summary>Gets how wide a slice is open, in degrees, or null for 90.</summary>
    [DataValue("How wide a slice is open, in degrees. Without it, this is 90. It points in the direction that the game gives the effect, as a strip does.", Minimum = 5, Maximum = 360)]
    public float? OpenDegrees { get; init; }

    /// <summary>Gets how far it is turned, in degrees, or null for not at all.</summary>
    [DataValue("How far it is turned at first, in degrees, such as [0, 360] for any way.", Minimum = -360, Maximum = 360)]
    public Amount? TurnedDegrees { get; init; }

    /// <summary>Gets how far it turns each second, in degrees, or null for not at all.</summary>
    [DataValue("How far it turns each second, in degrees.", Minimum = -3600, Maximum = 3600)]
    public Amount? TurnDegrees { get; init; }

    /// <summary>Gets how bright it is, or null for 1.</summary>
    [DataValue("How bright it is. 1 is as bright as by day, which also counts without this value. More than 1 is brighter than white, which only a game with bright light can show.", Minimum = 0, Maximum = 100)]
    public float? Shine { get; init; }

    /// <summary>Gets how strong the soft light around it is, or null for none.</summary>
    [DataValue("How strong the soft light around it is, in a game with effects of light.", Minimum = 0, Maximum = 1)]
    public float? Halo { get; init; }

    internal override PartImportance UsualImportance => PartImportance.High;

    internal override IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [("color", Color), ("hotColor", HotColor)];
    }

    internal override IEnumerable<(string ValueName, Amount? Amount)> GetCurvedAmounts()
    {
        return [("size", Size), ("opacity", Opacity), ("wear", Wear), ("full", Full)];
    }
}

/// <summary>What a piece is.</summary>
[JsonConverter(typeof(DataEnumConverter<PieceForm>))]
public enum PieceForm
{
    /// <summary>A stone with corners.</summary>
    Stone,

    /// <summary>A thin, sharp piece, as of glass.</summary>
    Shard,

    /// <summary>A long piece, as of wood.</summary>
    Plank,

    /// <summary>A ball.</summary>
    Ball,
}

/// <summary>The pattern of a <see cref="ShapePart"/>. Each is painted by a formula of the graphics library.</summary>
[JsonConverter(typeof(DataEnumConverter<ShapeForm>))]
public enum ShapeForm
{
    /// <summary>Light that gets weaker toward its edge.</summary>
    Glow,

    /// <summary>A ring that is sharp outside and soft inside.</summary>
    Ring,

    /// <summary>A star with thin rays.</summary>
    Star,

    /// <summary>A circle that fills from its middle.</summary>
    Circle,

    /// <summary>A piece of a circle that fills from its corner, which is at the place.</summary>
    Slice,

    /// <summary>A strip that begins at the place and fills to its other end.</summary>
    Strip,

    /// <summary>Lines from all sides toward the middle, which stays free.</summary>
    Lines,
}
