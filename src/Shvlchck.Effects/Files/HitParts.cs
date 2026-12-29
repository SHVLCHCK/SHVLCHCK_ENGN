// 261228_code
// 261228_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>A number or a short word that pops up, flies and fades. The game says it with <see cref="PlayingEffect.Say(int)"/>.</summary>
/// <remarks>It is drawn on the screen with a dark edge, so that it can be read over everything, and stays inside of the picture.</remarks>
public sealed record WordPart : EffectPart
{
    /// <summary>The most letters of a text in a file. A longer one could not be read before it is gone.</summary>
    internal const int MostCharacters = 24;

    /// <summary>Gets what it says when the game says nothing, or null for nothing.</summary>
    [DataValue("What it says when the game gives no number or word, such as \"Miss\". Without it, nothing is seen then.")]
    public string? Text { get; init; }

    /// <summary>Gets the name of the color.</summary>
    [DataValue("The name of the color.")]
    public required string Color { get; init; }

    /// <summary>Gets the name of the color of its edge, or null for a very dark shade of its color.</summary>
    [DataValue("The name of the color of the edge around the letters. Without it, that is a very dark shade of the color.")]
    public string? EdgeColor { get; init; }

    /// <summary>Gets how high its letters are.</summary>
    [DataValue("How high the letters are. They are never too small to read. A curve goes on for 'seconds', such as 'pop' for a word that jumps out.", Minimum = 0.01, Maximum = 100, CanUseCurve = true)]
    public required Amount Size { get; init; }

    /// <summary>Gets how solid it is, or null for solid until it fades at its end.</summary>
    [DataValue("How solid it is. A curve goes on for 'seconds'. Without it, it is solid at first and fades at its end.", Minimum = 0, Maximum = 1, CanUseCurve = true)]
    public Amount? Opacity { get; init; }

    /// <summary>Gets for how long it is there, in seconds.</summary>
    [DataValue("For how long it is there, in seconds.", Minimum = 0.1, Maximum = 60)]
    public required float Seconds { get; init; }

    /// <summary>Gets how fast it flies up, or null for not at all.</summary>
    [DataValue("How fast it flies up at first, in units each second.", Minimum = -1000, Maximum = 1000)]
    public Amount? UpwardSpeed { get; init; }

    /// <summary>Gets how fast it flies to the side, or null for not at all.</summary>
    [DataValue("How fast it flies to one of the two sides, in units each second.", Minimum = 0, Maximum = 1000)]
    public Amount? SidewaysSpeed { get; init; }

    /// <summary>Gets how much faster it falls each second, or null for not at all.</summary>
    [DataValue("How strongly it is pulled down: how much faster it falls each second.", Minimum = 0, Maximum = 1000)]
    public Amount? Gravity { get; init; }

    internal override PartImportance UsualImportance => PartImportance.High;

    internal override IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [("color", Color), ("edgeColor", EdgeColor)];
    }

    internal override IEnumerable<(string ValueName, Amount? Amount)> GetCurvedAmounts()
    {
        return [("size", Size), ("opacity", Opacity)];
    }
}

/// <summary>Something that stays on the ground or a wall when the rest of the effect is over, such as burned ground.</summary>
/// <remarks>There is a limit for all effects together, and the oldest marks fade first. See <see cref="EffectPlayer.MostMarks"/>.</remarks>
public sealed record MarkPart : EffectPart
{
    /// <summary>Gets the pattern.</summary>
    [DataValue("The pattern: a 'scorch' is burned and ragged, a 'crack' runs to all sides, and a 'hole' is that of a bullet.")]
    public required MarkForm Form { get; init; }

    /// <summary>Gets the name of the color.</summary>
    [DataValue("The name of the color: that of the edge of a scorch, or of the dark gaps of the others.")]
    public required string Color { get; init; }

    /// <summary>Gets the name of the other color, or null for the same.</summary>
    [DataValue("The name of the other color: that of the middle of a scorch, or of the pale edges of the others. Without it, it has one color.")]
    public string? HotColor { get; init; }

    /// <summary>Gets the name of the color that still glows, or null for none.</summary>
    [DataValue("The name of the color of the embers in a scorch. It needs 'heat'.")]
    public string? GlowColor { get; init; }

    /// <summary>Gets how much of a scorch still glows, or null for nothing.</summary>
    [DataValue("How much of a scorch still glows at first. It goes out within the first two seconds. It needs 'glowColor'.", Minimum = 0, Maximum = 1)]
    public float? Heat { get; init; }

    /// <summary>Gets how wide it is.</summary>
    [DataValue("How wide it is.", Minimum = 0, Maximum = 1000)]
    public required Amount Size { get; init; }

    /// <summary>Gets how solid it is, or null for fully.</summary>
    [DataValue("How solid it is until it fades.", Minimum = 0, Maximum = 1)]
    public Amount? Opacity { get; init; }

    /// <summary>Gets for how long it stays, in seconds.</summary>
    [DataValue("For how long it stays, in seconds. It fades in the last fifth of that time. It goes earlier when there are too many marks.", Minimum = 0.1, Maximum = 600)]
    public required float Seconds { get; init; }

    /// <summary>Gets whether it is on a wall, or null for on the ground.</summary>
    [DataValue("Whether it is on a wall. In 3D, the wall looks in the direction that the game gives the effect, and in 2D it faces the viewer. Without it, the mark is on the ground.")]
    public bool? OnWall { get; init; }

    /// <summary>Gets how far above and below its place the ground can be in 3D, or null for a third of its size.</summary>
    [DataValue("How far above and below its place the ground can be in 3D. The mark follows it so far. Without it, this is a third of its size.", Minimum = 0.01, Maximum = 100)]
    public float? Depth { get; init; }

    /// <summary>Gets how ragged it is, or null for 0.6.</summary>
    [DataValue("How ragged a scorch or a hole is, from 0 for round to 1. Without it, this is 0.6.", Minimum = 0, Maximum = 1)]
    public float? Ragged { get; init; }

    /// <summary>Gets into how many directions a crack runs, or null for 6.</summary>
    [DataValue("Into how many directions a crack runs. Without it, there are 6.", Minimum = 2, Maximum = 9)]
    public int? Rays { get; init; }

    internal override PartImportance UsualImportance => PartImportance.Low;

    internal override IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [("color", Color), ("hotColor", HotColor), ("glowColor", GlowColor)];
    }
}

/// <summary>Something that changes a figure or a thing itself. The game gives it a <see cref="FigureLook"/> with <see cref="PlayingEffect.ShowOn"/>.</summary>
public sealed record LookPart : EffectPart
{
    /// <summary>Gets what changes.</summary>
    [DataValue("What changes: a 'flash' covers the figure with one color, an 'outline' is a line around it, 'copies' stay behind it when it moves fast, and a 'tint' covers it with a pattern, such as frost.")]
    public required LookForm Form { get; init; }

    /// <summary>Gets the name of the color.</summary>
    [DataValue("The name of the color.")]
    public required string Color { get; init; }

    /// <summary>Gets for how long it is there, in seconds, or null.</summary>
    [DataValue("For how long it is there, in seconds. Without it, it is there until the game ends the effect.", Minimum = 0.02, Maximum = 600)]
    public float? Seconds { get; init; }

    /// <summary>Gets how solid it is, or null for fully.</summary>
    [DataValue("How solid it is. A curve goes on for 'seconds'.", Minimum = 0, Maximum = 1, CanUseCurve = true)]
    public Amount? Opacity { get; init; }

    /// <summary>Gets how wide an outline is, or null for 0.06.</summary>
    [DataValue("How wide an outline is, in units of the world. Without it, this is 0.06.", Minimum = 0, Maximum = 10)]
    public float? LineWidth { get; init; }

    /// <summary>Gets whether an outline also shows a figure that is behind something, or null for no.</summary>
    [DataValue("Whether the figure shows through walls in 3D, in a dark shade of the color with an outline, so that nobody loses it.")]
    public bool? ThroughWalls { get; init; }

    /// <summary>Gets how many copies there are, or null for 5.</summary>
    [DataValue("How many copies there are. Without it, there are 5.", Minimum = 1, Maximum = 12)]
    public int? Copies { get; init; }

    /// <summary>Gets how many seconds are between two copies, or null for 0.03.</summary>
    [DataValue("How many seconds each copy is behind the one before it. Without it, this is 0.03.", Minimum = 0.01, Maximum = 1)]
    public float? Gap { get; init; }

    /// <summary>Gets the pattern of a tint, or null for clouds.</summary>
    [DataValue("The pattern of a tint. Without it, these are 'clouds'.")]
    public EffectPattern? Pattern { get; init; }

    /// <summary>Gets the second pattern of a tint, or null for none.</summary>
    [DataValue("A second pattern for a tint. 'mix' says how the two come together.")]
    public EffectPattern? SecondPattern { get; init; }

    /// <summary>Gets how the two patterns come together, or null for only where both are.</summary>
    [DataValue("How the two patterns come together: only where 'both' are, wherever 'either' is, the first 'without' the second, or the second one 'bends' the first. Without it, this is 'both'.")]
    public EffectPatternMix? Mix { get; init; }

    /// <summary>Gets how often the pattern comes in one unit of the world, or null for 2.</summary>
    [DataValue("How often the pattern of a tint comes in one unit of the world. Without it, this is 2.", Minimum = 0.1, Maximum = 50)]
    public float? Repeat { get; init; }

    /// <summary>Gets the same for the second pattern, or null for 2.</summary>
    [DataValue("The same for the second pattern. Without it, this is 2.", Minimum = 0.1, Maximum = 50)]
    public float? SecondRepeat { get; init; }

    /// <summary>Gets the name of the color where the pattern is brightest, or null for the same.</summary>
    [DataValue("The name of the color where the pattern of a tint is brightest. Without it, it has one color.")]
    public string? HotColor { get; init; }

    /// <summary>Gets how fast the pattern moves up, in units each second, or null for not at all.</summary>
    [DataValue("How fast the pattern of a tint moves up, in units each second. Below 0 it moves down.", Minimum = -20, Maximum = 20)]
    public float? FlowUp { get; init; }

    /// <summary>Gets how much of the color is also between the lines of the pattern, or null for 0.4.</summary>
    [DataValue("How much of the color of a tint is also between the lines of its pattern. Without it, this is 0.4.", Minimum = 0, Maximum = 1)]
    public float? Fill { get; init; }

    /// <summary>Gets how long it takes until all of it is there, in seconds, or null for at once.</summary>
    [DataValue("How long it takes until the pattern is all there, in seconds. When the effect ends, it goes the same way back. Without it, it is there at once.", Minimum = 0.01, Maximum = 60)]
    public float? GrowSeconds { get; init; }

    /// <summary>Gets in which order its places appear, or null for in uneven spots.</summary>
    [DataValue("How the pattern grows: in uneven 'spots', 'outward', 'upward', in whole 'pieces' or 'around' the middle. Without it, it grows in 'spots'.")]
    public EffectPatternGrowth? Grows { get; init; }

    /// <summary>Gets how much a tint shines by itself, or null for not at all.</summary>
    [DataValue("How much a tint shines by itself, such as fire. Without it, it is as dark as the world around it.", Minimum = 0, Maximum = 1)]
    public float? Glows { get; init; }

    internal override PartImportance UsualImportance => PartImportance.High;

    internal override IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [("color", Color), ("hotColor", HotColor)];
    }

    internal override IEnumerable<(string ValueName, Amount? Amount)> GetCurvedAmounts()
    {
        return [("opacity", Opacity)];
    }
}

/// <summary>The pattern of a <see cref="MarkPart"/>.</summary>
[JsonConverter(typeof(DataEnumConverter<MarkForm>))]
public enum MarkForm
{
    /// <summary>Burned ground with a ragged edge.</summary>
    Scorch,

    /// <summary>Lines that run to all sides and break into smaller ones.</summary>
    Crack,

    /// <summary>The hole of a bullet.</summary>
    Hole,
}

/// <summary>What a <see cref="LookPart"/> changes.</summary>
[JsonConverter(typeof(DataEnumConverter<LookForm>))]
public enum LookForm
{
    /// <summary>One color covers the figure.</summary>
    Flash,

    /// <summary>A line around the figure.</summary>
    Outline,

    /// <summary>Copies in one color that stay behind a fast move.</summary>
    Copies,

    /// <summary>A pattern that covers the figure, such as frost or stone.</summary>
    Tint,
}
